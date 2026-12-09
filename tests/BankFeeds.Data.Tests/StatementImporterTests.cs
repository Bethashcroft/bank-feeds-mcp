using BankFeeds.Core.Statements;
using Npgsql;

namespace BankFeeds.Data.Tests;

public class StatementImporterTests(PostgresServer server)
{
    [Fact]
    public async Task A_file_that_fails_partway_leaves_nothing_behind()
    {
        await using var db = await server.NewDatabase();
        var file = StatementFile.FromBytes("2026-05.csv", """
            Date,Description,Amount,Balance
            01/05/2026,CARD PAYMENT TO BEAN THERE COFFEE,-4.20,1995.80
            02/05/2026,AMOUNT TOO LARGE FOR THE DATABASE,99999999999999999.00,0.00
            """u8.ToArray());

        await Assert.ThrowsAsync<PostgresException>(() => StatementImporter.Import(db, "larkspur-current", file));

        Assert.Empty(await ImportLog.All(db));
        Assert.Empty(await TransactionStore.ForAccount(db, "larkspur-current"));
    }
}
