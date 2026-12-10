using BankFeeds.Core.Definitions;
using BankFeeds.Core.Reports;
using ModelContextProtocol;

namespace BankFeeds.Mcp.Answers;

public sealed record ListedTransaction(DateOnly Date, string Account, string Name, string Description, MoneyKind Kind, decimal Amount, string Currency, decimal AmountInPounds)
{
    public static ListedTransaction From(KnownBooking row) => new(
        row.Booking.BookedOn,
        row.Booking.AccountId,
        Counterparty.Of(row.Booking.Description),
        row.Booking.Description,
        row.Kind,
        row.Booking.Amount,
        row.Booking.Currency,
        row.Booking.AmountGbp);

    public bool Mentions(string text) =>
        Name.Contains(text, StringComparison.OrdinalIgnoreCase) || Description.Contains(text, StringComparison.OrdinalIgnoreCase);
}

public sealed record TransactionsAnswer(
    DateOnly From,
    DateOnly To,
    int Found,
    decimal Income,
    decimal Spending,
    IReadOnlyList<ListedTransaction> Transactions,
    IReadOnlyList<string> Warnings,
    Periods? Dates)
{
    public const int MostListed = 100;

    public static TransactionsAnswer For(Ledger ledger, MonthRange asked, string? name)
    {
        if (ledger.Periods is not { } dates || ledger.FirstDate is not { } firstDate)
            throw new McpException("No transactions are loaded.");
        var (first, last) = (Month.Of(firstDate), dates.ThisMonth.From);
        var period = asked.Within(first, last) ?? throw Notes.NothingThen(first, last);
        var text = name?.Trim() ?? "";
        List<KnownBooking> found = [.. KnownBooking.Each(ledger.Bookings).Where(row => period.Includes(row.Booking.BookedOn) && ListedTransaction.From(row).Mentions(text))];
        return new TransactionsAnswer(
            period.From,
            period.To,
            found.Count,
            KnownBooking.Total(found, MoneyKind.Income),
            -KnownBooking.Total(found, MoneyKind.Spending),
            [.. BiggestFirst(found).Take(MostListed)],
            [.. found.Where(row => row.IsOneSidedTransfer).Select(row => row.OneSidedWarning), .. ledger.WarningsIn(period), .. Notes.NotLoaded(asked, first, last), .. Notes.NotFinished(Month.Of(period.To), dates.LatestDate), .. HowManyListed(found.Count, text)],
            dates);
    }

    static IEnumerable<ListedTransaction> BiggestFirst(IEnumerable<KnownBooking> rows) =>
        rows.Select(ListedTransaction.From)
            .OrderByDescending(row => Math.Abs(row.AmountInPounds))
            .ThenBy(row => row.Date)
            .ThenBy(row => row.Description, StringComparer.Ordinal);

    static IEnumerable<string> HowManyListed(int found, string text)
    {
        if (found == 0)
            yield return text == "" ? "There are no transactions in these months." : $"No transaction in these months has \"{text}\" in its name or description.";
        if (found > MostListed)
            yield return $"Only the biggest {MostListed} of {found} transactions are listed.";
    }
}
