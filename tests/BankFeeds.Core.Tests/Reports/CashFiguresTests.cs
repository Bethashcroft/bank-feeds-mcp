using BankFeeds.Core.Reports;

namespace BankFeeds.Core.Tests.Reports;

public class CashFiguresTests
{
    [Fact]
    public void Adds_up_several_months_from_the_first_opening_to_the_last_closing()
    {
        var figures = CashFigures.Over(
        [
            new CashFlowMonth(new DateOnly(2026, 7, 1), 1000m, 300m, 120.50m, []),
            new CashFlowMonth(new DateOnly(2026, 8, 1), 1179.50m, 80m, 400m, []),
        ]);

        Assert.Equal(new CashFigures(1000m, 380m, 520.50m), figures);
        Assert.Equal((-140.50m, 859.50m), (figures.Net, figures.Closing));
    }
}
