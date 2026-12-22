namespace MyFinance.Domain.Investments;

public enum InvestmentType
{
    Equity = 1,
    
    FixedIncome = 2
}


public abstract class Investment
{
    public int Id {get; set;}

    public int Quantity {get; set;}

    public decimal AveragePrice { get; set; }
    public DateTime Date {get; set;}
    public InvestmentType Type {get; set;}

    public abstract string? Ticker {get; set;}



}
