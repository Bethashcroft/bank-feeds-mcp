using BankFeeds.Core.Definitions;
using BankFeeds.Core.Reports;
using BankFeeds.Core.Signals;
using ModelContextProtocol;

namespace BankFeeds.Mcp.Answers;

public sealed record SignalsAnswer(DateOnly From, DateOnly To, IReadOnlyList<Signal> Signals, IReadOnlyList<string> Warnings, Periods? Dates)
{
    public static SignalsAnswer For(Ledger ledger, DateOnly? asked)
    {
        var all = ledger.CashFlow;
        if (all.Count == 0)
            throw new McpException(CashFlowTable.NothingToShow);
        var wanted = asked ?? ledger.Periods?.ThisMonth.From ?? all[^1].Month;
        if (all.All(month => month.Month != wanted))
            throw Notes.NothingThen(all[0].Month, all[^1].Month);
        var compared = new Period(wanted.AddMonths(-SignalLimits.MonthsOfHistory), wanted);
        return new SignalsAnswer(
            wanted,
            Month.EndOf(wanted),
            MonthlySignals.For(ledger, wanted),
            [.. CashFlowWarnings.For([.. all.Where(month => compared.Includes(month.Month))]), .. Notes.NotFinished(wanted, ledger.LatestDate), .. TooLittleHistory(wanted, all[0].Month)],
            ledger.Periods);
    }

    static IEnumerable<string> TooLittleHistory(DateOnly month, DateOnly firstMonth)
    {
        if (month < firstMonth.AddMonths(SignalLimits.RegularPayments))
            yield return $"{Notes.Name(month)} has fewer than {SignalLimits.RegularPayments} full months loaded before it, so a late payment or a new supplier could be missed.";
    }
}
