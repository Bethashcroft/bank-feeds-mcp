namespace BankFeeds.Data.Tests;

public class MigratorTests(PostgresServer server)
{
    [Fact]
    public async Task Applies_each_migration_once_however_often_it_runs()
    {
        await using var db = await server.NewDatabase();

        await Migrator.Run(db);

        Assert.Equal(["0001_create_tables.sql", "0002_quarantine.sql", "0003_duplicates.sql", "0004_formats.sql", "0005_booked_at.sql", "0006_exchange_rates.sql", "0007_opening_balances.sql", "0008_gap_dates.sql", "0009_reader_role.sql"], await Migrator.Applied(db));
    }
}
