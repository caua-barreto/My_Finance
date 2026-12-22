// =====================================================================
// STATEMENT IMPORT SERVICE (serviço de importação de extratos)
//
// O QUE FAZ: lê um arquivo e devolve propostas para a tela de revisão.
// CAMADA:    Application (regra do sistema, sem HTTP e sem SQLite).
// USADO POR: StatementImportEndpoints
//
// FLUXO:
//   OFX ............ leitor próprio (exato, sem IA)
//   CSV / Excel .... mapeamento de colunas por nome; IA só se não reconhecer
//   PDF ............ texto por página (PdfPig) → IA → lançamentos
//   Imagem/escaneado OCR local (Tesseract) → IA → lançamentos
//
// Nada é gravado aqui. O arquivo é lido da memória e descartado; o log
// registra só o formato e a quantidade de lançamentos.
// =====================================================================

using Microsoft.EntityFrameworkCore;
using MyFinance.Application.Abstractions;
using MyFinance.Application.Common;
using MyFinance.Application.Proposals.Dtos;
using MyFinance.Application.StatementImport.Dtos;
using MyFinance.Application.StatementImport.Readers;
using MyFinance.Domain.Transactions;

namespace MyFinance.Application.StatementImport;

public class StatementImportService(
    IAppDbContext db,
    AiStatementExtractor ia,
    ISpreadsheetReader spreadsheetReader,
    IPdfReader pdfReader,
    IOcrEngine ocr,
    TimeProvider clock,
    ILogger<StatementImportService> log)
{
    public const long MaxFileSize = 10 * 1024 * 1024;

    private static readonly string[] ImageExtensions = [".png", ".jpg", ".jpeg", ".webp", ".tif", ".tiff", ".bmp"];

    /// <param name="tab">"receita" ou "despesa": de qual aba a importação foi aberta (opcional).</param>
    public async Task<StatementImportResult> ImportAsync(string fileName, byte[] bytes, CancellationToken ct, string? tab = null)
    {
        var isIncome = tab == "receita";
        if (bytes.Length == 0) throw new InvalidFileException("O arquivo está vazio.");
        var extension = Path.GetExtension(fileName).ToLowerInvariant();

        var existing = await db.Transactions.AsNoTracking()
            .Select(t => new { t.Description, t.Category, t.Date, t.Amount, Impressao = t.Fingerprint })
            .ToListAsync(ct);
        var categories = existing.Select(e => e.Category).Where(c => !string.IsNullOrWhiteSpace(c))
            .GroupBy(c => c!).OrderByDescending(g => g.Count()).Select(g => g.Key).ToList();
        var today = DateOnly.FromDateTime(clock.GetLocalNow().DateTime);

        var reading = extension switch
        {
            ".ofx" => OfxReader.Read(bytes),
            ".csv" or ".txt" => await ReadTableAsync(TableReader.ReadCsvRows(bytes), "csv", isIncome, ct),
            ".xlsx" or ".xlsm" => await ReadTableAsync(spreadsheetReader.ReadRows(bytes), "excel", isIncome, ct),
            ".xls" => throw new InvalidFileException("O formato .xls antigo não é suportado. Abra no Excel ou LibreOffice e salve como .xlsx."),
            ".pdf" => await ReadPdfAsync(bytes, today.Year, categories, ct),
            _ when ImageExtensions.Contains(extension) => await ReadImageAsync(bytes, today.Year, categories, ct),
            _ => throw new InvalidFileException("Formato não suportado. Use OFX, CSV, Excel (.xlsx), PDF ou imagem (PNG/JPG)."),
        };

        // ---------- lançamentos → propostas ----------
        var categorizer = new EntryCategorizer(existing.Select(e => (e.Description, e.Category)));
        var fingerprints = existing.Where(e => e.Impressao is not null).Select(e => e.Impressao!).ToHashSet();
        var byAmount = existing.ToLookup(e => Math.Abs(e.Amount));
        var warnings = new List<string>(reading.Warnings);
        var proposals = new List<Proposal>();
        var futureCount = 0;

        foreach (var l in reading.Entries)
        {
            var date = l.Date;
            if (DateOnly.FromDateTime(date) > today)
            {
                // fatura de dezembro lida em janeiro: o ano provável errou por um
                if (reading.Source is "pdf-texto" or "ocr" && DateOnly.FromDateTime(date.AddYears(-1)) <= today) date = date.AddYears(-1);
                else { futureCount++; continue; }
            }

            var amount = Math.Abs(l.Amount);
            var isDuplicate = fingerprints.Contains(TransactionFingerprint.Compute(date, amount, l.Description))
                || byAmount[amount].Any(e => Math.Abs((e.Date.Date - date.Date).TotalDays) <= 1);

            proposals.Add(new Proposal(
                ProposalActions.Create, ProposalEntities.Transaction, null,
                new TransactionData(
                    l.Description, amount, date,
                    l.Amount > 0 ? TransactionType.Income : TransactionType.Expense,
                    l.Category ?? categorizer.Categorize(l.Description, l.Amount)),
                null,
                Reason(reading.Source),
                isDuplicate,
                "importacao"));
        }

        if (futureCount > 0) warnings.Add($"{futureCount} lançamento(s) com data futura foram ignorados (parcelas ou agendamentos).");
        var duplicateCount = proposals.Count(p => p.IsDuplicate);
        if (duplicateCount > 0) warnings.Add($"{duplicateCount} lançamento(s) já parecem existir no banco e vieram desmarcados.");
        if (proposals.Count == 0) warnings.Add("Não encontrei lançamentos neste arquivo.");

        log.LogInformation("Importação {Origem}: {Quantidade} lançamento(s), {Duplicadas} duplicado(s)",
            reading.Source, proposals.Count, duplicateCount);
        return new(proposals.OrderBy(p => p.Transaction!.Date).ToList(), warnings, reading.Source);
    }

    private async Task<StatementReadResult> ReadTableAsync(List<string[]> rows, string source, bool isIncome, CancellationToken ct)
    {
        var found = TableReader.DetectColumns(rows);
        var warnings = new List<string>();
        if (found is null)
        {
            if (!ia.IsConfigured)
                throw new InvalidFileException("Não reconheci as colunas. Renomeie o cabeçalho para Data, Descrição e Valor e tente de novo.");
            var map = await ia.MapColumnsAsync(TableReader.Sample(rows), ct)
                ?? throw new InvalidFileException("Não reconheci as colunas. Renomeie o cabeçalho para Data, Descrição e Valor e tente de novo.");
            // o cabeçalho fica logo antes da primeira linha com data válida
            var firstRow = rows.FindIndex(l => map.Date < l.Length && BrazilianTextParser.ParseDate(l[map.Date]) is not null);
            found = (Math.Max(firstRow - 1, -1), map);
            warnings.Add("As colunas foram identificadas pela IA (só o cabeçalho e 3 linhas foram enviados). Confira na revisão.");
        }
        var (entries, moreWarnings) = TableReader.ExtractEntries(rows, found.Value.Row, found.Value.Map, isIncome);
        warnings.AddRange(moreWarnings);
        return new(entries, warnings, source);
    }

    private async Task<StatementReadResult> ReadPdfAsync(byte[] pdf, int year, List<string> categories, CancellationToken ct)
    {
        RequireAi();
        var (pages, warnings) = await pdfReader.ReadAsync(pdf, ct);
        var entries = new List<ParsedEntry>();
        foreach (var page in pages)
            entries.AddRange(await ia.ExtractAsync(page.Text, year, categories, ct));
        warnings.Add("Os lançamentos foram lidos pela IA. Confira valores e datas antes de adicionar.");
        return new(entries, warnings, pages.Any(p => p.FromOcr) ? "ocr" : "pdf-texto");
    }

    private async Task<StatementReadResult> ReadImageAsync(byte[] image, int year, List<string> categories, CancellationToken ct)
    {
        RequireAi();
        var text = await ocr.ImageToTextAsync(image, ct);
        var entries = await ia.ExtractAsync(text, year, categories, ct);
        return new(entries, ["Imagem lida por OCR e organizada pela IA. Confira valores e datas antes de adicionar."], "ocr");
    }

    private void RequireAi()
    {
        if (!ia.IsConfigured)
            throw new InvalidFileException("Para ler PDF e imagens é preciso a chave do DeepSeek (dotnet user-secrets set \"DeepSeek:ApiKey\" ...). OFX, CSV e Excel funcionam sem ela.");
    }

    private static string Reason(string source) => source switch
    {
        "ofx" => "Lido do OFX",
        "csv" => "Lido do CSV",
        "excel" => "Lido da planilha",
        "pdf-texto" => "Lido do PDF pela IA",
        _ => "Lido por OCR e IA",
    };
}
