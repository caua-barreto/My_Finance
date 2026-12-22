// =====================================================================
// I PDF READER (contrato: lê o texto de um PDF)
//
// CAMADA:    Application (regra do sistema, sem HTTP e sem SQLite).
// USADO POR: StatementImportService. Implementado por PdfReader
// =====================================================================

namespace MyFinance.Application.StatementImport;

public record PdfPageText(int Number, string Text, bool FromOcr);

/// <summary>Lê o texto de um PDF, página por página (com OCR nas escaneadas).</summary>
public interface IPdfReader
{
    Task<(List<PdfPageText> Pages, List<string> Warnings)> ReadAsync(byte[] pdf, CancellationToken ct);
}
