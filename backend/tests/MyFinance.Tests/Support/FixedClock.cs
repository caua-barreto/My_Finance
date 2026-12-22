// =====================================================================
// FIXED CLOCK (relógio parado em 19/12/2026)
// =====================================================================

using Microsoft.Extensions.Configuration;

namespace MyFinance.Tests.Support;

public class FixedClock : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => new(2026, 12, 19, 12, 0, 0, TimeSpan.Zero);
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
}
