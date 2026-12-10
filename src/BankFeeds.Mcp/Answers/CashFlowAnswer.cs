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
        var (first, last) = (all[0].Month, all[^1].Month);
        List<CashFlowMonth> months = [.. all.Where(month => asked.Includes(month.Month))];
        if (months.Count == 0)
            throw Notes.NothingThen(first, last);
        return new CashFlowAnswer(
            Currency: Core.Definitions.Currency.Reporting,
            From: months[0].Month,
            To: Month.EndOf(months[^1].Month),
            Total: CashFigures.Over(months),
            Months: [.. months.Select(month => new MonthOfCash(Month.EndOf(month.Month), month.Figures))],
            Warnings: [.. CashFlowWarnings.For(months), .. Notes.NotLoaded(asked, first, last), .. Notes.NotFinished(months[^1].Month, ledger.LatestDate)],
            Dates: ledger.Periods);
    }
}
