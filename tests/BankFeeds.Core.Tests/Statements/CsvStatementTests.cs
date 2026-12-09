using BankFeeds.Core.Statements;

namespace BankFeeds.Core.Tests.Statements;

public class CsvStatementTests
{
    [Theory]
    [InlineData("Date,Description,Amount,Balance", "larkspur-v1")]
    [InlineData("Transaction Date,Transaction Details,Amount (GBP),Balance (GBP)", "larkspur-v2")]
    [InlineData("Posted,Payee,Money In,Money Out,Balance", "copperbeech-v1")]
    [InlineData("timestamp,counterparty,reference,amount,currency,direction", "harbourline-v1")]
    public void Knows_each_bank_format_by_its_header(string header, string format)
    {
        Assert.Equal(format, CsvStatement.Read(header + "\n").Format?.Name);
    }

    [Theory]
    [InlineData("Date,Details,Amount", "\"Date\", \"Details\", \"Amount\"")]
    [InlineData("date,description,amount,balance", "\"date\", \"description\", \"amount\", \"balance\"")]
    [InlineData("Date,Description,Amount,Balance,", "\"Date\", \"Description\", \"Amount\", \"Balance\", \"\"")]
    public void Rejects_a_header_that_is_not_exactly_a_bank_format_we_know(string header, string quoted)
    {
        var statement = CsvStatement.Read(header + "\n03/04/2026,COFFEE,-4.20,1995.80\n");

        Assert.Equal($"The header columns {quoted} don't match any bank format we know.", statement.Rejection);
        Assert.Null(statement.Format);
        Assert.Equal(0, statement.RowsRead);
    }

    [Fact]
    public void Rejects_an_empty_file_as_having_no_header()
    {
        Assert.Equal("The file has no header.", CsvStatement.Read("").Rejection);
    }

    [Fact]
    public void Rejects_a_header_with_broken_quotes_and_shows_its_real_columns()
    {
        var statement = CsvStatement.Read("""
            Date,"Description,Amount,Balance
            03/04/2026,CARD PAYMENT TO BEAN THERE COFFEE,-4.20,1995.80
            """);

        Assert.Equal("The header columns \"Date\", \"Description,Amount,Balance\" don't match any bank format we know.", statement.Rejection);
    }
}
