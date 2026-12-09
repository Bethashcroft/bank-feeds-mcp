using BankFeeds.Core.Accounts;
using BankFeeds.Core.Statements;

namespace BankFeeds.Core.Tests.Statements;

public class StatementTests
{
    const string CopperbeechStatement = "Posted,Payee,Money In,Money Out,Balance\n01 Apr 2026,TRANSFER FROM LARKSPUR,£5000.00,,£5000.00\n";

    [Fact]
    public void Rejects_a_statement_from_another_bank_than_the_accounts()
    {
        var statement = CsvStatement.Read(CopperbeechStatement).ForAccount(new Account("larkspur-current", "Larkspur Bank"));

        Assert.Equal("This is a Copperbeech Bank statement, but larkspur-current is a Larkspur Bank account.", statement.Rejection);
        Assert.Equal("copperbeech-v1", statement.Format?.Name);
        Assert.Equal(0, statement.RowsRead);
    }

    [Fact]
    public void Keeps_a_statement_from_the_accounts_own_bank()
    {
        var statement = CsvStatement.Read(CopperbeechStatement);

        Assert.Same(statement, statement.ForAccount(new Account("copperbeech-suppliers", "Copperbeech Bank")));
    }

    [Fact]
    public void Keeps_the_reason_of_a_statement_in_no_format_we_know()
    {
        var statement = CsvStatement.Read("Date,Details,Amount\n");

        Assert.Same(statement, statement.ForAccount(new Account("larkspur-current", "Larkspur Bank")));
    }
}
