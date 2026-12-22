namespace MyFinance.Application.StatementImport;

public record PaginaLida(int Numero, string Texto, bool PorOcr);

/// <summary>Lê o texto de um PDF, página por página (com OCR nas escaneadas).</summary>
public interface ILeitorDePdf
{
    Task<(List<PaginaLida> Paginas, List<string> Avisos)> LerAsync(byte[] pdf, CancellationToken ct);
}
