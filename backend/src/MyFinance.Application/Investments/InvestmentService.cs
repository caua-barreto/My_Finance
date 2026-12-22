// =====================================================================
// SERVIÇO DE INVESTIMENTOS (cadastro)
//
// O QUE FAZ: lista, cria, corrige e exclui investimentos.
// CAMADA:    Application (regra do sistema, sem HTTP).
// USADO POR: InvestmentEndpoints
//
// O preço de hoje não é tratado aqui: ver PortfolioService.
//
// LEGENDA:
//   Equity      = renda variável (ações, FIIs, ETFs)
//   FixedIncome = renda fixa (CDB, Tesouro, LCI)
// =====================================================================

using Microsoft.EntityFrameworkCore;
using MyFinance.Application.Abstractions;
using MyFinance.Application.Common;
using MyFinance.Application.Investments.Dtos;
using MyFinance.Domain.Investments;

namespace MyFinance.Application.Investments;

public class InvestmentService(IAppDbContext db)
{
    private const string TickerRequired = "O ticker é obrigatório.";

    public async Task<List<InvestmentResponse>> ListAsync()
    {
        var investments = await db.Investments.ToListAsync();
        return investments.Select(InvestmentResponse.From).ToList();
    }

    public async Task<OperationResult<EquityResponse>> CreateEquityAsync(CreateEquityRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Ticker)) return OperationResult<EquityResponse>.Invalid(TickerRequired);

        var equity = new Equity
        {
            Ticker = request.Ticker.ToUpperInvariant(), // padroniza em maiúsculas (petr4 → PETR4)
            Quantity = request.Quantity,
            AveragePrice = request.AveragePrice,
            Date = request.Date,
            Type = InvestmentType.Equity,
        };

        db.Equities.Add(equity);
        await db.SaveChangesAsync();
        return OperationResult<EquityResponse>.Success((EquityResponse)InvestmentResponse.From(equity));
    }

    public async Task<OperationResult<FixedIncomeResponse>> CreateFixedIncomeAsync(CreateFixedIncomeRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Ticker)) return OperationResult<FixedIncomeResponse>.Invalid(TickerRequired);

        var fixedIncome = new FixedIncome
        {
            Ticker = request.Ticker.ToUpperInvariant(),
            Quantity = request.Quantity,
            AveragePrice = request.AveragePrice,
            Date = request.Date,
            LastDate = request.LastDate,
            PrefixRate = request.PrefixRate,
            PosfixRate = request.PosfixRate,
            Type = InvestmentType.FixedIncome,
        };

        db.FixedIncomes.Add(fixedIncome);
        await db.SaveChangesAsync();
        return OperationResult<FixedIncomeResponse>.Success((FixedIncomeResponse)InvestmentResponse.From(fixedIncome));
    }

    /// <summary>Altera só os campos enviados; os nulos ficam como estão.</summary>
    public async Task<OperationResult<InvestmentResponse>> UpdateAsync(int id, UpdateInvestmentRequest request)
    {
        var investment = await db.Investments.FindAsync(id);
        if (investment is null) return OperationResult<InvestmentResponse>.NotFound();
        if (request.Quantity is <= 0) return OperationResult<InvestmentResponse>.Invalid("A quantidade precisa ser maior que zero.");
        if (request.AveragePrice is <= 0) return OperationResult<InvestmentResponse>.Invalid("O preço médio precisa ser maior que zero.");

        if (request.Quantity is { } quantity) investment.Quantity = quantity;
        if (request.AveragePrice is { } averagePrice) investment.AveragePrice = averagePrice;
        if (request.Date is { } date) investment.Date = date;
        if (!string.IsNullOrWhiteSpace(request.Ticker)) investment.Ticker = request.Ticker.Trim().ToUpperInvariant();
        await db.SaveChangesAsync();
        return OperationResult<InvestmentResponse>.Success(InvestmentResponse.From(investment));
    }

    /// <summary>false quando o investimento não existe.</summary>
    public async Task<bool> DeleteAsync(int id)
    {
        var investment = await db.Investments.FindAsync(id);
        if (investment is null) return false;
        db.Investments.Remove(investment);
        await db.SaveChangesAsync();
        return true;
    }
}
