// =====================================================================
// ASSET CLASSES (classes de ativos)
//
// O QUE FAZ: os nomes de classe que aparecem na tela e na análise da IA.
// CAMADA:    Domain (regra pura: não conhece banco, HTTP nem IA).
// USADO POR: PortfolioService, BrapiAssetClassifier
//
// Os textos são exibidos como estão, por isso ficam em português.
// =====================================================================

namespace MyFinance.Domain.Investments;

public static class AssetClasses
{
    public const string Stocks = "Ações";
    public const string RealEstateFunds = "Fundos imobiliários";
    public const string Etfs = "ETFs";
    public const string International = "Internacional";
    public const string FixedIncome = "Renda fixa";
}
