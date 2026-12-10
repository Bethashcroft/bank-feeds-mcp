using System.Globalization;
using BankFeeds.Core.Reports;

namespace BankFeeds.Core.Tests.Reports;

public class CashFlowTableTests
{
    [Fact]
    public void Lines_up_each_month_and_lists_the_warnings_underneath()
    {
        Assert.Equal(
            [
                "Month to           Opening        Income      Spending       Closing",
                "28 Feb 2026      22,278.16     21,154.97     18,216.22     25,216.91",
                "31 Mar 2026      25,216.91          0.00     30,000.00     -4,783.09",
                "30 Apr 2026      -4,783.09 12,345,678.90          0.00 12,340,895.81",
                "",
                "Figures that may be incomplete:",
                "28 Feb 2026: 1 row was held back from larkspur-current/2026-02.csv.",
                "From March 2026, cash also carries over anything missing from earlier months.",
            ],
            CashFlowTable.Lines(
            [
                new CashFlowMonth(new DateOnly(2026, 2, 1), 22278.16m, 21154.97m, 18216.22m, ["1 row was held back from larkspur-current/2026-02.csv."]),
                new CashFlowMonth(new DateOnly(2026, 3, 1), 25216.91m, 0m, 30000m, []) { CarriesEarlierGaps = true },
                new CashFlowMonth(new DateOnly(2026, 4, 1), -4783.09m, 12345678.90m, 0m, []) { CarriesEarlierGaps = true },
            ]));
    }

    [Fact]
    public void Leaves_out_the_warnings_heading_when_there_are_none()
    {
        Assert.Equal(2, CashFlowTable.Lines([new CashFlowMonth(new DateOnly(2026, 2, 1), 0m, 0m, 0m, [])]).Count());
    }

    [Fact]
    public void Says_so_when_there_is_nothing_to_show()
    {
        Assert.Equal(["No cash flow to show: nothing is loaded for a full month in which every account was open."], CashFlowTable.Lines([]));
    }

    [Fact]
    public void Reads_the_same_on_a_computer_set_to_german()
    {
        var usual = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
        try
        {
            Assert.Equal("31 Dec 2025       1,000.50          0.00          0.00      1,000.50", CashFlowTable.Lines([new CashFlowMonth(new DateOnly(2025, 12, 1), 1000.50m, 0m, 0m, [])]).Last());
        }
        finally
        {
            CultureInfo.CurrentCulture = usual;
        }
    }
}
