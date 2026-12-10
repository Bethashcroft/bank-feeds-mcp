using BankFeeds.Core.Definitions;
using BankFeeds.Core.Signals;
using static BankFeeds.Core.Tests.Signals.SignalLedger;

namespace BankFeeds.Core.Tests.Signals;

public class NewLargeSupplierTests
{
    static readonly Booking[] ThreeMonths =
    [
        Paid("2026-01-10", -900m, "RENT"),
        Paid("2026-02-10", -1_000m, "RENT"),
        Paid("2026-03-10", -1_100m, "RENT"),
    ];

    [Fact]
    public void Spots_a_first_payment_worth_a_tenth_of_normal_spending()
    {
        var signal = Assert.Single(New("2026-04", [.. ThreeMonths, Paid("2026-04-02", -60m, "GREYSTONE OVENS LTD"), Paid("2026-04-20", -40m, "CARD PAYMENT TO GREYSTONE OVENS LTD")]));

        Assert.Equal(new Signal(SignalKind.NewLargeSupplier, "GREYSTONE OVENS LTD was paid £100.00 in April 2026. No earlier payment to it is loaded, going back to 10 Jan 2026. Spending in the 3 months before averaged £1,000.00 a month.", 100m, "GREYSTONE OVENS LTD"), signal);
    }

    [Fact]
    public void Ignores_a_small_one()
    {
        Assert.Empty(New("2026-04", [.. ThreeMonths, Paid("2026-04-02", -99.99m, "BRIGHTHANDS STAFFING")]));
    }

    [Fact]
    public void Ignores_a_supplier_paid_before_under_another_payment_type()
    {
        Assert.Empty(New("2026-04", [.. ThreeMonths, Paid("2026-01-02", -1m, "CARD PAYMENT TO GREYSTONE OVENS LTD"), Paid("2026-04-02", -500m, "BACS GREYSTONE OVENS LTD, REF 12")]));
    }

    [Theory]
    [InlineData("2026-01-02")]
    [InlineData("2026-04-01")]
    public void Ignores_a_refund_to_a_customer(string firstPaidUsOn)
    {
        Assert.Empty(New("2026-04", [.. ThreeMonths, Paid(firstPaidUsOn, 800m, "OAKFIELD CAFES, INV 1"), Paid("2026-04-02", -500m, "FASTER PAYMENT TO OAKFIELD CAFES")]));
    }

    [Fact]
    public void Needs_three_months_of_history()
    {
        Assert.Empty(New("2026-03", [.. ThreeMonths[..2], Paid("2026-03-02", -500m, "GREYSTONE OVENS LTD")]));
    }

    [Fact]
    public void Does_not_call_every_supplier_new_when_an_accounts_earlier_statements_are_missing()
    {
        Assert.Empty(SignalsIn("2026-04",
            [.. ThreeMonths, Paid("2026-04-02", -500m, "GREYSTONE OVENS LTD", "suppliers")],
            Account("current", 100_000m), Account("suppliers")));
    }

    [Fact]
    public void Ignores_money_moved_between_own_accounts()
    {
        Assert.Empty(New("2026-04", [.. ThreeMonths, Paid("2026-04-02", -500m, "TRANSFER TO SAVINGS")]));
    }

    static IReadOnlyList<Signal> New(string month, IEnumerable<Booking> bookings) => SignalsIn(month, bookings, Account("current", 100_000m));
}
