using System.Globalization;
using BankFeeds.Core.Definitions;
using BankFeeds.Core.Rates;
using BankFeeds.Core.Statements;

namespace BankFeeds.Core.Tests.Definitions;

public class CurrencyTests
{
    static readonly ExchangeRates Rates = new(
    [
        new ExchangeRate("EUR", new DateOnly(2026, 3, 1), 0.85m),
        new ExchangeRate("EUR", new DateOnly(2026, 4, 1), 0.86m),
        new ExchangeRate("USD", new DateOnly(2026, 4, 1), 0.5m),
    ]);

    static BankTransaction Row(decimal amount, string currency, DateOnly bookedOn) => new(2, bookedOn, amount, currency, "CARD SALES");

    [Fact]
    public void Leaves_pounds_as_they_are()
    {
        Assert.Equal(-4.20m, Currency.ToGbp(Row(-4.20m, "GBP", new DateOnly(2026, 4, 3)), ExchangeRates.None));
    }

    [Fact]
    public void Converts_at_the_rate_for_the_month_of_the_uk_date()
    {
        Assert.Equal(32.68m, Currency.ToGbp(Row(38.00m, "EUR", new DateOnly(2026, 4, 1)), Rates));
    }

    [Theory]
    [InlineData("0.05", "0.03")]
    [InlineData("-0.05", "-0.03")]
    [InlineData("0.03", "0.02")]
    [InlineData("0.01", "0.01")]
    public void Rounds_half_a_penny_away_from_zero(string dollars, string pounds)
    {
        Assert.Equal(Money(pounds), Currency.ToGbp(Row(Money(dollars), "USD", new DateOnly(2026, 4, 9)), Rates));
    }

    static decimal Money(string text) => decimal.Parse(text, CultureInfo.InvariantCulture);

    [Fact]
    public void Gives_no_amount_when_there_is_no_rate_for_that_month()
    {
        Assert.Null(Currency.ToGbp(Row(10.00m, "EUR", new DateOnly(2026, 5, 2)), Rates));
    }
}
