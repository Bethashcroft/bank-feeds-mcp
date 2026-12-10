using Npgsql;

namespace BankFeeds.Data.Tests;

public class SchemaTests(PostgresServer server)
{
    [Fact]
    public async Task Refuses_an_import_log_whose_rows_do_not_add_up()
    {
        await using var db = await server.NewDatabase();
        await using var command = db.CreateCommand("""
            insert into accounts (id, bank, opening_balance, opening_date) values ('larkspur-current', 'Larkspur Bank', 0, '2026-01-01');
            insert into imports (account_id, file_name, file_sha256, format, status, rows_read, rows_loaded, rows_quarantined)
            values ('larkspur-current', '2026-04.csv', 'abc', 'larkspur-v1', 'loaded', 3, 1, 1);
            """);

        var error = await Assert.ThrowsAsync<PostgresException>(() => command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken));

        Assert.Equal("imports_rows_add_up", error.ConstraintName);
    }

    [Fact]
    public async Task Refuses_a_loaded_import_with_no_format()
    {
        await using var db = await server.NewDatabase();
        await using var command = db.CreateCommand("""
            insert into accounts (id, bank, opening_balance, opening_date) values ('larkspur-current', 'Larkspur Bank', 0, '2026-01-01');
            insert into imports (account_id, file_name, file_sha256, format, status, rows_read, rows_loaded)
            values ('larkspur-current', '2026-04.csv', 'abc', null, 'loaded', 1, 1);
            """);

        var error = await Assert.ThrowsAsync<PostgresException>(() => command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken));

        Assert.Equal("imports_format_unless_rejected", error.ConstraintName);
    }
}
