// =====================================================================
// TESSERACT OCR ENGINE (OCR local)
//
// O QUE FAZ: lê texto em imagens (Tesseract) e transforma páginas de PDF
//            em imagem (pdftoppm, do Poppler).
// CAMADA:    Infrastructure (fala com o mundo de fora).
// USADO POR: PdfReader e StatementImportService, por IOcrEngine
//
// Tudo por stdin/stdout: nenhum arquivo temporário é gravado em disco.
// A imagem nunca sai da máquina; só o TEXTO reconhecido segue para a IA.
// =====================================================================

using System.Diagnostics;
using MyFinance.Application.StatementImport;

namespace MyFinance.Infrastructure.StatementImport;

public class TesseractOcrEngine : IOcrEngine
{
    public const string InstallCommand = "sudo apt install tesseract-ocr tesseract-ocr-por";

    private readonly Lazy<bool> _isAvailable = new(() => IsInstalled("tesseract"));
    public bool IsAvailable => _isAvailable.Value;

    public async Task<string> ImageToTextAsync(byte[] image, CancellationToken ct)
    {
        if (!IsAvailable)
            throw new InvalidFileException($"Para ler imagens e PDFs escaneados, instale o Tesseract: {InstallCommand}");
        var output = await RunAsync("tesseract", ["stdin", "stdout", "-l", "por"], image, ct);
        return System.Text.Encoding.UTF8.GetString(output);
    }

    public Task<byte[]> PdfPageToImageAsync(byte[] pdf, int page, CancellationToken ct) =>
        RunAsync("pdftoppm", ["-f", $"{page}", "-l", $"{page}", "-png", "-r", "200", "-singlefile", "fd://0"], pdf, ct);

    private static async Task<byte[]> RunAsync(string program, string[] arguments, byte[] input, CancellationToken ct)
    {
        var startInfo = new ProcessStartInfo(program)
        {
            RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false,
        };
        foreach (var a in arguments) startInfo.ArgumentList.Add(a);

        using var process = Process.Start(startInfo) ?? throw new InvalidFileException($"Não consegui iniciar o {program}.");
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(ct);
        limit.CancelAfter(TimeSpan.FromSeconds(60));
        try
        {
            var output = new MemoryStream();
            var readOutput = process.StandardOutput.BaseStream.CopyToAsync(output, limit.Token);
            var readError = process.StandardError.ReadToEndAsync(limit.Token);
            await process.StandardInput.BaseStream.WriteAsync(input, limit.Token);
            process.StandardInput.Close();
            await Task.WhenAll(readOutput, readError);
            await process.WaitForExitAsync(limit.Token);
            if (process.ExitCode != 0)
                throw new InvalidFileException($"O {program} não conseguiu ler este arquivo.");
            return output.ToArray();
        }
        catch (OperationCanceledException)
        {
            try { process.Kill(entireProcessTree: true); } catch { /* já terminou */ }
            if (ct.IsCancellationRequested) throw;
            throw new InvalidFileException($"O {program} demorou demais para ler este arquivo.");
        }
    }

    private static bool IsInstalled(string program) =>
        (Environment.GetEnvironmentVariable("PATH") ?? "")
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
            .Any(folder => File.Exists(Path.Combine(folder, program)));
}
