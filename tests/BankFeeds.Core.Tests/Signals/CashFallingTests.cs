using BankFeeds.Core.Signals;
using static BankFeeds.Core.Tests.Signals.SignalLedger;

namespace BankFeeds.Core.Tests.Signals;

public class CashFallingTests
{
    [Fact]
    public void Adds_up_every_month_in_a_row_that_cash_fell()
    {
        var signal = Assert.Single(SignalsIn("2026-04",
        [
            Paid("2026-01-10", 2_000m, "CARD SALES"),
            Paid("2026-02-10", -600m, "RENT"),
            Paid("2026-03-10", -600m, "RENT"),
            Paid("2026-04-10", -1_200m, "RENT"),
        ]));

        Assert.Equal(new Signal(SignalKind.CashFalling, "Cash has fallen 3 months in a row, from £12,000.00 to £9,600.00 on 30 Apr 2026, a drop of 20%.", 2_400m), signal);
    }

    [Fact]
    public void Says_so_when_it_fell_in_one_month()
    {
        Assert.Equal("Cash fell in January 2026, from £10,000.00 to £8,500.00 on 31 Jan 2026, a drop of 15%.", Assert.Single(SignalsIn("2026-01", [Paid("2026-01-10", -1_500m, "RENT")])).Summary);
    }

    [Fact]
    public void Ignores_a_small_fall()
    {
        Assert.Empty(SignalsIn("2026-01", [Paid("2026-01-10", -1_499.99m, "RENT")]));
    }

    [Fact]
    public void Ignores_an_earlier_fall_that_has_ended()
    {
        Assert.Empty(SignalsIn("2026-02", [Paid("2026-01-10", -5_000m, "RENT"), Paid("2026-02-10", 1m, "CARD SALES")]));
    }

    [Fact]
    public void Always_mentions_a_fall_that_starts_from_no_cash()
    {
        var signal = Assert.Single(SignalsIn("2026-01", [Paid("2026-01-10", -10m, "RENT")], Account("current", 0m)));

        Assert.Equal("Cash fell in January 2026, from £0.00 to -£10.00 on 31 Jan 2026.", signal.Summary);
    }
}
