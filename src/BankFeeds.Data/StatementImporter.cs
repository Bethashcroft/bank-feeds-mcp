using BankFeeds.Core.Accounts;
using BankFeeds.Core.Rates;
using BankFeeds.Core.Statements;
using Npgsql;

namespace BankFeeds.Data;

public static class StatementImporter
{
    public static async Task<ImportRecord> Import(NpgsqlDataSource db, Account account, StatementFile file, ExchangeRates rates)
    {
        var statement = StatementReader.Read(file).ForAccount(account).Since(account.OpeningDate).InPounds(rates);
        await using var connection = await db.OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await AccountStore.AddOrCheck(connection, account);
        var loadedAs = await ImportLog.LoadedAs(connection, account.Id, file.Sha256);
        var importId = await ImportLog.Start(connection, account.Id, file, statement);
        var record = loadedAs is null
            ? await Save(connection, importId, account.Id, file.Name, statement)
            : Skipped(account.Id, file.Name, statement, loadedAs);
        await ImportLog.Finish(connection, importId, record);
        await transaction.CommitAsync();
        return record;
    }

    static async Task<ImportRecord> Save(NpgsqlConnection connection, long importId, string accountId, string fileName, Statement statement)
    {
        var loaded = await TransactionStore.Insert(connection, accountId, importId, statement.Transactions);
        await QuarantineStore.Insert(connection, importId, statement.Quarantined);
        return new ImportRecord(
            accountId,
            fileName,
            statement.Format?.Name,
            statement.Rejection is null ? "loaded" : "rejected",
            statement.RowsRead,
            loaded,
            statement.Transactions.Count - loaded,
            statement.Quarantined.Count,
            statement.Rejection);
    }

    static ImportRecord Skipped(string accountId, string fileName, Statement statement, string loadedAs) =>
        new(accountId, fileName, statement.Format?.Name, "skipped", 0, 0, 0, 0, $"The same file was already loaded as {loadedAs}.");
}
