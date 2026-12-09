using BankFeeds.Core.Definitions;

namespace BankFeeds.Core.Tests.Definitions;

public class UkDateTests
{
    [Theory]
    [InlineData("2026-01-31T23:30:00Z", "2026-01-31")]
    [InlineData("2026-03-29T00:59:59Z", "2026-03-29")]
    [InlineData("2026-03-31T23:30:00Z", "2026-04-01")]
    [InlineData("2026-10-24T23:30:00Z", "2026-10-25")]
    [InlineData("2026-10-25T23:30:00Z", "2026-10-25")]
    public void Gives_the_date_in_the_uk_at_that_moment(string utc, string ukDate)
    {
        Assert.Equal(DateOnly.Parse(ukDate), UkDate.Of(DateTimeOffset.Parse(utc)));
    }
}
