// =====================================================================
// PDF READER (leitor de PDF)
//
// O QUE FAZ: extrai o texto de cada página.
// CAMADA:    Infrastructure (fala com o mundo de fora).
// USADO POR: StatementImportService, por IPdfReader
//
// FLUXO:
//   página com texto ─► PdfPig ─► texto
//   página escaneada ─► imagem (pdftoppm) ─► OCR ─► texto
// Depois, a IA transforma o texto em lançamentos.
// =====================================================================

using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;
using MyFinance.Application.StatementImport;

namespace MyFinance.Infrastructure.StatementImport;

public class PdfReader(IOcrEngine ocr) : IPdfReader
{
    public const int MaxPages = 10;
    private const int MinLettersPerPage = 40;

    public async Task<(List<PdfPageText> Pages, List<string> Warnings)> ReadAsync(byte[] pdf, CancellationToken ct)
    {
        var pages = new List<PdfPageText>();
        var warnings = new List<string>();
        var scannedPages = new List<int>();

        try
        {
            using var document = PdfDocument.Open(pdf);
            if (document.NumberOfPages > MaxPages)
                warnings.Add($"O PDF tem {document.NumberOfPages} páginas; li só as {MaxPages} primeiras.");
            foreach (var page in document.GetPages().Take(MaxPages))
            {
                var text = ContentOrderTextExtractor.GetText(page);
                if (text.Count(char.IsLetterOrDigit) >= MinLettersPerPage)
                    pages.Add(new(page.Number, text, false));
                else
                    scannedPages.Add(page.Number);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException and not InvalidFileException)
        {
            throw new InvalidFileException("Não consegui abrir este PDF. Ele pode estar protegido por senha ou corrompido.");
        }

        if (scannedPages.Count > 0)
        {
            if (!ocr.IsAvailable)
            {
                warnings.Add($"{scannedPages.Count} página(s) parecem escaneadas e precisam de OCR. Instale com: {TesseractOcrEngine.InstallCommand}");
            }
            else
            {
                foreach (var number in scannedPages)
                {
                    var image = await ocr.PdfPageToImageAsync(pdf, number, ct);
                    pages.Add(new(number, await ocr.ImageToTextAsync(image, ct), true));
                }
            }
        }

        return (pages.OrderBy(p => p.Number).ToList(), warnings);
    }
}
