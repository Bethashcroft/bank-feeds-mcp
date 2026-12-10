using System.Globalization;
using BankFeeds.Core.Definitions;

namespace BankFeeds.Core.Reports;

public static class CashFlowTable
{
    public const string NothingToShow = "No cash flow to show: nothing is loaded for a full month in which every account was open.";

    public static IReadOnlyList<string> Lines(IReadOnlyList<CashFlowMonth> months)
    {
        if (months.Count == 0)
            return [NothingToShow];
        var warnings = CashFlowWarnings.For(months);
        List<string> table = [$"{"Month to",-12}{"Opening",14}{"Income",14}{"Spending",14}{"Closing",14}", .. months.Select(Line)];
        return warnings.Count == 0 ? table : [.. table, "", "Figures that may be incomplete:", .. warnings];
    }

    static string Line(CashFlowMonth month) => string.Create(CultureInfo.InvariantCulture,
        $"{Month.EndOf(month.Month),-12:dd MMM yyyy}{month.Opening,14:#,##0.00}{month.Income,14:#,##0.00}{month.Spending,14:#,##0.00}{month.Closing,14:#,##0.00}");
}
