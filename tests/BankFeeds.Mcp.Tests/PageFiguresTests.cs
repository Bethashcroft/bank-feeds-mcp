using BankFeeds.Core.Accounts;
using BankFeeds.Core.Definitions;
using BankFeeds.Core.Reports;
using BankFeeds.Mcp.Page;

namespace BankFeeds.Mcp.Tests;

public class PageFiguresTests
{
    static readonly Account Current = new("current", "Larkspur Bank", 1000m, new DateOnly(2026, 3, 1));
    static readonly DataQuality NothingRead = new(0, 0, 0, 0, 0, [], []);

    [Fact]
    public void Has_no_months_before_anything_is_loaded()
    {
        var figures = PageFigures.For(new Ledger([Current], [], []), NothingRead);

        Assert.Empty(figures.Months);
    }

    [Fact]
    public void Says_everything_the_cash_left_out_next_to_the_months_signals()
    {
        var suppliers = Current with { Id = "suppliers" };
        var heldBack = new DataGap("current/2026-04.csv", false, new DateOnly(2026, 4, 2), new DateOnly(2026, 4, 2));
        var ledger = new Ledger([Current, suppliers], [Paid("2026-03-31"), Paid("2026-04-30"), Paid("2026-06-15"), Paid("2026-03-31") with { AccountId = "suppliers" }], [heldBack]);

        var months = PageFigures.For(ledger, NothingRead).Months;

        Assert.Equal(4, months.Count);
        Assert.All(months, month => Assert.Subset(
            month.Signals.Warnings.Select(WithoutTheMonth).ToHashSet(),
            month.Cash.Warnings.Select(WithoutTheMonth).ToHashSet()));
    }

    [Fact]
    public void Keeps_months_that_have_no_payments_to_list()
    {
        var heldBackLater = new DataGap("current/2026-05.csv", false, new DateOnly(2026, 5, 2), new DateOnly(2026, 5, 2));
        var ledger = new Ledger([Current], [Paid("2026-04-30")], [heldBackLater]);

        var figures = PageFigures.For(ledger, NothingRead);

        Assert.Equal([3, 4, 5], figures.Months.Select(month => month.Month.Month));
        Assert.Equal([null, 1, null], figures.Months.Select(month => month.Transactions?.Found));
        Assert.Equal(990m, figures.Months[^1].Cash.Total.Closing);
    }

    static Booking Paid(string day) => new("current", DateOnly.Parse(day), -10m, "GBP", -10m, "COFFEE");

    static string WithoutTheMonth(string warning) => warning.StartsWith("From ", StringComparison.Ordinal) ? "Carried over" : warning;
}
