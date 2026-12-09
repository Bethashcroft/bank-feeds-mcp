namespace BankFeeds.Core.Rates;

public sealed class ExchangeRates(IReadOnlyList<ExchangeRate> all)
{
    public static readonly ExchangeRates None = new([]);

    readonly Dictionary<(string Currency, DateOnly Month), decimal> byMonth =
        all.ToDictionary(rate => (rate.Currency, rate.Month), rate => rate.GbpPerUnit);

    public IReadOnlyList<ExchangeRate> All => all;

    public decimal? For(string currency, DateOnly month) =>
        byMonth.TryGetValue((currency, month), out var rate) ? rate : null;
}
