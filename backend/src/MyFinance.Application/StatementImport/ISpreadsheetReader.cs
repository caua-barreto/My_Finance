// =====================================================================
// I SPREADSHEET READER (contrato: lê uma planilha Excel)
//
// CAMADA:    Application (regra do sistema, sem HTTP e sem SQLite).
// USADO POR: StatementImportService. Implementado por ExcelReader
// =====================================================================

namespace MyFinance.Application.StatementImport;

/// <summary>Abre uma planilha Excel e devolve as linhas em texto.</summary>
public interface ISpreadsheetReader
{
    List<string[]> ReadRows(byte[] bytes);
}
