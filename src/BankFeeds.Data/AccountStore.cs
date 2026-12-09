using BankFeeds.Core.Accounts;
using BankFeeds.Core.Setup;
using Dapper;
using Npgsql;

namespace BankFeeds.Data;

static class AccountStore
{
    const string AddSql = "insert into accounts (id, bank) values (@Id, @Bank) on conflict (id) do nothing";
    const string BankSql = "select bank from accounts where id = @Id";

    public static async Task AddOrCheckAll(NpgsqlDataSource db, IEnumerable<Account> accounts)
    {
        await using var connection = await db.OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        foreach (var account in accounts)
            await AddOrCheck(connection, account);
        await transaction.CommitAsync();
    }

    public static async Task AddOrCheck(NpgsqlConnection connection, Account account)
    {
        await connection.ExecuteAsync(AddSql, account);
        var storedBank = await connection.ExecuteScalarAsync<string>(BankSql, account);
        if (storedBank != account.Bank)
            throw new SetupException($"accounts.csv says {account.Id} is a {account.Bank} account, but it was first loaded as a {storedBank} account.");
    }
}
