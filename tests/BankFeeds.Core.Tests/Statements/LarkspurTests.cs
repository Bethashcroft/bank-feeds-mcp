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
        var statement = Larkspur.Read(Statement);

        Assert.Equal(
            [
                new BankTransaction(2, new DateOnly(2026, 4, 3), -4.20m, "GBP", "CARD PAYMENT TO BEAN THERE COFFEE"),
                new BankTransaction(3, new DateOnly(2026, 4, 5), 3800.00m, "GBP", "FASTER PAYMENT FROM OAKFIELD CAFES, INV 1042"),
            ],
            statement.Transactions);
    }

    [Fact]
    public void Reads_amounts_the_same_whatever_the_machine_culture()
    {
        var original = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("de-DE");
        try
        {
            var amounts = Larkspur.Read(Statement).Transactions.Select(row => row.Amount);

            Assert.Equal([-4.20m, 3800.00m], amounts);
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    [Fact]
    public void Quarantines_each_bad_row_with_a_reason_and_keeps_the_good_ones()
    {
        var statement = Larkspur.Read("""
            Date,Description,Amount,Balance
            03/04/2026,CARD PAYMENT TO BEAN THERE COFFEE,-4.20,1995.80
            31/02/2026,CARD PAYMENT TO BEAN THERE COFFEE,-4.20,1991.60
            04/04/2026,CARD PAYMENT TO BEAN THERE COFFEE,N/A,1991.60
            04/04/2026,CARD PAYMENT TO BEAN THERE COFFEE,-4.205,1991.60
            04/04/2026,,-4.20,1991.60
            04/04/2026,CARD PAYMENT TO BEAN THERE COFFEE,-4.20
            05/04/2026,"BROKEN "QUOTE,-1.00,1990.60
            06/04/2026,BIG,99999999999999999.00,0.00
            2026-04-07,,abc,0.00
            07/04/2026,FASTER PAYMENT FROM OAKFIELD CAFES,3800.00,5790.60
            """);

        Assert.Equal(
            [
                new BankTransaction(2, new DateOnly(2026, 4, 3), -4.20m, "GBP", "CARD PAYMENT TO BEAN THERE COFFEE"),
                new BankTransaction(11, new DateOnly(2026, 4, 7), 3800.00m, "GBP", "FASTER PAYMENT FROM OAKFIELD CAFES"),
            ],
            statement.Transactions);
        Assert.Equal(
            [
                new QuarantinedRow(3, "31/02/2026,CARD PAYMENT TO BEAN THERE COFFEE,-4.20,1991.60", "Date \"31/02/2026\" is not a real date in the form dd/MM/yyyy."),
                new QuarantinedRow(4, "04/04/2026,CARD PAYMENT TO BEAN THERE COFFEE,N/A,1991.60", "Amount \"N/A\" is not a number."),
                new QuarantinedRow(5, "04/04/2026,CARD PAYMENT TO BEAN THERE COFFEE,-4.205,1991.60", "Amount \"-4.205\" has a fraction of a penny."),
                new QuarantinedRow(6, "04/04/2026,,-4.20,1991.60", "Description is empty."),
                new QuarantinedRow(7, "04/04/2026,CARD PAYMENT TO BEAN THERE COFFEE,-4.20", "The row has 3 fields but the header has 4."),
                new QuarantinedRow(8, "05/04/2026,\"BROKEN \"QUOTE,-1.00,1990.60", "The row has broken quotes."),
                new QuarantinedRow(9, "06/04/2026,BIG,99999999999999999.00,0.00", "Amount \"99999999999999999.00\" is too large."),
                new QuarantinedRow(10, "2026-04-07,,abc,0.00", "Date \"2026-04-07\" is not a real date in the form dd/MM/yyyy. Amount \"abc\" is not a number. Description is empty."),
            ],
            statement.Quarantined);
        Assert.Equal(10, statement.RowsRead);
    }

    [Fact]
    public void Quarantines_a_description_with_a_nul_character()
    {
        var statement = Larkspur.Read("Date,Description,Amount,Balance\n03/04/2026,BEAN\0THERE,-4.20,1995.80\n");

        Assert.Equal("Description contains a NUL character.", Assert.Single(statement.Quarantined).Reason);
    }

    [Fact]
    public void Rejects_a_file_whose_header_is_not_larkspurs()
    {
        var statement = Larkspur.Read("""
            Posted,Payee,Money In,Money Out,Balance
            05 Mar 2026,BEAN THERE COFFEE,,4.20,995.80
            """);

        Assert.Equal("The header columns \"Posted\", \"Payee\", \"Money In\", \"Money Out\", \"Balance\" are not Larkspur's \"Date\", \"Description\", \"Amount\", \"Balance\".", statement.Rejection);
        Assert.Empty(statement.Transactions);
        Assert.Empty(statement.Quarantined);
    }

    [Fact]
    public void Rejects_an_empty_file_as_having_no_header()
    {
        Assert.Equal("The file has no header.", Larkspur.Read("").Rejection);
    }

    [Fact]
    public void Rejects_a_header_with_broken_quotes_and_shows_its_real_columns()
    {
        var statement = Larkspur.Read("""
            Date,"Description,Amount,Balance
            03/04/2026,CARD PAYMENT TO BEAN THERE COFFEE,-4.20,1995.80
            """);

        Assert.Equal("The header columns \"Date\", \"Description,Amount,Balance\" are not Larkspur's \"Date\", \"Description\", \"Amount\", \"Balance\".", statement.Rejection);
    }
}
