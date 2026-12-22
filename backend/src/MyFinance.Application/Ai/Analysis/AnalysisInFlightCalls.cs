// =====================================================================
// ANALYSIS IN FLIGHT CALLS (análises em andamento)
//
// CAMADA:    Application (regra do sistema, sem HTTP e sem SQLite).
// USADO POR: FinancialAnalyst
//
// Classe própria só para a injeção de dependência: ver InFlightCalls.
// =====================================================================

using MyFinance.Application.Ai.Dtos;
using MyFinance.Application.Common;

namespace MyFinance.Application.Ai.Analysis;

/// <summary>A versão usada pela IA, mantida com o nome antigo.</summary>
public class AnalysisInFlightCalls : InFlightCalls<FinancialAnalysis>;
