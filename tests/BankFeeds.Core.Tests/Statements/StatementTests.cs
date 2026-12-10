using BankFeeds.Core.Accounts;
using BankFeeds.Core.Rates;
using BankFeeds.Core.Statements;

namespace BankFeeds.Core.Tests.Statements;

public class StatementTests
{
    static readonly Account LarkspurCurrent = new("larkspur-current", "Larkspur Bank", 0m, new DateOnly(2026, 4, 1));
    static readonly Account CopperbeechSuppliers = new("copperbeech-suppliers", "Copperbeech Bank", 0m, new DateOnly(2026, 4, 1));

    const string CopperbeechStatement = "Posted,Payee,Money In,Money Out,Balance\n01 Apr 2026,TRANSFER FROM LARKSPUR,£5000.00,,£5000.00\n";

    [Fact]
    public void Rejects_a_statement_from_another_bank_than_the_accounts()
    {
        var statement = CsvStatement.Read(CopperbeechStatement).ForAccount(LarkspurCurrent);

        Assert.Equal("This is a Copperbeech Bank statement, but larkspur-current is a Larkspur Bank account.", statement.Rejection);
        Assert.Equal("copperbeech-v1", statement.Format?.Name);
        Assert.Equal(0, statement.RowsRead);
    }

    [Fact]
    public void Keeps_a_statement_from_the_accounts_own_bank()
    {
        var statement = CsvStatement.Read(CopperbeechStatement);

        Assert.Same(statement, statement.ForAccount(CopperbeechSuppliers));
    }

    [Fact]
    public void Keeps_the_reason_of_a_statement_in_no_format_we_know()
    {
        var statement = CsvStatement.Read("Date,Details,Amount\n");

        Assert.Same(statement, statement.ForAccount(LarkspurCurrent));
    }

    [Fact]
    public void Converts_each_row_to_pounds_and_quarantines_a_row_with_no_rate_for_its_month()
    {
        var rates = new ExchangeRates([new ExchangeRate("EUR", new DateOnly(2026, 4, 1), 0.86m)]);

        var statement = CsvStatement.Read("""
            timestamp,counterparty,reference,amount,currency,direction
            2026-04-01T09:00:00Z,CARD SALES,BATCH 1,10.00,GBP,in
            2026-04-30T23:30:00Z,CARD SALES,BATCH 2,38.00,EUR,in
            2026-04-01T10:00:00Z,CARD SALES,BATCH 3,sideways,GBP,in
            2026-04-01T11:00:00Z,CARD SALES,BATCH 4,38.00,EUR,in
            """).InPounds(rates);

        Assert.Equal([10.00m, 32.68m], statement.Transactions.Select(row => row.AmountGbp));
        Assert.Equal(
            [
                new QuarantinedRow(3, "2026-04-30T23:30:00Z,CARD SALES,BATCH 2,38.00,EUR,in", "There is no EUR rate for 2026-05.", new DateOnly(2026, 5, 1)),
                new QuarantinedRow(4, "2026-04-01T10:00:00Z,CARD SALES,BATCH 3,sideways,GBP,in", "amount \"sideways\" is not a number.", new DateOnly(2026, 4, 1)),
            ],
            statement.Quarantined);
        Assert.Equal(4, statement.RowsRead);
    }

    [Fact]
    public void Quarantines_a_row_from_before_the_opening_balance()
    {
        var statement = CsvStatement.Read("""
            Posted,Payee,Money In,Money Out,Balance
            31 Mar 2026,MILLSTONE FLOUR LTD,,£10.00,£0.00
            01 Apr 2026,MILLSTONE FLOUR LTD,,£20.00,-£20.00
            """).Since(new DateOnly(2026, 4, 1));

        Assert.Equal([-20.00m], statement.Transactions.Select(row => row.Amount));
        Assert.Equal(
            [new QuarantinedRow(2, "31 Mar 2026,MILLSTONE FLOUR LTD,,£10.00,£0.00", "The row is from 2026-03-31, before the opening balance on 2026-04-01.", new DateOnly(2026, 3, 31))],
            statement.Quarantined);
    }

    [Fact]
    public void Covers_every_day_it_can_read_even_from_rows_it_holds_back()
    {
        var statement = CsvStatement.Read("""
            Posted,Payee,Money In,Money Out,Balance
            31 Apr 2026,MILLSTONE FLOUR LTD,,£10.00,£0.00
            03 Apr 2026,MILLSTONE FLOUR LTD,,£20.00,-£20.00
            09 May 2026,MILLSTONE FLOUR LTD,,lots,-£20.00
            """);

        Assert.Equal((new DateOnly(2026, 4, 3), new DateOnly(2026, 5, 9)), (statement.FirstDay, statement.LastDay));
        Assert.Equal((null, null), (Statement.Rejected("Unreadable.").FirstDay, Statement.Rejected("Unreadable.").LastDay));
    }

    [Fact]
    public void Keeps_a_rejected_statement_rejected_when_converting_to_pounds()
    {
        var statement = CsvStatement.Read(CopperbeechStatement).ForAccount(LarkspurCurrent);

        Assert.Equal(statement.Rejection, statement.InPounds(ExchangeRates.None).Rejection);
    }
}
