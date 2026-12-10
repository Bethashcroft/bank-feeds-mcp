using System.Globalization;
using BankFeeds.Core.Definitions;
using BankFeeds.Core.Reports;
using ModelContextProtocol;

namespace BankFeeds.Mcp.Answers;

public sealed record MonthOfCash(DateOnly MonthEnd, CashFigures Figures);

public sealed record CashFlowAnswer(
    string Currency,
    DateOnly From,
    DateOnly To,
    CashFigures Total,
    IReadOnlyList<MonthOfCash> Months,
    IReadOnlyList<string> Warnings,
    Periods? Dates)
{
    public static CashFlowAnswer For(Ledger ledger, MonthRange asked)
    {
        var all = ledger.CashFlow;
        if (all.Count == 0)
            throw new McpException(CashFlowTable.NothingToShow);
        List<CashFlowMonth> months = [.. all.Where(asked.Includes)];
        if (months.Count == 0)
            throw new McpException($"There is no cash flow for those months. The figures run from {Name(all[0].Month)} to {Name(all[^1].Month)}.");
        return new CashFlowAnswer(
            Currency: Core.Definitions.Currency.Reporting,
            From: months[0].Month,
            To: Month.EndOf(months[^1].Month),
            Total: CashFigures.Over(months),
            Months: [.. months.Select(month => new MonthOfCash(Month.EndOf(month.Month), month.Figures))],
            Warnings: [.. CashFlowWarnings.For(months), .. NotLoaded(asked, all), .. NotFinished(months[^1], ledger.LatestDate)],
            Dates: ledger.Periods);
    }

    static IEnumerable<string> NotLoaded(MonthRange asked, IReadOnlyList<CashFlowMonth> all)
    {
        if (asked.From < all[0].Month)
            yield return $"There are no figures before {Name(all[0].Month)}.";
        if (asked.To > all[^1].Month)
            yield return $"There are no figures after {Name(all[^1].Month)}.";
    }

    static IEnumerable<string> NotFinished(CashFlowMonth last, DateOnly? latestDate)
    {
        if (latestDate < Month.EndOf(last.Month))
            yield return string.Create(CultureInfo.InvariantCulture, $"The latest transaction loaded is dated {latestDate:dd MMM yyyy}, so {Name(last.Month)} may not be complete.");
    }

    static string Name(DateOnly month) => month.ToString("MMMM yyyy", CultureInfo.InvariantCulture);
}
