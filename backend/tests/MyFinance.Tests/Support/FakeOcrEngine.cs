// =====================================================================
// FAKE OCR ENGINE (OCR falso, com texto fixo)
// =====================================================================

using MyFinance.Application.StatementImport;

namespace MyFinance.Tests.Support;

public class FakeOcrEngine(string text = "", bool available = true) : IOcrEngine
{
    public bool IsAvailable => available;
    public Task<string> ImageToTextAsync(byte[] image, CancellationToken ct) => Task.FromResult(text);
    public Task<byte[]> PdfPageToImageAsync(byte[] pdf, int page, CancellationToken ct) => Task.FromResult(new byte[] { 1 });
}
