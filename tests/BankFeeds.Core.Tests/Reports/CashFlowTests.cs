using BankFeeds.Core.Accounts;
using BankFeeds.Core.Definitions;
using BankFeeds.Core.Reports;

namespace BankFeeds.Core.Tests.Reports;

public class CashFlowTests
{
    static readonly DateOnly March = new(2026, 3, 1);
    static readonly DateOnly April = new(2026, 4, 1);
    static readonly DateOnly May = new(2026, 5, 1);

    static readonly Account Current = new("current", "Larkspur Bank", 1000m, March);
    static readonly Account Suppliers = new("suppliers", "Copperbeech Bank", 200m, March);

    [Fact]
    public void Adds_up_each_month_without_transfers_between_own_accounts()
    {
        var months = CashFlow.ByMonth([Current, Suppliers],
        [
            Booked("current", "2026-03-05", 300m, "OAKFIELD CAFES"),
            Booked("current", "2026-03-06", -500m, "TRANSFER TO COPPERBEECH"),
            Booked("suppliers", "2026-03-06", 500m, "TRANSFER FROM LARKSPUR"),
            Booked("suppliers", "2026-03-31", -120.50m, "MILLSTONE FLOUR LTD"),
            Booked("current", "2026-04-01", 80m, "RIVERSIDE DELI"),
            Booked("current", "2026-04-30", -30m, "BRIGHTWATT ENERGY"),
        ], []);

        Assert.Equal([(March, 1200m, 300m, 120.50m, 1379.50m), (April, 1379.50m, 80m, 30m, 1429.50m)], Figures(months));
        Assert.Equal([179.50m, 50m], months.Select(month => month.Net));
        Assert.Equal([[], ["No transactions are loaded for suppliers in April 2026."]], months.Select(month => month.Warnings));
    }

    [Fact]
    public void Money_moving_between_own_accounts_over_a_month_end_is_still_cash()
    {
        var months = CashFlow.ByMonth([Current, Suppliers],
        [
            Booked("current", "2026-03-31", -500m, "TRANSFER TO COPPERBEECH"),
            Booked("suppliers", "2026-04-01", 500m, "TRANSFER FROM LARKSPUR"),
        ], []);

        Assert.Equal([(March, 1200m, 0m, 0m, 1200m), (April, 1200m, 0m, 0m, 1200m)], Figures(months));
    }

    [Fact]
    public void Counts_foreign_money_in_pounds()
    {
        var months = CashFlow.ByMonth([Current], [new Booking("current", new DateOnly(2026, 3, 10), 100m, "EUR", 85m, "EURO CARD SALES")], []);

        Assert.Equal([(March, 1000m, 85m, 0m, 1085m)], Figures(months));
    }

    [Fact]
    public void Shows_a_month_in_which_nothing_happened()
    {
        var months = CashFlow.ByMonth([Current],
        [
            Booked("current", "2026-03-05", 10m, "OAKFIELD CAFES"),
            Booked("current", "2026-05-05", 20m, "OAKFIELD CAFES"),
        ], []);

        Assert.Equal([(March, 1000m, 10m, 0m, 1010m), (April, 1010m, 0m, 0m, 1010m), (May, 1010m, 20m, 0m, 1030m)], Figures(months));
    }

    [Theory]
    [InlineData("2026-04-01")]
    [InlineData("2026-03-15")]
    public void Starts_at_the_first_full_month_every_account_has_an_opening_balance_for(string secondAccountOpens)
    {
        var months = CashFlow.ByMonth([Current, Suppliers with { OpeningDate = DateOnly.Parse(secondAccountOpens) }],
        [
            Booked("current", "2026-03-05", 300m, "OAKFIELD CAFES"),
            Booked("current", "2026-04-05", -100m, "BRIGHTWATT ENERGY"),
        ], []);

        Assert.Equal([(April, 1500m, 0m, 100m, 1400m)], Figures(months));
    }

    [Fact]
    public void Has_nothing_to_say_before_anything_is_booked()
    {
        Assert.Empty(CashFlow.ByMonth([Current], [], []));
    }

    [Fact]
    public void Counts_a_transfer_with_only_one_side_and_warns_that_month()
    {
        var months = CashFlow.ByMonth([Current],
        [
            Booked("current", "2026-03-06", -500m, "TRANSFER TO COPPERBEECH"),
            Booked("current", "2026-04-07", 40m, "TRANSFER FROM SAVINGS"),
        ], []);

        Assert.Equal([(March, 1000m, 0m, 500m, 500m), (April, 500m, 40m, 0m, 540m)], Figures(months));
        Assert.Equal(["\"TRANSFER TO COPPERBEECH\" on 2026-03-06 looks like a transfer, but its other side was not found, so it counts as spending."], months[0].Warnings);
        Assert.Equal(["\"TRANSFER FROM SAVINGS\" on 2026-04-07 looks like a transfer, but its other side was not found, so it counts as income."], months[1].Warnings);
    }

    [Fact]
    public void Warns_only_in_the_months_a_held_back_row_could_belong_to()
    {
        var months = CashFlow.ByMonth([Current], OneBookingEachMonth(),
        [
            HeldBack("current/2026-03.csv", "2026-03-02", "2026-03-02"),
            HeldBack("current/spring.csv", "2026-04-03", "2026-04-03"),
            HeldBack("current/spring.csv", "2026-03-31", "2026-04-30"),
        ]);

        Assert.Equal(["1 row was held back from current/2026-03.csv.", "1 row was held back from current/spring.csv."], months[0].Warnings);
        Assert.Equal(["2 rows were held back from current/spring.csv."], months[1].Warnings);
        Assert.Empty(months[2].Warnings);
    }

    [Fact]
    public void Warns_in_every_month_when_a_gap_could_be_in_any_of_them()
    {
        var months = CashFlow.ByMonth([Current], OneBookingEachMonth(),
            [new DataGap("current/2026-04.csv", true, March, null), new DataGap("current/odd.csv", false, March, null)]);

        Assert.All(months, month => Assert.Equal(["current/2026-04.csv could not be read.", "1 row was held back from current/odd.csv."], month.Warnings));
        Assert.Equal([false, true, true], months.Select(month => month.CarriesEarlierGaps));
    }

    [Fact]
    public void Says_when_cash_carries_over_what_an_earlier_month_is_missing()
    {
        var months = CashFlow.ByMonth([Current], OneBookingEachMonth(), [HeldBack("current/2026-03.csv", "2026-03-31", "2026-03-31")]);

        Assert.Equal([false, true, true], months.Select(month => month.CarriesEarlierGaps));
    }

    [Fact]
    public void Says_so_even_when_the_gap_is_before_the_first_month_shown()
    {
        var months = CashFlow.ByMonth([Current with { OpeningDate = new DateOnly(2026, 1, 1) }, Suppliers], OneBookingEachMonth(), [HeldBack("current/2026-01.csv", "2026-01-09", "2026-01-09")]);

        Assert.All(months, month => Assert.True(month.CarriesEarlierGaps));
    }

    [Fact]
    public void Runs_on_to_a_month_whose_only_row_was_held_back()
    {
        var months = CashFlow.ByMonth([Current], [Booked("current", "2026-03-05", 1m, "OAKFIELD CAFES")], [HeldBack("current/2026-04.csv", "2026-04-02", "2026-04-02")]);

        Assert.Equal([March, April], months.Select(month => month.Month));
        Assert.Equal(["No transactions are loaded for current in April 2026.", "1 row was held back from current/2026-04.csv."], months[1].Warnings);
    }

    [Fact]
    public void Counts_the_opening_balance_of_an_account_with_no_transactions_and_warns()
    {
        var months = CashFlow.ByMonth([Current, Suppliers], OneBookingEachMonth(), []);

        Assert.Equal(1200m, months[0].Opening);
        Assert.All(months, month => Assert.Equal(["No transactions are loaded for suppliers, so only its opening balance is counted."], month.Warnings));
    }

    [Fact]
    public void Warns_in_a_month_when_one_account_has_no_transactions()
    {
        var months = CashFlow.ByMonth([Current, Suppliers],
            [.. OneBookingEachMonth(), Booked("suppliers", "2026-03-09", -5m, "PACKRIGHT PACKAGING"), Booked("suppliers", "2026-05-09", -5m, "PACKRIGHT PACKAGING")], []);

        Assert.Equal([[], ["No transactions are loaded for suppliers in April 2026."], []], months.Select(month => month.Warnings));
        Assert.Equal([false, false, true], months.Select(month => month.CarriesEarlierGaps));
    }

    [Fact]
    public void Warns_in_every_month_after_one_accounts_statements_stop()
    {
        var months = CashFlow.ByMonth([Current, Suppliers], [.. OneBookingEachMonth(), Booked("suppliers", "2026-03-09", -5m, "PACKRIGHT PACKAGING")], []);

        Assert.Equal([0, 1, 1], months.Select(month => month.Warnings.Count));
    }

    [Fact]
    public void Says_cash_carries_over_a_month_with_no_transactions_from_before_the_first_month_shown()
    {
        var months = CashFlow.ByMonth(
            [Current with { OpeningDate = new DateOnly(2026, 1, 15) }, Suppliers],
            [.. OneBookingEachMonth(), Booked("suppliers", "2026-03-09", -5m, "PACKRIGHT PACKAGING")], []);

        Assert.True(months[0].CarriesEarlierGaps);
        Assert.Empty(months[0].Warnings);
    }

    [Fact]
    public void Does_not_expect_transactions_in_the_part_month_an_account_opens_in()
    {
        var months = CashFlow.ByMonth([Current with { OpeningDate = new DateOnly(2026, 3, 31) }], [Booked("current", "2026-04-05", 1m, "OAKFIELD CAFES")], []);

        Assert.False(Assert.Single(months).CarriesEarlierGaps);
    }

    static DataGap HeldBack(string file, string from, string to) => new(file, false, DateOnly.Parse(from), DateOnly.Parse(to));

    static Booking[] OneBookingEachMonth() =>
    [
        Booked("current", "2026-03-05", 1m, "OAKFIELD CAFES"),
        Booked("current", "2026-04-05", 1m, "OAKFIELD CAFES"),
        Booked("current", "2026-05-05", 1m, "OAKFIELD CAFES"),
    ];

    static IEnumerable<(DateOnly, decimal, decimal, decimal, decimal)> Figures(IReadOnlyList<CashFlowMonth> months) =>
        months.Select(month => (month.Month, month.Opening, month.Income, month.Spending, month.Closing));

    static Booking Booked(string account, string day, decimal amount, string description) =>
        new(account, DateOnly.Parse(day), amount, "GBP", amount, description);
}
