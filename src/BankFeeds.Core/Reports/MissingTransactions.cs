using System.Globalization;
using BankFeeds.Core.Accounts;
using BankFeeds.Core.Definitions;

namespace BankFeeds.Core.Reports;

public sealed record MissingTransactions(string AccountId, DateOnly? Month)
{
    public string Warning => Month is { } month
        ? string.Create(CultureInfo.InvariantCulture, $"No transactions are loaded for {AccountId} in {month:MMMM yyyy}.")
        : $"No transactions are loaded for {AccountId}, so only its opening balance is counted.";

    public static IEnumerable<string> WarningsFor(Period period, IReadOnlyList<MissingTransactions> missing) =>
        missing.Where(transactions => transactions.Month is not { } month || period.Includes(month)).Select(transactions => transactions.Warning);

    public static IReadOnlyList<MissingTransactions> Each(IReadOnlyList<Account> accounts, IReadOnlyList<Booking> bookings, DateOnly? lastDay) =>
        [.. accounts.SelectMany(account => For(account, [.. bookings.Where(booking => booking.AccountId == account.Id)], lastDay))];

    static IEnumerable<MissingTransactions> For(Account account, IReadOnlyList<Booking> bookings, DateOnly? lastDay)
    {
        if (bookings.Count == 0)
            return [new(account.Id, null)];
        var months = bookings.Select(booking => Definitions.Month.Of(booking.BookedOn)).ToHashSet();
        return FullMonths(account.OpeningDate, lastDay).Where(month => !months.Contains(month)).Select(month => new MissingTransactions(account.Id, month));
    }

    static IEnumerable<DateOnly> FullMonths(DateOnly openingDate, DateOnly? lastDay)
    {
        for (var month = Definitions.Month.FirstFullFrom(openingDate); month <= lastDay; month = month.AddMonths(1))
            yield return month;
    }
}
