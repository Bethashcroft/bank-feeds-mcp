using BankFeeds.Core.Cleaning;
using BankFeeds.Core.Definitions;
using CsvHelper;

namespace BankFeeds.Core.Statements;

public static class Harbourline
{
    public static readonly StatementFormat V1 = new("harbourline-v1", "Harbourline Bank", ["timestamp", "counterparty", "reference", "amount", "currency", "direction"], Read);

    static BankTransaction Read(CsvReader row, RowCheck check)
    {
        var bookedAt = check.UtcTime("timestamp", row.GetString("timestamp"));
        return new(
            row.LineNumber,
            bookedAt is { } time ? UkDate.Of(time) : default,
            check.AmountInDirection("amount", row.GetString("amount"), "direction", row.GetString("direction")),
            check.CurrencyCode("currency", row.GetString("currency")),
            Description(row, check),
            bookedAt);
    }

    static string Description(CsvReader row, RowCheck check)
    {
        var counterparty = check.Text("counterparty", row.GetString("counterparty"));
        var reference = row.GetString("reference");
        return counterparty is null || string.IsNullOrWhiteSpace(reference)
            ? counterparty!
            : check.Text("counterparty with its reference", $"{counterparty} {reference}");
    }
}
