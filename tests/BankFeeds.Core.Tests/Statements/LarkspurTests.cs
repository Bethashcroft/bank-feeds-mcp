using System.Globalization;
using BankFeeds.Core.Statements;

namespace BankFeeds.Core.Tests.Statements;

public class LarkspurTests
{
    const string Statement = """
        Date,Description,Amount,Balance
        03/04/2026,CARD PAYMENT TO BEAN THERE COFFEE,-4.20,1995.80
        05/04/2026,"FASTER PAYMENT FROM OAKFIELD CAFES, INV 1042",3800.00,5795.80
        """;

    [Fact]
    public void Reads_each_row_as_a_transaction_with_the_day_first()
    {
        var rows = Larkspur.Read(Statement);

        Assert.Equal(
            [
                new BankTransaction(2, new DateOnly(2026, 4, 3), -4.20m, "GBP", "CARD PAYMENT TO BEAN THERE COFFEE"),
                new BankTransaction(3, new DateOnly(2026, 4, 5), 3800.00m, "GBP", "FASTER PAYMENT FROM OAKFIELD CAFES, INV 1042"),
            ],
            rows);
    }

    [Fact]
    public void Refuses_an_amount_with_a_fraction_of_a_penny()
    {
        const string statement = """
            Date,Description,Amount,Balance
            03/04/2026,CARD PAYMENT TO BEAN THERE COFFEE,-4.205,1995.80
            """;

        var error = Assert.Throws<FormatException>(() => Larkspur.Read(statement));

        Assert.Contains("fraction of a penny", error.Message);
    }

    [Fact]
    public void Reads_amounts_the_same_whatever_the_machine_culture()
    {
        var original = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("de-DE");
        try
        {
            var amounts = Larkspur.Read(Statement).Select(row => row.Amount);

            Assert.Equal([-4.20m, 3800.00m], amounts);
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }
}
