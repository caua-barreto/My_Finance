namespace MyFinance.API.Features;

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


public class FixedIncome:Investment
{

    public override string? Ticker {get; set;}
    public decimal? PrefixRate {get; set;}

    public DateTime LastDate {get; set;} // quando o título vence

    public decimal? PosfixRate {get; set;} // se um deles for null, a outra opção será considera apenas pro válido!
}

public class Equity:Investment
{
    public override string? Ticker {get; set;} // só precisa do nome técnico, que será puxado na API
}
    