// =====================================================================
// I OCR ENGINE (contrato: transforma imagem em texto)
//
// CAMADA:    Application (regra do sistema, sem HTTP e sem SQLite).
// USADO POR: PdfReader, StatementImportService. Implementado por TesseractOcrEngine
//
// OCR = reconhecimento de texto em imagem.
// =====================================================================

namespace MyFinance.Application.StatementImport;

public interface IOcrEngine
{
    bool IsAvailable { get; }
    Task<string> ImageToTextAsync(byte[] image, CancellationToken ct);
    Task<byte[]> PdfPageToImageAsync(byte[] pdf, int page, CancellationToken ct);
}
