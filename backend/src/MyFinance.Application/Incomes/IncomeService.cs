// =====================================================================
// SERVIÇO DE RENDA (perfil da pessoa)
//
// O QUE FAZ: guarda a renda mensal e a descrição livre dos objetivos.
// CAMADA:    Application (regra do sistema, sem HTTP).
// USADO POR: IncomeEndpoints
// =====================================================================

using Microsoft.EntityFrameworkCore;
using MyFinance.Application.Abstractions;
using MyFinance.Application.Incomes.Dtos;
using MyFinance.Domain.Incomes;

namespace MyFinance.Application.Incomes;

public class IncomeService(IAppDbContext db)
{
    /// <summary>A primeira renda cadastrada, ou null se ainda não houver.</summary>
    public async Task<IncomeResponse?> GetFirstAsync() =>
        await db.Incomes.FirstOrDefaultAsync() is { } income ? IncomeResponse.From(income) : null;

    public async Task<IncomeResponse> CreateAsync(CreateIncomeRequest request)
    {
        var income = new Income
        {
            Id = request.Id,
            MonthlyIncome = request.MonthlyIncome,
            GoalsDescription = request.GoalsDescription,
        };
        db.Incomes.Add(income);
        await db.SaveChangesAsync();
        return IncomeResponse.From(income);
    }
}
