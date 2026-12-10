using BankFeeds.Core.Definitions;

namespace BankFeeds.Seed;

public sealed record LedgerRow(
    DateOnly Date,
    string Description,
    decimal Amount,
    string Currency = "GBP",
    DateTimeOffset? Utc = null,
    string Reference = "")
{
    internal static LedgerRow At(DateTimeOffset utc, string counterparty, string reference, decimal amount, string currency = "GBP") =>
        new(UkDate.Of(utc), counterparty, amount, currency, utc, reference);
}
