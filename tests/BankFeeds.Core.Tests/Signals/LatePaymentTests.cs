using BankFeeds.Core.Definitions;
using BankFeeds.Core.Reports;
using BankFeeds.Core.Signals;
using static BankFeeds.Core.Tests.Signals.SignalLedger;

namespace BankFeeds.Core.Tests.Signals;

public class LatePaymentTests
{
    static readonly Booking[] FourPayments =
    [
        Paid("2026-01-05", 100m, "FASTER PAYMENT FROM OAKFIELD CAFES, INV 1"),
        Paid("2026-02-05", 110m, "FASTER PAYMENT FROM OAKFIELD CAFES, INV 2"),
        Paid("2026-03-05", 120m, "FASTER PAYMENT FROM OAKFIELD CAFES, INV 3"),
        Paid("2026-04-05", 130m, "FASTER PAYMENT FROM OAKFIELD CAFES, INV 4"),
    ];

    const string CouldBeMissing = "It could be in a statement or row that is not loaded. get_data_quality lists those.";

    static readonly Booking StillTrading = Paid("2026-05-31", 5m, "CARD SALES");

    [Fact]
    public void Says_when_a_regular_customer_has_not_paid()
    {
        var signal = Assert.Single(SignalsIn("2026-05", [.. FourPayments, StillTrading]));

        Assert.Equal(new Signal(SignalKind.LatePayment, "OAKFIELD CAFES usually pays about £115.00 once a month. The payment due around 05 May 2026 had not arrived by 31 May 2026, the latest date loaded for that account.", 115m, "OAKFIELD CAFES"), signal);
    }

    [Theory]
    [InlineData("2026-05-10", 0)]
    [InlineData("2026-05-11", 1)]
    public void Allows_five_days(string paidOn, int signals)
    {
        Assert.Equal(signals, SignalsIn("2026-05", [.. FourPayments, Paid(paidOn, 115m, "FASTER PAYMENT FROM OAKFIELD CAFES, INV 5"), StillTrading]).Count);
    }

    [Fact]
    public void Says_how_late_a_payment_was_once_it_arrives()
    {
        var signal = Assert.Single(SignalsIn("2026-05", [.. FourPayments, StillTrading, Paid("2026-06-02", 115m, "FASTER PAYMENT FROM OAKFIELD CAFES, INV 5")]));

        Assert.EndsWith("The payment due around 05 May 2026 arrived on 02 Jun 2026, 28 days late.", signal.Summary);
    }

    [Fact]
    public void Says_so_only_in_the_month_it_became_late()
    {
        Assert.Empty(SignalsIn("2026-04", [.. FourPayments, StillTrading]));
        Assert.Empty(SignalsIn("2026-06", [.. FourPayments, StillTrading, Paid("2026-06-30", 5m, "CARD SALES")]));
    }

    [Fact]
    public void Does_not_blame_the_customer_when_the_accounts_statements_stop_early()
    {
        Assert.Empty(SignalsIn("2026-05",
            [.. FourPayments, Paid("2026-05-10", 5m, "CARD SALES"), Paid("2026-05-31", 5m, "CARD SALES", "takings")],
            Account("current"), Account("takings")));
    }

    [Theory]
    [InlineData("05", "2026-05")]
    [InlineData("27", "2026-06")]
    public void Does_not_blame_the_customer_when_a_statement_in_the_middle_is_missing(string day, string month)
    {
        Booking[] payments = [.. new[] { "01", "02", "03", "04", "06", "07" }.Select(paid => Paid($"2026-{paid}-{day}", 100m, "OAKFIELD CAFES"))];

        Assert.Empty(SignalsIn(month, payments));
    }

    [Fact]
    public void Still_speaks_up_when_the_missing_statement_is_from_another_account()
    {
        Assert.Single(SignalsIn("2026-05",
            [.. FourPayments, StillTrading, Paid("2026-04-30", 5m, "CARD SALES", "takings"), Paid("2026-06-30", 5m, "CARD SALES", "takings")],
            Account("current"), Account("takings")));
    }

    [Theory]
    [InlineData("current/2026-05.csv", "2026-05-06", true)]
    [InlineData("current/2026-04.csv", "2026-04-04", false)]
    [InlineData("takings/2026-05.csv", "2026-05-06", false)]
    public void Says_when_the_payment_could_be_in_a_row_that_was_held_back(string file, string day, bool couldBe)
    {
        DataGap gap = new(file, false, DateOnly.Parse(day), DateOnly.Parse(day));

        var summary = Assert.Single(SignalsIn("2026-05", [.. FourPayments, StillTrading], [gap])).Summary;

        Assert.Equal(couldBe, summary.EndsWith(CouldBeMissing));
    }

    [Fact]
    public void Says_only_how_far_the_customers_own_account_goes()
    {
        var summary = Assert.Single(SignalsIn("2026-05",
            [.. FourPayments, Paid("2026-05-12", 5m, "CARD SALES"), Paid("2026-05-31", 5m, "CARD SALES", "takings")],
            Account("current"), Account("takings"))).Summary;

        Assert.EndsWith("had not arrived by 12 May 2026, the latest date loaded for that account.", summary);
    }

    [Fact]
    public void Says_when_a_late_payment_could_have_come_in_a_month_that_is_missing()
    {
        var summary = Assert.Single(SignalsIn("2026-05", [.. FourPayments, StillTrading, Paid("2026-07-05", 115m, "FASTER PAYMENT FROM OAKFIELD CAFES, INV 6")])).Summary;

        Assert.EndsWith($"arrived on 05 Jul 2026, 61 days late. {CouldBeMissing}", summary);
    }

    [Fact]
    public void Allows_for_a_customer_who_pays_every_five_weeks()
    {
        Booking[] payments = [.. new[] { "2026-01-01", "2026-02-05", "2026-03-12", "2026-04-16", "2026-05-21", "2026-06-25" }.Select(day => Paid(day, 100m, "RIVERSIDE DELI"))];

        Assert.Empty(SignalsIn("2026-05", payments));
        Assert.Empty(SignalsIn("2026-06", payments));
    }

    [Fact]
    public void Goes_by_the_usual_day_when_the_last_payment_was_early()
    {
        Booking[] payments = [.. new[] { "2026-01-30", "2026-02-28", "2026-03-30", "2026-04-24", "2026-05-30" }.Select(day => Paid(day, 100m, "RIVERSIDE DELI"))];

        Assert.Empty(SignalsIn("2026-05", payments));
    }

    [Fact]
    public void Needs_four_payments_about_a_month_apart()
    {
        Assert.Empty(SignalsIn("2026-05", [.. FourPayments[1..], StillTrading]));
        Assert.Empty(SignalsIn("2026-05", [.. FourPayments, Paid("2026-03-20", 90m, "OAKFIELD CAFES"), StillTrading]));
    }

    [Fact]
    public void Ignores_money_moved_between_own_accounts()
    {
        Booking[] transfers = [.. new[] { "2026-01-05", "2026-02-05", "2026-03-05", "2026-04-05" }.Select(day => Paid(day, 100m, "TRANSFER FROM SAVINGS"))];

        Assert.Empty(SignalsIn("2026-05", [.. transfers, StillTrading]));
    }

    [Fact]
    public void Copes_with_a_customer_who_pays_at_the_end_of_the_month()
    {
        Booking[] payments = [.. new[] { "2026-01-30", "2026-02-27", "2026-03-31", "2026-04-30", "2026-06-01", "2026-06-30" }.Select(day => Paid(day, 100m, "RIVERSIDE DELI"))];

        Assert.Empty(SignalsIn("2026-05", payments));
        Assert.Empty(SignalsIn("2026-06", payments));
    }
}
