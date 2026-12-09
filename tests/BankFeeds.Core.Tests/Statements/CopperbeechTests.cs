using BankFeeds.Core.Statements;

namespace BankFeeds.Core.Tests.Statements;

public class CopperbeechTests
{
    [Fact]
    public void Reads_money_in_as_positive_and_money_out_as_negative()
    {
        var statement = CsvStatement.Read("""
            Posted,Payee,Money In,Money Out,Balance
            01 Apr 2026,TRANSFER FROM LARKSPUR,"£5,000.00",,"£5,000.00"
            02 Apr 2026,MILLSTONE FLOUR LTD,,"£1,612.40","£3,387.60"
            """);

        Assert.Equal("copperbeech-v1", statement.Format?.Name);
        Assert.Equal(
            [
                new BankTransaction(2, new DateOnly(2026, 4, 1), 5000.00m, "GBP", "TRANSFER FROM LARKSPUR"),
                new BankTransaction(3, new DateOnly(2026, 4, 2), -1612.40m, "GBP", "MILLSTONE FLOUR LTD"),
            ],
            statement.Transactions);
    }

    [Fact]
    public void Quarantines_each_bad_row_with_a_reason()
    {
        var statement = CsvStatement.Read("""
            Posted,Payee,Money In,Money Out,Balance
            03 Apr 2026,MILLSTONE FLOUR LTD,£10.00,£10.00,£3377.60
            03 Apr 2026,MILLSTONE FLOUR LTD,, ,£3377.60
            03 Apr 2026,MILLSTONE FLOUR LTD,,-10.00,£3377.60
            31 Feb 2026,MILLSTONE FLOUR LTD,,£10.00,£3367.60
            04 Apr 2026,MILLSTONE FLOUR LTD,,N/A,£3367.60
            04 Apr 2026,MILLSTONE FLOUR LTD,,£4.205,£3367.60
            04 Apr 2026,MILLSTONE FLOUR LTD,,££4.20,£3367.60
            04 Apr 2026,,,£4.20,£3363.40
            """);

        Assert.Empty(statement.Transactions);
        Assert.Equal(
            [
                "Money In and Money Out are both filled.",
                "Money In and Money Out are both empty.",
                "Money Out \"-10.00\" should not be negative.",
                "Posted \"31 Feb 2026\" is not a real date in the form dd MMM yyyy.",
                "Money Out \"N/A\" is not a number.",
                "Money Out \"£4.205\" has a fraction of a penny.",
                "Money Out \"££4.20\" is not a number.",
                "Payee is empty.",
            ],
            statement.Quarantined.Select(row => row.Reason));
    }
}
