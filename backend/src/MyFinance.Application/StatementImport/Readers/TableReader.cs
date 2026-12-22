// =====================================================================
// TABLE READER (leitor de tabelas: CSV e Excel)
//
// O QUE FAZ: acha as colunas de data, valor e descrição e extrai os lançamentos.
// CAMADA:    Application (regra do sistema, sem HTTP e sem SQLite).
// USADO POR: StatementImportService
//
// PASSOS (iguais para CSV e Excel, que já chegam como linhas de texto):
//   1. acha a linha de cabeçalho (nas 15 primeiras linhas);
//   2. reconhece as colunas pelo nome (data, valor, descrição, entrada/saída);
//   3. se não reconhecer, a IA recebe SÓ o cabeçalho e 3 linhas.
// =====================================================================

using System.Text;
using MyFinance.Application.Common;
using MyFinance.Domain.Transactions;

namespace MyFinance.Application.StatementImport.Readers;

/// <summary>Índices das colunas. Valor pode vir numa coluna só ou em crédito + débito.</summary>
public record ColumnMap(int Date, int Description, int? Amount, int? Credit, int? Debit);

public static class TableReader
{
    private static readonly string[] DateNames = ["data", "date", "dt", "data lancamento", "data do lancamento", "data movimento"];
    private static readonly string[] DescriptionNames = ["descricao", "historico", "title", "titulo", "lancamento", "memo", "estabelecimento", "detalhe", "description", "identificacao"];
    private static readonly string[] AmountNames = ["valor", "amount", "value", "quantia", "valor r", "valor rs", "montante"];
    private static readonly string[] CreditNames = ["credito", "entrada", "entradas", "creditos"];
    private static readonly string[] DebitNames = ["debito", "saida", "saidas", "debitos"];

    public static List<string[]> ReadCsvRows(byte[] bytes)
    {
        var text = BrazilianTextParser.DecodeText(bytes);
        var rows = text.Split('\n').Select(l => l.TrimEnd('\r')).Where(l => l.Trim().Length > 0).ToList();
        if (rows.Count == 0) throw new InvalidFileException("O arquivo CSV está vazio.");

        // separador: o que mais aparece nas primeiras linhas
        var sample = string.Join('\n', rows.Take(10));
        var separator = new[] { ';', ',', '\t', '|' }.OrderByDescending(s => sample.Count(c => c == s)).First();
        return rows.Select(l => SplitLine(l, separator)).ToList();
    }

    /// <summary>Acha o cabeçalho e as colunas pelo nome. null quando não reconhece.</summary>
    public static (int Row, ColumnMap Map)? DetectColumns(List<string[]> rows)
    {
        for (var i = 0; i < Math.Min(15, rows.Count); i++)
        {
            var names = rows[i].Select(TransactionFingerprint.Normalize).ToArray();
            int? Find(string[] candidates)
            {
                for (var c = 0; c < names.Length; c++)
                    if (candidates.Contains(names[c])) return c;
                for (var c = 0; c < names.Length; c++)
                    if (candidates.Any(k => names[c].StartsWith(k + " ") || names[c] == k)) return c;
                return null;
            }
            var date = Find(DateNames);
            var description = Find(DescriptionNames);
            var amount = Find(AmountNames);
            var credit = Find(CreditNames);
            var debit = Find(DebitNames);
            if (date is not null && description is not null && (amount is not null || (credit is not null && debit is not null)))
                return (i, new ColumnMap(date.Value, description.Value, amount, credit, debit));
        }
        return null;
    }

    /// <summary>Aplica o mapa às linhas abaixo do cabeçalho.</summary>
    /// <param name="isIncome">A importação foi aberta pela aba Receitas.</param>
    public static (List<ParsedEntry> Entries, List<string> Warnings) ExtractEntries(
        List<string[]> rows, int headerRow, ColumnMap map, bool isIncome = false)
    {
        var entries = new List<ParsedEntry>();
        var skipped = 0;
        foreach (var row in rows.Skip(headerRow + 1))
        {
            string? Column(int? i) => i is { } c && c < row.Length ? row[c] : null;
            var date = BrazilianTextParser.ParseDate(Column(map.Date));
            decimal? amount = map.Amount is not null
                ? BrazilianTextParser.ParseAmount(Column(map.Amount))
                : (BrazilianTextParser.ParseAmount(Column(map.Credit)) ?? 0) - Math.Abs(BrazilianTextParser.ParseAmount(Column(map.Debit)) ?? 0);
            var description = Column(map.Description)?.Trim();
            if (date is null || amount is null or 0 || string.IsNullOrWhiteSpace(description))
            {
                skipped++;
                continue;
            }
            entries.Add(new(date.Value, amount.Value, description));
        }

        var warnings = new List<string>();
        if (skipped > 0) warnings.Add($"{skipped} linha(s) sem data, valor ou descrição foram ignoradas (totais, saldos ou linhas em branco).");

        // Uma coluna só e tudo positivo: o sinal não diz se é entrada ou saída.
        // Com colunas de Entrada/Saída o sinal já vem delas, então nada é invertido.
        if (map.Amount is not null && entries.Count > 0 && entries.All(l => l.Amount > 0))
        {
            if (isIncome)
                warnings.Add("Todos os valores vieram positivos e a importação foi aberta em Receitas, então ficaram como receitas. Ajuste na revisão se precisar.");
            else
            {
                // Fatura de cartão costuma trazer as compras sem sinal.
                entries = entries.Select(l => l with { Amount = -l.Amount }).ToList();
                warnings.Add("Todos os valores vieram positivos, então considerei todos como despesas (padrão de fatura de cartão). Ajuste na revisão se precisar.");
            }
        }
        return (entries, warnings);
    }

    /// <summary>Cabeçalho e 3 linhas, em texto, para a IA descobrir as colunas.</summary>
    public static string Sample(List<string[]> rows) =>
        string.Join('\n', rows.Take(4).Select((l, i) => $"linha {i}: " + string.Join(" | ", l.Select((c, j) => $"[{j}] {c}"))));

    /// <summary>Divide uma linha de CSV respeitando aspas.</summary>
    private static string[] SplitLine(string row, char separator)
    {
        var fields = new List<string>();
        var current = new StringBuilder();
        var insideQuotes = false;
        for (var i = 0; i < row.Length; i++)
        {
            var c = row[i];
            if (c == '"')
            {
                if (insideQuotes && i + 1 < row.Length && row[i + 1] == '"') { current.Append('"'); i++; }
                else insideQuotes = !insideQuotes;
            }
            else if (c == separator && !insideQuotes)
            {
                fields.Add(current.ToString().Trim());
                current.Clear();
            }
            else current.Append(c);
        }
        fields.Add(current.ToString().Trim());
        return fields.ToArray();
    }
}
