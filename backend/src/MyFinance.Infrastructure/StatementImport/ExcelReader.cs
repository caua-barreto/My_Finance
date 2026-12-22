// =====================================================================
// EXCEL READER (leitor de planilhas)
//
// O QUE FAZ: abre um .xlsx (ClosedXML) e devolve as linhas em texto.
// CAMADA:    Infrastructure (fala com o mundo de fora).
// USADO POR: StatementImportService, por ISpreadsheetReader
// =====================================================================

using System.Globalization;
using ClosedXML.Excel;
using MyFinance.Application.StatementImport;

namespace MyFinance.Infrastructure.StatementImport;

public class ExcelReader : ISpreadsheetReader
{
    private static readonly CultureInfo PtBr = new("pt-BR");

    private static string CellText(IXLCell cell) => cell.DataType switch
    {
        XLDataType.DateTime => cell.GetDateTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        // Número de verdade da planilha: vai com vírgula decimal e sem milhar ("12,125"),
        // para o BrazilianTextParser.ParseAmount não confundir 12.125 com doze mil.
        XLDataType.Number => ((decimal)cell.GetDouble()).ToString("0.############", PtBr),
        _ => cell.GetFormattedString(),
    };

    public List<string[]> ReadRows(byte[] bytes)
    {
        try
        {
            using var workbook = new XLWorkbook(new MemoryStream(bytes));
            var sheet = workbook.Worksheets.First();
            var usedRange = sheet.RangeUsed();
            if (usedRange is null) throw new InvalidFileException("A planilha está vazia.");
            return usedRange.Rows().Select(r => r.Cells().Select(CellText).ToArray()).ToList();
        }
        catch (Exception ex) when (ex is not InvalidFileException)
        {
            throw new InvalidFileException("Não consegui abrir esta planilha. Salve como .xlsx e tente de novo.");
        }
    }
}
