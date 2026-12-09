using Npgsql;
using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(BankFeeds.Data.Tests.PostgresServer))]

namespace BankFeeds.Data.Tests;

public sealed class PostgresServer : IAsyncLifetime
{
    readonly PostgreSqlContainer container = new PostgreSqlBuilder("postgres:18-alpine").Build();

    public async ValueTask InitializeAsync() => await container.StartAsync();

    public ValueTask DisposeAsync() => container.DisposeAsync();

    public async Task<NpgsqlDataSource> NewDatabase()
    {
        var name = $"test_{Guid.NewGuid():N}";
        await using (var server = NpgsqlDataSource.Create(container.GetConnectionString()))
            await server.CreateCommand($"create database {name}").ExecuteNonQueryAsync();
        var settings = new NpgsqlConnectionStringBuilder(container.GetConnectionString()) { Database = name };
        var db = NpgsqlDataSource.Create(settings.ConnectionString);
        await Migrator.Run(db);
        return db;
    }
}
