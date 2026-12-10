using System.Globalization;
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
        var first = FirstFullMonth(accounts);
        var opening = accounts.Sum(account => account.OpeningBalance) + Net([.. known.Where(row => row.Booking.BookedOn < first)]);
        var unseen = accounts.Where(account => bookings.All(booking => booking.AccountId != account.Id)).Select(NothingLoaded).ToList();
        var months = new List<CashFlowMonth>();
        for (var month = first; month <= lastDay; month = month.AddMonths(1))
        {
            List<KnownBooking> rows = [.. known.Where(row => Month.Of(row.Booking.BookedOn) == month)];
            months.Add(new CashFlowMonth(month, opening, Total(rows, MoneyKind.Income), -Total(rows, MoneyKind.Spending),
                [.. rows.Where(row => row.IsOneSidedTransfer).Select(OneSided), .. unseen, .. DataGap.WarningsFor(month, gaps)])
            {
                CarriesEarlierGaps = gaps.Any(gap => gap.CouldBeBefore(month)),
            });
            opening = months[^1].Closing;
        }
        return months;
    }

    static DateOnly? LastDay(IReadOnlyList<Booking> bookings, IReadOnlyList<DataGap> gaps) =>
        bookings.Select(booking => (DateOnly?)booking.BookedOn).Concat(gaps.Select(gap => gap.To)).Max();

    static DateOnly FirstFullMonth(IReadOnlyList<Account> accounts)
    {
        var allOpen = accounts.Max(account => account.OpeningDate);
        return allOpen == Month.Of(allOpen) ? allOpen : Month.Of(allOpen).AddMonths(1);
    }

    static decimal Net(IReadOnlyList<KnownBooking> rows) => Total(rows, MoneyKind.Income) + Total(rows, MoneyKind.Spending);

    static decimal Total(IReadOnlyList<KnownBooking> rows, MoneyKind kind) =>
        rows.Where(row => row.Kind == kind).Sum(row => row.Booking.AmountGbp);

    static string NothingLoaded(Account account) => $"No transactions are loaded for {account.Id}, so only its opening balance is counted.";

    static string OneSided(KnownBooking row) => string.Create(CultureInfo.InvariantCulture,
        $"\"{row.Booking.Description}\" on {row.Booking.BookedOn:yyyy-MM-dd} looks like a transfer, but its other side was not found, so it counts as {(row.Kind == MoneyKind.Income ? "income" : "spending")}.");
}
