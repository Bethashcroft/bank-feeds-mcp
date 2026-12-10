using BankFeeds.Core.Accounts;
using BankFeeds.Core.Definitions;

namespace BankFeeds.Core.Reports;

public sealed record AccountSummary(
    string Id,
    string Bank,
    DateOnly OpeningDate,
    decimal OpeningBalance,
    int Transactions,
    DateOnly? FirstTransaction,
    DateOnly? LastTransaction,
    decimal Balance)
{
    public static IReadOnlyList<AccountSummary> Each(IReadOnlyList<Account> accounts, IReadOnlyList<Booking> bookings)
    {
        var known = KnownBooking.Each(bookings).Select(row => row.Booking).ToList();
        return [.. accounts.Select(account => Of(account, [.. known.Where(booking => booking.AccountId == account.Id)]))];
    }

    static AccountSummary Of(Account account, IReadOnlyList<Booking> bookings) => new(
        account.Id,
        account.Bank,
        account.OpeningDate,
        account.OpeningBalance,
        bookings.Count,
        bookings.Min(booking => (DateOnly?)booking.BookedOn),
        bookings.Max(booking => (DateOnly?)booking.BookedOn),
        account.OpeningBalance + bookings.Sum(booking => booking.AmountGbp));
}
