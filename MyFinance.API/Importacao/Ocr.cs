// =====================================================================
// OCR LOCAL (Tesseract) e páginas de PDF em imagem (pdftoppm, do Poppler)
//
// Tudo por stdin/stdout: nenhum arquivo temporário é gravado em disco.
// A imagem nunca sai da máquina; só o TEXTO reconhecido segue para a IA.
// =====================================================================

using System.Diagnostics;

namespace MyFinance.API.Importacao;

public interface IOcr
{
    bool Disponivel { get; }
    Task<string> ImagemParaTextoAsync(byte[] imagem, CancellationToken ct);
    Task<byte[]> PaginaDoPdfParaImagemAsync(byte[] pdf, int pagina, CancellationToken ct);
}

public class TesseractOcr : IOcr
{
    public const string ComoInstalar = "sudo apt install tesseract-ocr tesseract-ocr-por";

    private readonly Lazy<bool> _disponivel = new(() => Existe("tesseract"));
    public bool Disponivel => _disponivel.Value;

    public async Task<string> ImagemParaTextoAsync(byte[] imagem, CancellationToken ct)
    {
        if (!Disponivel)
            throw new ArquivoInvalidoException($"Para ler imagens e PDFs escaneados, instale o Tesseract: {ComoInstalar}");
        var saida = await RodarAsync("tesseract", ["stdin", "stdout", "-l", "por"], imagem, ct);
        return System.Text.Encoding.UTF8.GetString(saida);
    }

    public Task<byte[]> PaginaDoPdfParaImagemAsync(byte[] pdf, int pagina, CancellationToken ct) =>
        RodarAsync("pdftoppm", ["-f", $"{pagina}", "-l", $"{pagina}", "-png", "-r", "200", "-singlefile", "fd://0"], pdf, ct);

    private static async Task<byte[]> RodarAsync(string programa, string[] argumentos, byte[] entrada, CancellationToken ct)
    {
        var inicio = new ProcessStartInfo(programa)
        {
            RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false,
        };
        foreach (var a in argumentos) inicio.ArgumentList.Add(a);

        using var processo = Process.Start(inicio) ?? throw new ArquivoInvalidoException($"Não consegui iniciar o {programa}.");
        using var limite = CancellationTokenSource.CreateLinkedTokenSource(ct);
        limite.CancelAfter(TimeSpan.FromSeconds(60));
        try
        {
            var saida = new MemoryStream();
            var lerSaida = processo.StandardOutput.BaseStream.CopyToAsync(saida, limite.Token);
            var lerErro = processo.StandardError.ReadToEndAsync(limite.Token);
            await processo.StandardInput.BaseStream.WriteAsync(entrada, limite.Token);
            processo.StandardInput.Close();
            await Task.WhenAll(lerSaida, lerErro);
            await processo.WaitForExitAsync(limite.Token);
            if (processo.ExitCode != 0)
                throw new ArquivoInvalidoException($"O {programa} não conseguiu ler este arquivo.");
            return saida.ToArray();
        }
        catch (OperationCanceledException)
        {
            try { processo.Kill(entireProcessTree: true); } catch { /* já terminou */ }
            if (ct.IsCancellationRequested) throw;
            throw new ArquivoInvalidoException($"O {programa} demorou demais para ler este arquivo.");
        }
    }

    private static bool Existe(string programa) =>
        (Environment.GetEnvironmentVariable("PATH") ?? "")
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
            .Any(pasta => File.Exists(Path.Combine(pasta, programa)));
}
