// =====================================================================
// INVESTMENT (investimento)
//
// O QUE FAZ: os campos comuns a todo investimento.
//            Os dois tipos (Equity e FixedIncome) dividem a mesma tabela.
// CAMADA:    Domain (regra pura: não conhece banco, HTTP nem IA).
// USADO POR: InvestmentService, PortfolioService, ProposalApplier
// =====================================================================

namespace MyFinance.Domain.Investments;

public enum InvestmentType
{
    Equity = 1,
    FixedIncome = 2,
}

public abstract class Investment
{
    public int Id { get; set; }
    public int Quantity { get; set; }

    /// <summary>Preço médio de compra, em reais.</summary>
    public decimal AveragePrice { get; set; }

    public DateTime Date { get; set; }
    public InvestmentType Type { get; set; }

    /// <summary>Código do ativo (PETR4) ou nome do título (LCI BTG 2027).</summary>
    public abstract string? Ticker { get; set; }
}
