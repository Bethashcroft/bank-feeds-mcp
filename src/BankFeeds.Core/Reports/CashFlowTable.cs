using System.Globalization;
using BankFeeds.Core.Definitions;

namespace BankFeeds.Core.Reports;

public static class CashFlowTable
{
    public static IReadOnlyList<string> Lines(IReadOnlyList<CashFlowMonth> months)
    {
        if (months.Count == 0)
            return ["No cash flow to show: nothing is loaded for a full month in which every account was open."];
        List<string> warnings = [.. months.SelectMany(Warnings), .. months.Where(month => month.CarriesEarlierGaps).Take(1).Select(CarriedFrom)];
        List<string> table = [$"{"Month to",-12}{"Opening",14}{"Income",14}{"Spending",14}{"Closing",14}", .. months.Select(Line)];
        return warnings.Count == 0 ? table : [.. table, "", "Figures that may be incomplete:", .. warnings];
    }

    static string Line(CashFlowMonth month) => string.Create(CultureInfo.InvariantCulture,
        $"{EndOf(month),-12}{month.Opening,14:#,##0.00}{month.Income,14:#,##0.00}{month.Spending,14:#,##0.00}{month.Closing,14:#,##0.00}");

    static IEnumerable<string> Warnings(CashFlowMonth month) => month.Warnings.Select(warning => $"{EndOf(month)}: {warning}");

    static string CarriedFrom(CashFlowMonth month) => string.Create(CultureInfo.InvariantCulture,
        $"From {month.Month:MMMM yyyy}, cash also carries over anything missing from earlier months.");

    static string EndOf(CashFlowMonth month) => Month.EndOf(month.Month).ToString("dd MMM yyyy", CultureInfo.InvariantCulture);
}
