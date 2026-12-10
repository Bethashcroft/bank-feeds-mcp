using System.Globalization;
using BankFeeds.Core.Definitions;
using BankFeeds.Core.Reports;

namespace BankFeeds.Core.Signals;

static class NewLargeSuppliers
{
    public static IEnumerable<Signal> In(DateOnly month, IReadOnlyList<CashFlowMonth> months, IReadOnlyList<KnownBooking> known)
    {
        List<CashFlowMonth> before = [.. months.Where(each => each.Month < month).TakeLast(SignalLimits.MonthsOfHistory)];
        if (before.Count < SignalLimits.MonthsOfHistory)
            return [];
        var normal = before.Average(each => each.Spending);
        var firstDay = known.Min(row => row.Booking.BookedOn);
        return known.Where(row => row.Kind != MoneyKind.InternalTransfer && !row.IsOneSidedTransfer)
            .GroupBy(row => Counterparty.Of(row.Booking.Description))
            .Where(name => IsNew(name, month, known))
            .Select(name => (Name: name.Key, Paid: PaidIn(month, name)))
            .Where(supplier => supplier.Paid > 0 && supplier.Paid * 100 >= normal * SignalLimits.LargeSupplierPercent)
            .OrderBy(supplier => supplier.Name, StringComparer.Ordinal)
            .Select(supplier => New(supplier.Name, supplier.Paid, normal, month, firstDay));
    }

    static decimal PaidIn(DateOnly month, IEnumerable<KnownBooking> rows) =>
        -KnownBooking.Total(rows.Where(row => Month.Of(row.Booking.BookedOn) == month), MoneyKind.Spending);

    static bool IsNew(IEnumerable<KnownBooking> rows, DateOnly month, IReadOnlyList<KnownBooking> known)
    {
        var first = rows.MinBy(row => row.Booking.BookedOn)!;
        return first.Kind == MoneyKind.Spending && Month.Of(first.Booking.BookedOn) == month && HasHistory(first.Booking.AccountId, month, known);
    }

    static bool HasHistory(string accountId, DateOnly month, IReadOnlyList<KnownBooking> known) =>
        Enumerable.Range(1, SignalLimits.MonthsOfHistory).All(back =>
            known.Any(row => row.Booking.AccountId == accountId && Month.Of(row.Booking.BookedOn) == month.AddMonths(-back)));

    static Signal New(string supplier, decimal paid, decimal normal, DateOnly month, DateOnly firstDay) => new(
        SignalKind.NewLargeSupplier,
        string.Create(CultureInfo.InvariantCulture, $"{supplier} was paid {Money.InPounds(paid)} in {month:MMMM yyyy}. No earlier payment to it is loaded, going back to {firstDay:dd MMM yyyy}. Spending in the {SignalLimits.MonthsOfHistory} months before averaged {Money.InPounds(normal)} a month."),
        paid,
        supplier);
}
