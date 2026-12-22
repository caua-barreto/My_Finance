namespace MyFinance.Domain.Investments;

public class Equity:Investment
{
    public override string? Ticker {get; set;} // só precisa do nome técnico, que será puxado na API
}
