using BankFeeds.Core.Accounts;
using BankFeeds.Core.Definitions;
using BankFeeds.Core.Reports;

namespace BankFeeds.Core.Tests.Reports;

public class AccountSummaryTests
{
    static readonly DateOnly Opened = new(2026, 3, 1);

    [Fact]
    public void Gives_each_accounts_balance_in_pounds_and_the_dates_it_covers()
    {
        var summaries = AccountSummary.Each(
            [new Account("takings", "Harbourline Bank", 100m, Opened), new Account("savings", "Larkspur Bank", 50m, Opened)],
            [
                new Booking("takings", new DateOnly(2026, 4, 9), -30m, "GBP", -30m, "TRANSFER TO LARKSPUR"),
                new Booking("takings", new DateOnly(2026, 3, 10), 100m, "EUR", 85m, "EURO CARD SALES"),
            ]);

        Assert.Equal(
            [
                new AccountSummary("takings", "Harbourline Bank", Opened, 100m, 2, new DateOnly(2026, 3, 10), new DateOnly(2026, 4, 9), 155m),
                new AccountSummary("savings", "Larkspur Bank", Opened, 50m, 0, null, null, 50m),
            ],
            summaries);
    }

    [Fact]
    public void Adds_up_to_the_closing_cash_when_euros_move_between_accounts_over_a_month_end()
    {
        Account[] accounts = [new("takings", "Harbourline Bank", 1000m, Opened), new("euros", "Harbourline Bank", 0m, Opened)];
        Booking[] bookings =
        [
            new("takings", new DateOnly(2026, 3, 31), -1000m, "EUR", -850m, "TRANSFER TO EUROS"),
            new("euros", new DateOnly(2026, 4, 1), 1000m, "EUR", 860m, "TRANSFER FROM TAKINGS"),
        ];

        var balances = AccountSummary.Each(accounts, bookings).Select(account => account.Balance).ToList();

        Assert.Equal([150m, 850m], balances);
        Assert.Equal(CashFlow.ByMonth(accounts, bookings, [])[^1].Closing, balances.Sum());
    }
}
