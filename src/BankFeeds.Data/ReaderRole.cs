using Dapper;
using Npgsql;

namespace BankFeeds.Data;

public static class ReaderRole
{
    public const string Name = "bankfeeds_reader";

    const string AllowLoginSql = $"select format('alter role {Name} login password %L', @password)";

    public static async Task Allow(NpgsqlDataSource db, string password)
    {
        await using var connection = await db.OpenConnectionAsync();
        var allowLogin = await connection.ExecuteScalarAsync<string>(AllowLoginSql, new { password });
        await connection.ExecuteAsync(allowLogin!);
    }
}
