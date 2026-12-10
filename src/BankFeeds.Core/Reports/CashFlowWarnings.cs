using System.Globalization;
using BankFeeds.Core.Definitions;

namespace BankFeeds.Core.Reports;

public static class CashFlowWarnings
{
    public static IReadOnlyList<string> For(IReadOnlyList<CashFlowMonth> months) =>
        [.. months.SelectMany(InMonth), .. months.Where(month => month.CarriesEarlierGaps).Take(1).Select(CarriedFrom)];

    static IEnumerable<string> InMonth(CashFlowMonth month) =>
        month.Warnings.Select(warning => string.Create(CultureInfo.InvariantCulture, $"{Month.EndOf(month.Month):dd MMM yyyy}: {warning}"));

    static string CarriedFrom(CashFlowMonth month) => string.Create(CultureInfo.InvariantCulture,
        $"From {month.Month:MMMM yyyy}, cash also carries over anything missing from earlier months.");
}
