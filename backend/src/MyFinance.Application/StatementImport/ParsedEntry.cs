// =====================================================================
// PARSED ENTRY (lançamento lido de um extrato)
//
// CAMADA:    Application (regra do sistema, sem HTTP e sem SQLite).
// USADO POR: todos os leitores e o StatementImportService
//
// Todo leitor (OFX, CSV, Excel, PDF, OCR) devolve ParsedEntry:
//   Amount NEGATIVO = saída (despesa) · POSITIVO = entrada (receita)
// O StatementImportService transforma isso em propostas para a tela de revisão.
// =====================================================================

namespace MyFinance.Application.StatementImport;

public record ParsedEntry(DateTime Date, decimal Amount, string Description, string? Category = null);

/// <summary>origem: ofx, csv, excel, pdf-texto ou ocr.</summary>
public record StatementReadResult(List<ParsedEntry> Entries, List<string> Warnings, string Source);

/// <summary>Arquivo que não deu para ler; a mensagem vai pronta para a tela.</summary>
public class InvalidFileException(string message) : Exception(message);
