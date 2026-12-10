using System.Text.RegularExpressions;
using BankFeeds.Core.Rates;
using BankFeeds.Core.Statements;

namespace BankFeeds.Core.Definitions;

public static partial class Currency
{
    public const string Reporting = "GBP";

    public static bool IsCode(string text) => CodeShape().IsMatch(text);

    public static decimal? ToGbp(BankTransaction row, ExchangeRates rates)
    {
        if (row.Currency == Reporting)
            return row.Amount;
        var rate = rates.For(row.Currency, Month.Of(row.BookedOn));
        return rate is null ? null : Money.ToPenny(row.Amount * rate.Value);
    }

    [GeneratedRegex(@"^[A-Z]{3}\z")]
    private static partial Regex CodeShape();
}
