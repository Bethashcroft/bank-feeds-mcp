using BankFeeds.Core.Definitions;

namespace BankFeeds.Core.Tests.Definitions;

public class MonthTests
{
    [Theory]
    [InlineData("2026-02-14", "2026-02-01", "2026-02-28")]
    [InlineData("2028-02-29", "2028-02-01", "2028-02-29")]
    [InlineData("2026-04-30", "2026-04-01", "2026-04-30")]
    [InlineData("2025-12-31", "2025-12-01", "2025-12-31")]
    public void A_month_runs_from_the_first_to_the_last_calendar_day(string day, string first, string last)
    {
        var month = Month.Of(DateOnly.Parse(day));

        Assert.Equal(DateOnly.Parse(first), month);
        Assert.Equal(DateOnly.Parse(last), Month.EndOf(month));
    }
}
