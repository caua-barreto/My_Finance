namespace MyFinance.Domain.Investments;

public class FixedIncome:Investment
{

    public override string? Ticker {get; set;}
    public decimal? PrefixRate {get; set;}

    public DateTime LastDate {get; set;} // quando o título vence

    public decimal? PosfixRate {get; set;} // se um deles for null, a outra opção será considera apenas pro válido!
}
