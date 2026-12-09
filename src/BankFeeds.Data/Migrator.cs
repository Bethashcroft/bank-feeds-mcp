using Dapper;
using Npgsql;

namespace BankFeeds.Data;

public static class Migrator
{
    const string CreateHistory = """
        create table if not exists schema_migrations (
            name text primary key,
            applied_at timestamptz not null default now()
        )
        """;

    public static async Task Run(NpgsqlDataSource db)
    {
        await using var connection = await db.OpenConnectionAsync();
        await connection.ExecuteAsync(CreateHistory);
        var applied = await Applied(db);
        foreach (var migration in Migration.All().Where(migration => !applied.Contains(migration.Name)))
            await Apply(connection, migration);
    }

    public static async Task<IReadOnlyList<string>> Applied(NpgsqlDataSource db)
    {
        await using var connection = await db.OpenConnectionAsync();
        return [.. await connection.QueryAsync<string>("select name from schema_migrations order by name")];
    }

    static async Task Apply(NpgsqlConnection connection, Migration migration)
    {
        await using var transaction = await connection.BeginTransactionAsync();
        await connection.ExecuteAsync(migration.Sql);
        await connection.ExecuteAsync("insert into schema_migrations (name) values (@Name)", new { migration.Name });
        await transaction.CommitAsync();
    }
}
