using System.Globalization;
using ClosedXML.Excel;
using MyFinance.Application.StatementImport;

namespace MyFinance.Infrastructure.StatementImport;

public class LeitorDeExcel : ILeitorDePlanilha
{
    private static readonly CultureInfo PtBr = new("pt-BR");

    private static string TextoDaCelula(IXLCell celula) => celula.DataType switch
    {
        XLDataType.DateTime => celula.GetDateTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        // Número de verdade da planilha: vai com vírgula decimal e sem milhar ("12,125"),
        // para o Conversao.Valor não confundir 12.125 com doze mil.
        XLDataType.Number => ((decimal)celula.GetDouble()).ToString("0.############", PtBr),
        _ => celula.GetFormattedString(),
    };

    public List<string[]> LinhasDoExcel(byte[] bytes)
    {
        try
        {
            using var livro = new XLWorkbook(new MemoryStream(bytes));
            var planilha = livro.Worksheets.First();
            var usadas = planilha.RangeUsed();
            if (usadas is null) throw new ArquivoInvalidoException("A planilha está vazia.");
            return usadas.Rows().Select(r => r.Cells().Select(TextoDaCelula).ToArray()).ToList();
        }
        catch (Exception ex) when (ex is not ArquivoInvalidoException)
        {
            throw new ArquivoInvalidoException("Não consegui abrir esta planilha. Salve como .xlsx e tente de novo.");
        }
    }
}
