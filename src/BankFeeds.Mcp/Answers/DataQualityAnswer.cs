using BankFeeds.Core.Definitions;
using BankFeeds.Core.Reports;

namespace BankFeeds.Mcp.Answers;

public sealed record DataQualityAnswer(DateOnly? From, DateOnly? To, DataQuality Statements, IReadOnlyList<string> Warnings, Periods? Dates)
{
    public const int MostRowsListed = 100;

    public static DataQualityAnswer For(Ledger ledger, DataQuality quality) => new(
        ledger.FirstDate,
        ledger.LatestDate,
        quality with { HeldBackRows = [.. quality.HeldBackRows.Take(MostRowsListed)] },
        [.. ledger.MissingTransactions, .. LeftOut(quality.HeldBackRows.Count)],
        ledger.Periods);

    static IEnumerable<string> LeftOut(int rows)
    {
        if (rows > MostRowsListed)
            yield return $"Only the first {MostRowsListed} of {rows} held-back rows are listed.";
    }
}
