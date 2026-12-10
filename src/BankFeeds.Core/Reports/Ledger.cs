using BankFeeds.Core.Accounts;
using BankFeeds.Core.Definitions;

namespace BankFeeds.Core.Reports;

public sealed record Ledger(IReadOnlyList<Account> Accounts, IReadOnlyList<Booking> Bookings, IReadOnlyList<DataGap> Gaps)
{
    public DateOnly? FirstDate => Bookings.Min(booking => (DateOnly?)booking.BookedOn);

    public DateOnly? LatestDate => Bookings.Max(booking => (DateOnly?)booking.BookedOn);

    public Periods? Periods => LatestDate is { } latest ? Definitions.Periods.AsOf(latest) : null;

    public IEnumerable<string> MissingTransactions =>
        Reports.MissingTransactions.Each(Accounts, Bookings, Reports.CashFlow.LastDay(Bookings, Gaps)).Select(missing => missing.Warning);

    public IReadOnlyList<CashFlowMonth> CashFlow => Reports.CashFlow.ByMonth(Accounts, Bookings, Gaps);
}
