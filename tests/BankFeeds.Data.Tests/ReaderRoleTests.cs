using Npgsql;

namespace BankFeeds.Data.Tests;

public class ReaderRoleTests(PostgresServer server)
{
    const string Password = "it's only a test";

    [Fact]
    public async Task Can_read_every_table_even_ones_added_later()
    {
        await using var db = await server.NewDatabase();
        await ReaderRole.Allow(db, Password);
        await Run(db, "create table added_later (id int)");
        await using var reader = AsReader(db);

        var tables = await Tables(db);

        Assert.Contains("added_later", tables);
        Assert.Contains("transactions", tables);
        foreach (var table in tables)
            await Run(reader, $"select count(*) from {table}");
    }

    [Theory]
    [InlineData("insert into accounts (id, bank, opening_balance, opening_date) values ('x', 'x', 0, '2026-01-01')")]
    [InlineData("update transactions set amount = 0")]
    [InlineData("delete from quarantined_rows")]
    [InlineData("truncate imports")]
    [InlineData("drop table exchange_rates")]
    [InlineData("create table extra (id int)")]
    public async Task Cannot_change_anything(string sql)
    {
        await using var db = await server.NewDatabase();
        await ReaderRole.Allow(db, Password);
        await using var reader = AsReader(db);

        var error = await Assert.ThrowsAsync<PostgresException>(() => Run(reader, sql));

        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, error.SqlState);
    }

    static NpgsqlDataSource AsReader(NpgsqlDataSource db) =>
        NpgsqlDataSource.Create(new NpgsqlConnectionStringBuilder(db.ConnectionString) { Username = ReaderRole.Name, Password = Password });

    static async Task<List<string>> Tables(NpgsqlDataSource db)
    {
        await using var command = db.CreateCommand("select tablename from pg_tables where schemaname = 'public'");
        await using var rows = await command.ExecuteReaderAsync();
        var tables = new List<string>();
        while (await rows.ReadAsync())
            tables.Add(rows.GetString(0));
        return tables;
    }

    static async Task Run(NpgsqlDataSource db, string sql)
    {
        await using var command = db.CreateCommand(sql);
        await command.ExecuteNonQueryAsync();
    }
}
