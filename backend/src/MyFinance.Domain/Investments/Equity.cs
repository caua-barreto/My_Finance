// =====================================================================
// EQUITY (renda variável)
//
// O QUE FAZ: ações, FIIs, ETFs, BDRs e moedas: tudo que tem preço no mercado.
// CAMADA:    Domain (regra pura: não conhece banco, HTTP nem IA).
// USADO POR: InvestmentService, PortfolioService, ProposalApplier
// =====================================================================

namespace MyFinance.Domain.Investments;

public class Equity : Investment
{
    /// <summary>Só o código técnico; o preço vem das fontes de cotação.</summary>
    public override string? Ticker { get; set; }
}
