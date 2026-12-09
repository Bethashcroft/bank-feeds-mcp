namespace BankFeeds.Core.Rates;

public sealed record ExchangeRate(string Currency, DateOnly Month, decimal GbpPerUnit);
