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
        var statement = CsvStatement.Read(Statement);

        Assert.Equal("larkspur-v1", statement.Format?.Name);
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
            var amounts = CsvStatement.Read(Statement).Transactions.Select(row => row.Amount);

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
        var statement = CsvStatement.Read("""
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
                new QuarantinedRow(4, "04/04/2026,CARD PAYMENT TO BEAN THERE COFFEE,N/A,1991.60", "Amount \"N/A\" is not a number.", new DateOnly(2026, 4, 4)),
                new QuarantinedRow(5, "04/04/2026,CARD PAYMENT TO BEAN THERE COFFEE,-4.205,1991.60", "Amount \"-4.205\" has a fraction of a penny.", new DateOnly(2026, 4, 4)),
                new QuarantinedRow(6, "04/04/2026,,-4.20,1991.60", "Description is empty.", new DateOnly(2026, 4, 4)),
                new QuarantinedRow(7, "04/04/2026,CARD PAYMENT TO BEAN THERE COFFEE,-4.20", "The row has 3 fields but the header has 4."),
                new QuarantinedRow(8, "05/04/2026,\"BROKEN \"QUOTE,-1.00,1990.60", "The row has broken quotes."),
                new QuarantinedRow(9, "06/04/2026,BIG,99999999999999999.00,0.00", "Amount \"99999999999999999.00\" is too large.", new DateOnly(2026, 4, 6)),
                new QuarantinedRow(10, "2026-04-07,,abc,0.00", "Date \"2026-04-07\" is not a real date in the form dd/MM/yyyy. Amount \"abc\" is not a number. Description is empty."),
            ],
            statement.Quarantined);
        Assert.Equal(10, statement.RowsRead);
    }

    [Fact]
    public void Quarantines_a_description_with_a_nul_character()
    {
        var statement = CsvStatement.Read("Date,Description,Amount,Balance\n03/04/2026,BEAN\0THERE,-4.20,1995.80\n");

        Assert.Equal("Description contains a NUL character.", Assert.Single(statement.Quarantined).Reason);
    }

    [Fact]
    public void Reads_the_newer_format_with_the_year_first()
    {
        var statement = CsvStatement.Read("""
            Transaction Date,Transaction Details,Amount (GBP),Balance (GBP)
            2026-07-03,CARD PAYMENT TO BEAN THERE COFFEE,-4.20,1995.80
            2026-07-05,"FASTER PAYMENT FROM OAKFIELD CAFES, INV 1045",3800.00,5795.80
            """);

        Assert.Equal("larkspur-v2", statement.Format?.Name);
        Assert.Equal(
            [
                new BankTransaction(2, new DateOnly(2026, 7, 3), -4.20m, "GBP", "CARD PAYMENT TO BEAN THERE COFFEE"),
                new BankTransaction(3, new DateOnly(2026, 7, 5), 3800.00m, "GBP", "FASTER PAYMENT FROM OAKFIELD CAFES, INV 1045"),
            ],
            statement.Transactions);
    }

    [Fact]
    public void Quarantines_a_day_first_date_in_the_newer_format()
    {
        var statement = CsvStatement.Read("""
            Transaction Date,Transaction Details,Amount (GBP),Balance (GBP)
            03/07/2026,CARD PAYMENT TO BEAN THERE COFFEE,-4.20,1995.80
            """);

        Assert.Equal("Transaction Date \"03/07/2026\" is not a real date in the form yyyy-MM-dd.", Assert.Single(statement.Quarantined).Reason);
    }
}
