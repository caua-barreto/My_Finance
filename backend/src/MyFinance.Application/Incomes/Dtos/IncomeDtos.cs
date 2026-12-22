// =====================================================================
// INCOME DTOS (dados que entram e saem das rotas de renda)
//
// CAMADA:    Application (regra do sistema, sem HTTP e sem SQLite).
// USADO POR: IncomeService, IncomeEndpoints
// =====================================================================

using MyFinance.Domain.Incomes;

namespace MyFinance.Application.Incomes.Dtos;

// O que o cliente envia para cadastrar a renda. O Id é aceito porque sempre fez parte do contrato.
public record CreateIncomeRequest
{
    public int Id { get; init; }
    public decimal MonthlyIncome { get; init; }
    public string? GoalsDescription { get; init; }
}

public record IncomeResponse
{
    public int Id { get; init; }
    public decimal MonthlyIncome { get; init; }
    public string? GoalsDescription { get; init; }

    public static IncomeResponse From(Income i) => new()
    {
        Id = i.Id, MonthlyIncome = i.MonthlyIncome, GoalsDescription = i.GoalsDescription,
    };
}
