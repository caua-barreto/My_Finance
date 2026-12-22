// =====================================================================
// STATEMENT IMPORT RESULT (resposta de POST /api/importacao)
//
// CAMADA:    Application (regra do sistema, sem HTTP e sem SQLite).
// USADO POR: StatementImportService
// =====================================================================

using System.Text.Json.Serialization;
using MyFinance.Application.Proposals.Dtos;

namespace MyFinance.Application.StatementImport.Dtos;

public record StatementImportResult(
    [property: JsonPropertyName("propostas")] List<Proposal> Proposals,
    [property: JsonPropertyName("avisos")] List<string> Warnings,
    [property: JsonPropertyName("origem")] string Source);
