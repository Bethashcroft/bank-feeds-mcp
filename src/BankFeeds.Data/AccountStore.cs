using System.Globalization;
using BankFeeds.Core.Accounts;
using BankFeeds.Core.Setup;
using Dapper;
using Npgsql;

namespace BankFeeds.Data;

static class AccountStore
{
    const string AddSql = """
        insert into accounts (id, bank, opening_balance, opening_date)
        values (@Id, @Bank, @OpeningBalance, @OpeningDate)
        on conflict (id) do nothing
        """;

    const string AllSql = """
        select id as Id, bank as Bank, opening_balance as OpeningBalance, opening_date as OpeningDate
        from accounts
        """;

    const string StoredSql = $"{AllSql} where id = @Id";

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
        var stored = await connection.QuerySingleAsync<Account>(StoredSql, account);
        if (stored.Bank != account.Bank)
            throw new SetupException($"accounts.csv says {account.Id} is a {account.Bank} account, but it was first loaded as a {stored.Bank} account.");
        if (stored != account)
            throw new SetupException($"accounts.csv says {account.Id} had {Opening(account)}, but it was first loaded with {Opening(stored)}.");
    }

    public static async Task<IReadOnlyList<Account>> All(NpgsqlConnection connection) =>
        [.. (await connection.QueryAsync<Account>(AllSql)).OrderBy(account => account.Id, StringComparer.Ordinal)];

    static string Opening(Account account) =>
        string.Create(CultureInfo.InvariantCulture, $"{account.OpeningBalance:0.00} on {account.OpeningDate:yyyy-MM-dd}");
}
