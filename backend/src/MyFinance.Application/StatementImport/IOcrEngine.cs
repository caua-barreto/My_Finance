namespace MyFinance.Application.StatementImport;

public interface IOcr
{
    bool Disponivel { get; }
    Task<string> ImagemParaTextoAsync(byte[] imagem, CancellationToken ct);
    Task<byte[]> PaginaDoPdfParaImagemAsync(byte[] pdf, int pagina, CancellationToken ct);
}
