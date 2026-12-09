using BankFeeds.Core.Rates;
using BankFeeds.Core.Setup;

namespace BankFeeds.Core.Tests.Rates;

public class ExchangeRatesFileTests
{
    const string Header = "currency,month,gbp_per_unit\n";
    const string BadRate = "should be a number above 0 and no more than 10, with at most 8 decimal places.";

    [Fact]
    public void Reads_each_rate_for_its_month()
    {
        var rates = ExchangeRatesFile.Read(Header + "EUR,2026-03,0.8550\nEUR,2026-04,0.86\n");

        Assert.Equal([new ExchangeRate("EUR", new DateOnly(2026, 3, 1), 0.8550m), new ExchangeRate("EUR", new DateOnly(2026, 4, 1), 0.86m)], rates.All);
        Assert.Equal(0.86m, rates.For("EUR", new DateOnly(2026, 4, 1)));
        Assert.Null(rates.For("EUR", new DateOnly(2026, 5, 1)));
    }

    [Theory]
    [InlineData("", "exchange_rates.csv should start with the header \"currency,month,gbp_per_unit\".")]
    [InlineData(Header + "EUR,2026-03\n", "exchange_rates.csv line 2 should have 3 fields, not 2.")]
    [InlineData(Header + "eur,2026-03,0.85\n", "exchange_rates.csv line 2: \"eur\" is not a three-letter currency code.")]
    [InlineData(Header + "GBP,2026-03,1\n", "exchange_rates.csv line 2: GBP needs no rate.")]
    [InlineData(Header + "EUR,2026-3,0.85\n", "exchange_rates.csv line 2: month \"2026-3\" is not in the form yyyy-MM.")]
    [InlineData(Header + "EUR,2026-03,abc\n", "exchange_rates.csv line 2: rate \"abc\" " + BadRate)]
    [InlineData(Header + "EUR,2026-03,0\n", "exchange_rates.csv line 2: rate \"0\" " + BadRate)]
    [InlineData(Header + "EUR,2026-03,12\n", "exchange_rates.csv line 2: rate \"12\" " + BadRate)]
    [InlineData(Header + "EUR,2026-03,0.123456789\n", "exchange_rates.csv line 2: rate \"0.123456789\" " + BadRate)]
    [InlineData(Header + "EUR,2026-03,0.85\nEUR,2026-03,0.86\n", "exchange_rates.csv lists the EUR rate for 2026-03 more than once.")]
    public void Refuses_an_exchange_rates_file_it_cannot_trust(string csv, string problem)
    {
        var error = Assert.Throws<SetupException>(() => ExchangeRatesFile.Read(csv));

        Assert.Equal(problem, error.Message);
    }

    [Fact]
    public void Refuses_a_statements_folder_with_no_exchange_rates_file()
    {
        var folder = Directory.CreateTempSubdirectory("bankfeeds-");
        try
        {
            var error = Assert.Throws<SetupException>(() => ExchangeRatesFile.Load(folder.FullName));

            Assert.Equal($"There is no exchange_rates.csv in {folder.FullName}.", error.Message);
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }
}
