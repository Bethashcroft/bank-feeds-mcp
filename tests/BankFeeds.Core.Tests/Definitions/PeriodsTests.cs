using BankFeeds.Core.Definitions;

namespace BankFeeds.Core.Tests.Definitions;

public class PeriodsTests
{
    [Theory]
    [InlineData("2026-11-30", "2026-11-01", "2026-11-30", "2026-07-01", "2026-09-30")]
    [InlineData("2026-09-30", "2026-09-01", "2026-09-30", "2026-04-01", "2026-06-30")]
    [InlineData("2026-10-01", "2026-10-01", "2026-10-31", "2026-07-01", "2026-09-30")]
    [InlineData("2028-02-14", "2028-02-01", "2028-02-29", "2027-10-01", "2027-12-31")]
    public void Counts_this_month_and_last_quarter_from_the_latest_date(string latest, string monthFrom, string monthTo, string quarterFrom, string quarterTo)
    {
        var periods = Periods.AsOf(DateOnly.Parse(latest));

        Assert.Equal(DateOnly.Parse(latest), periods.LatestDate);
        Assert.Equal(new Period(DateOnly.Parse(monthFrom), DateOnly.Parse(monthTo)), periods.ThisMonth);
        Assert.Equal(new Period(DateOnly.Parse(quarterFrom), DateOnly.Parse(quarterTo)), periods.LastQuarter);
    }
}
