using BankFeeds.Core.Accounts;
using BankFeeds.Core.Definitions;
using BankFeeds.Core.Reports;
using BankFeeds.Mcp.Answers;
using ModelContextProtocol;

namespace BankFeeds.Mcp.Tests;

public class AnswerTests
{
    static readonly Account Current = new("current", "Larkspur Bank", 1000m, new DateOnly(2026, 3, 1));
    static readonly Ledger NothingLoaded = new([Current], [], []);

    [Fact]
    public void Lists_accounts_before_anything_is_loaded()
    {
        var answer = AccountsAnswer.For(NothingLoaded);

        Assert.Equal(1000m, answer.TotalBalance);
        Assert.Equal(["No transactions are loaded for current, so only its opening balance is counted."], answer.Warnings);
        Assert.Equal((null, null, null), (answer.From, answer.To, answer.Dates));
    }

    [Fact]
    public void Warns_wherever_it_matters_that_one_accounts_statements_stop_early()
    {
        var ledger = new Ledger([Current, Current with { Id = "suppliers" }], [Booked("2026-03-31"), Booked("2026-04-30"), Booked("2026-03-31") with { AccountId = "suppliers" }], []);
        const string warning = "No transactions are loaded for suppliers in April 2026.";

        Assert.Equal([warning], AccountsAnswer.For(ledger).Warnings);
        Assert.Equal([warning], DataQualityAnswer.For(ledger, new DataQuality(2, 3, 3, 0, 0, [], [])).Warnings);
        Assert.Equal([$"30 Apr 2026: {warning}"], CashFlowAnswer.For(ledger, MonthRange.Parse(null, null)).Warnings);
    }

    [Fact]
    public void Says_why_there_is_no_cash_flow_before_anything_is_loaded()
    {
        var problem = Assert.Throws<McpException>(() => CashFlowAnswer.For(NothingLoaded, MonthRange.Parse(null, null)));

        Assert.Equal(CashFlowTable.NothingToShow, problem.Message);
    }

    [Fact]
    public void Warns_that_the_latest_month_may_not_be_finished()
    {
        var ledger = NothingLoaded with { Bookings = [Booked("2026-03-31"), Booked("2026-04-15")] };

        Assert.Equal(["The latest transaction loaded is dated 15 Apr 2026, so April 2026 may not be complete."], CashFlowAnswer.For(ledger, MonthRange.Parse(null, null)).Warnings);
        Assert.Empty(CashFlowAnswer.For(ledger, MonthRange.Parse("2026-03", "2026-03")).Warnings);
    }

    [Fact]
    public void Says_when_the_months_asked_for_start_too_early()
    {
        var ledger = NothingLoaded with { Bookings = [Booked("2026-03-31")] };

        var answer = CashFlowAnswer.For(ledger, MonthRange.Parse("2026-01", null));

        Assert.Equal(["There are no figures before March 2026."], answer.Warnings);
        Assert.Equal(new DateOnly(2026, 3, 1), answer.From);
    }

    [Theory]
    [InlineData(100, 100, 0)]
    [InlineData(101, 100, 1)]
    public void Lists_no_more_than_a_hundred_held_back_rows_and_says_so(int rows, int listed, int warnings)
    {
        var heldBack = Enumerable.Range(1, rows).Select(line => new HeldBackRow("current/2026-03.csv", line, null, "reason", "raw")).ToList();

        var answer = DataQualityAnswer.For(NothingLoaded with { Bookings = [Booked("2026-03-31")] }, new DataQuality(1, rows, 0, 0, rows, [], heldBack));

        Assert.Equal(listed, answer.Statements.HeldBackRows.Count);
        Assert.Equal(rows, answer.Statements.RowsHeldBack);
        Assert.Equal(warnings, answer.Warnings.Count);
    }

    static Booking Booked(string day) => new("current", DateOnly.Parse(day), 10m, "GBP", 10m, "OAKFIELD CAFES");
}
