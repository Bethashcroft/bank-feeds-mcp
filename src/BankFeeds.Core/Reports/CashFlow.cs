using BankFeeds.Core.Accounts;
using BankFeeds.Core.Definitions;

namespace BankFeeds.Core.Reports;

public static class CashFlow
{
    public static IReadOnlyList<CashFlowMonth> ByMonth(IReadOnlyList<Account> accounts, IReadOnlyList<Booking> bookings, IReadOnlyList<DataGap> gaps)
    {
        if (accounts.Count == 0 || LastDay(bookings, gaps) is not { } lastDay)
            return [];
        var known = KnownBooking.Each(bookings);
        var first = Month.FirstFullFrom(accounts.Max(account => account.OpeningDate));
        var opening = accounts.Sum(account => account.OpeningBalance) + Net([.. known.Where(row => row.Booking.BookedOn < first)]);
        var missing = MissingTransactions.Each(accounts, bookings, lastDay);
        var months = new List<CashFlowMonth>();
        for (var month = first; month <= lastDay; month = month.AddMonths(1))
        {
            List<KnownBooking> rows = [.. known.Where(row => Month.Of(row.Booking.BookedOn) == month)];
            months.Add(new CashFlowMonth(month, opening, KnownBooking.Total(rows, MoneyKind.Income), -KnownBooking.Total(rows, MoneyKind.Spending),
                [.. rows.Where(row => row.IsOneSidedTransfer).Select(row => row.OneSidedWarning), .. MissingTransactions.WarningsFor(Month.Whole(month), missing), .. DataGap.WarningsFor(Month.Whole(month), gaps)])
            {
                CarriesEarlierGaps = gaps.Any(gap => gap.CouldBeBefore(month)) || missing.Any(transactions => transactions.Month < month),
            });
            opening = months[^1].Closing;
        }
        return months;
    }

    public static DateOnly? LastDay(IReadOnlyList<Booking> bookings, IReadOnlyList<DataGap> gaps) =>
        bookings.Select(booking => (DateOnly?)booking.BookedOn).Concat(gaps.Select(gap => gap.To)).Max();

    static decimal Net(IReadOnlyList<KnownBooking> rows) => KnownBooking.Total(rows, MoneyKind.Income) + KnownBooking.Total(rows, MoneyKind.Spending);
}
