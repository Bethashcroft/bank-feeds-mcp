using Dapper;
using Npgsql;

namespace BankFeeds.Data;

static class AccountStore
{
    public static Task AddIfNew(NpgsqlConnection connection, string id, string bank) =>
        connection.ExecuteAsync(
            "insert into accounts (id, bank) values (@id, @bank) on conflict (id) do nothing",
            new { id, bank });
}
