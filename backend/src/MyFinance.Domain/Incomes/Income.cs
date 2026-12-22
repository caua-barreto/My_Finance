// =====================================================================
// INCOME (renda e perfil)
//
// O QUE FAZ: a renda mensal e a descrição livre dos objetivos da pessoa.
// CAMADA:    Domain (regra pura: não conhece banco, HTTP nem IA).
// USADO POR: IncomeService
// =====================================================================

namespace MyFinance.Domain.Incomes;

public class Income
{
    public int Id { get; set; }
    public decimal MonthlyIncome { get; set; }
    public string? GoalsDescription { get; set; }
}
