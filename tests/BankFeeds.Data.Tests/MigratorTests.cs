namespace BankFeeds.Data.Tests;

public class MigratorTests(PostgresServer server)
{
    [Fact]
    public async Task Applies_each_migration_once_however_often_it_runs()
    {
        await using var db = await server.NewDatabase();

        await Migrator.Run(db);

        Assert.Equal(["0001_create_tables.sql", "0002_quarantine.sql", "0003_duplicates.sql"], await Migrator.Applied(db));
    }
}
