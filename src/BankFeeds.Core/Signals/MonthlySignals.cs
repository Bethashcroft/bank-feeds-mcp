using BankFeeds.Core.Definitions;
using BankFeeds.Core.Reports;

namespace BankFeeds.Core.Signals;

public static class MonthlySignals
{
    public static IReadOnlyList<Signal> For(Ledger ledger, DateOnly month)
    {
        var months = ledger.CashFlow;
        var known = KnownBooking.Each(ledger.Bookings);
        return [.. CashFalling.In(month, months), .. LatePayments.In(month, ledger, known), .. NewLargeSuppliers.In(month, months, known)];
    }
}
