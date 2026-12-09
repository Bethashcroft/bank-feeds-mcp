using BankFeeds.Core.Statements;

namespace BankFeeds.Core.Tests.Statements;

public class StatementReaderTests
{
    [Fact]
    public void Rejects_a_file_that_is_not_utf8_text()
    {
        byte[] windows1252 = [.. "Date,Description,Amount,Balance\n03/04/2026,CAF"u8, 0xC9, .. ",-4.20,1995.80\n"u8];

        var statement = StatementReader.Read(StatementFile.FromBytes("2026-04.csv", windows1252));

        Assert.Equal("The file is not UTF-8 text.", statement.Rejection);
        Assert.Null(statement.Format);
    }

    [Fact]
    public void Reads_a_utf8_file_as_a_bank_statement()
    {
        var statement = StatementReader.Read(StatementFile.FromBytes("2026-04.csv", """
            Date,Description,Amount,Balance
            03/04/2026,CAFÉ £5 DEAL,-5.00,1995.00
            """u8.ToArray()));

        Assert.Equal("CAFÉ £5 DEAL", Assert.Single(statement.Transactions).Description);
    }
}
