using BankFeeds.Core.Statements;
using Npgsql;

namespace BankFeeds.Data;

public static class StatementImporter
{
    const string Bank = "Larkspur Bank";
    const string Format = "larkspur-v1";

    public static async Task<ImportRecord> Import(NpgsqlDataSource db, string accountId, StatementFile file)
    {
        var statement = StatementReader.Read(file);
        await using var connection = await db.OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await AccountStore.AddIfNew(connection, accountId, Bank);
        var loadedAs = await ImportLog.LoadedAs(connection, accountId, file.Sha256);
        var importId = await ImportLog.Start(connection, accountId, file, Format);
        var record = loadedAs is null
            ? await Save(connection, accountId, importId, file.Name, statement)
            : Skipped(accountId, file.Name, loadedAs);
        await ImportLog.Finish(connection, importId, record);
        await transaction.CommitAsync();
        return record;
    }

    static async Task<ImportRecord> Save(NpgsqlConnection connection, string accountId, long importId, string fileName, Statement statement)
    {
        var loaded = await TransactionStore.Insert(connection, accountId, importId, statement.Transactions);
        await QuarantineStore.Insert(connection, importId, statement.Quarantined);
        return new ImportRecord(
            accountId,
            fileName,
            Format,
            statement.Rejection is null ? "loaded" : "rejected",
            statement.RowsRead,
            loaded,
            statement.Transactions.Count - loaded,
            statement.Quarantined.Count,
            statement.Rejection);
    }

    static ImportRecord Skipped(string accountId, string fileName, string loadedAs) =>
        new(accountId, fileName, Format, "skipped", 0, 0, 0, 0, $"The same file was already loaded as {loadedAs}.");
}
