// =====================================================================
// PDF: texto por página com o PdfPig. Página quase sem texto = escaneada,
// então vira imagem (pdftoppm) e passa pelo OCR. Cada página com texto
// segue para a IA, que devolve os lançamentos em JSON.
// =====================================================================

using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace MyFinance.API.Importacao;

public record PaginaLida(int Numero, string Texto, bool PorOcr);

public static class LeitorDePdf
{
    public const int MaximoDePaginas = 10;
    private const int MinimoDeLetrasPorPagina = 40;

    public static async Task<(List<PaginaLida> Paginas, List<string> Avisos)> LerAsync(byte[] pdf, IOcr ocr, CancellationToken ct)
    {
        var paginas = new List<PaginaLida>();
        var avisos = new List<string>();
        var escaneadas = new List<int>();

        try
        {
            using var documento = PdfDocument.Open(pdf);
            if (documento.NumberOfPages > MaximoDePaginas)
                avisos.Add($"O PDF tem {documento.NumberOfPages} páginas; li só as {MaximoDePaginas} primeiras.");
            foreach (var pagina in documento.GetPages().Take(MaximoDePaginas))
            {
                var texto = ContentOrderTextExtractor.GetText(pagina);
                if (texto.Count(char.IsLetterOrDigit) >= MinimoDeLetrasPorPagina)
                    paginas.Add(new(pagina.Number, texto, false));
                else
                    escaneadas.Add(pagina.Number);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException and not ArquivoInvalidoException)
        {
            throw new ArquivoInvalidoException("Não consegui abrir este PDF. Ele pode estar protegido por senha ou corrompido.");
        }

        if (escaneadas.Count > 0)
        {
            if (!ocr.Disponivel)
            {
                avisos.Add($"{escaneadas.Count} página(s) parecem escaneadas e precisam de OCR. Instale com: {TesseractOcr.ComoInstalar}");
            }
            else
            {
                foreach (var numero in escaneadas)
                {
                    var imagem = await ocr.PaginaDoPdfParaImagemAsync(pdf, numero, ct);
                    paginas.Add(new(numero, await ocr.ImagemParaTextoAsync(imagem, ct), true));
                }
            }
        }

        return (paginas.OrderBy(p => p.Numero).ToList(), avisos);
    }
}
