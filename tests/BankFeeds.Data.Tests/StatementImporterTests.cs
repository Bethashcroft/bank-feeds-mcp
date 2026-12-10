using BankFeeds.Core.Rates;
using BankFeeds.Core.Setup;
using BankFeeds.Core.Statements;
using Npgsql;

namespace BankFeeds.Data.Tests;

public class StatementImporterTests(PostgresServer server)
{
    [Fact]
    public async Task Quarantines_bad_rows_and_counts_them_in_the_log()
    {
        await using var db = await server.NewDatabase();
        var file = StatementFile.FromBytes("2026-05.csv", "Date,Description,Amount,Balance\n01/05/2026,CARD PAYMENT TO BEAN THERE COFFEE,-4.20,1995.80\n31/02/2026,CARD PAYMENT TO BEAN THERE COFFEE,-4.20,1991.60\n02/05/2026,BEAN\0THERE,-4.20,1991.60\n"u8.ToArray());

        var record = await StatementImporter.Import(db, TestAccounts.LarkspurCurrent, file, ExchangeRates.None);

        Assert.Equal(new ImportRecord("larkspur-current", "2026-05.csv", "larkspur-v1", "loaded", 3, 1, 0, 2, null), record);
        Assert.Equal([record], await ImportLog.All(db));
        Assert.Equal(
            [
                new QuarantinedRow(3, "31/02/2026,CARD PAYMENT TO BEAN THERE COFFEE,-4.20,1991.60", "Date \"31/02/2026\" is not a real date in the form dd/MM/yyyy."),
                new QuarantinedRow(4, "02/05/2026,BEAN\\0THERE,-4.20,1991.60", "Description contains a NUL character.", new DateOnly(2026, 5, 2)),
            ],
            await QuarantineStore.All(db));
    }

    [Fact]
    public async Task Quarantines_a_description_too_long_to_store_instead_of_failing_the_file()
    {
        await using var db = await server.NewDatabase();
        var random = new Random(1);
        var longDescription = new string([.. Enumerable.Range(0, 3000).Select(_ => (char)random.Next('A', 'Z' + 1))]);
        var file = StatementFile.FromBytes("2026-05.csv", System.Text.Encoding.UTF8.GetBytes(
            $"Date,Description,Amount,Balance\n01/05/2026,CARD PAYMENT TO BEAN THERE COFFEE,-4.20,1995.80\n02/05/2026,{longDescription},-1.00,1994.80\n"));

        var record = await StatementImporter.Import(db, TestAccounts.LarkspurCurrent, file, ExchangeRates.None);

        Assert.Equal(new ImportRecord("larkspur-current", "2026-05.csv", "larkspur-v1", "loaded", 2, 1, 0, 1, null), record);
    }

    [Fact]
    public async Task A_database_error_partway_leaves_nothing_behind()
    {
        await using var db = await server.NewDatabase();
        await db.CreateCommand("alter table transactions add constraint fail_for_test check (description <> 'FAIL HERE')").ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
        var file = StatementFile.FromBytes("2026-05.csv", """
            Date,Description,Amount,Balance
            01/05/2026,CARD PAYMENT TO BEAN THERE COFFEE,-4.20,1995.80
            02/05/2026,FAIL HERE,-1.00,1994.80
            03/05/2026,BAD DATE BELOW,-1.00,1993.80
            31/02/2026,QUARANTINED ROW,-1.00,1992.80
            """u8.ToArray());

        await Assert.ThrowsAsync<PostgresException>(() => StatementImporter.Import(db, TestAccounts.LarkspurCurrent, file, ExchangeRates.None));

        Assert.Empty(await ImportLog.All(db));
        Assert.Empty(await TransactionStore.ForAccount(db, "larkspur-current"));
        Assert.Empty(await QuarantineStore.All(db));
    }

    [Fact]
    public async Task Refuses_an_account_whose_bank_has_changed_since_it_was_first_loaded()
    {
        await using var db = await server.NewDatabase();
        await StatementImporter.Import(db, TestAccounts.LarkspurCurrent, StatementFile.FromBytes("2026-04.csv", "Date,Description,Amount,Balance\n03/04/2026,COFFEE,-4.20,1995.80\n"u8.ToArray()), ExchangeRates.None);
        var copperbeech = StatementFile.FromBytes("2026-05.csv", "Posted,Payee,Money In,Money Out,Balance\n02 May 2026,MILLSTONE FLOUR LTD,,£612.40,£3387.60\n"u8.ToArray());

        var error = await Assert.ThrowsAsync<SetupException>(() => StatementImporter.Import(db, TestAccounts.LarkspurCurrent with { Bank = "Copperbeech Bank" }, copperbeech, ExchangeRates.None));

        Assert.Equal("accounts.csv says larkspur-current is a Copperbeech Bank account, but it was first loaded as a Larkspur Bank account.", error.Message);
        Assert.Single(await ImportLog.All(db));
    }
}
