// =====================================================================
// FIXED INCOME (renda fixa)
//
// O QUE FAZ: CDB, Tesouro, LCI e parecidos.
// CAMADA:    Domain (regra pura: não conhece banco, HTTP nem IA).
// USADO POR: InvestmentService, PortfolioService
//
// LEGENDA:
//   PrefixRate = taxa prefixada, em % ao ano (12 = 12% ao ano)
//   PosfixRate = % do indexador (110 = 110% do CDI)
//   LastDate   = vencimento do título
// Se uma das taxas for nula, vale a outra.
// =====================================================================

namespace MyFinance.Domain.Investments;

public class FixedIncome : Investment
{
    public override string? Ticker { get; set; }
    public decimal? PrefixRate { get; set; }
    public DateTime LastDate { get; set; }
    public decimal? PosfixRate { get; set; }
}
