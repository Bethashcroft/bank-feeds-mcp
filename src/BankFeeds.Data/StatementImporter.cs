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
        var importId = await ImportLog.Start(connection, accountId, file, Format);
        var loaded = await TransactionStore.Insert(connection, accountId, importId, statement.Transactions);
        await QuarantineStore.Insert(connection, importId, statement.Quarantined);
        var record = ToRecord(accountId, file.Name, statement, loaded);
        await ImportLog.Finish(connection, importId, record);
        await transaction.CommitAsync();
        return record;
    }

    static ImportRecord ToRecord(string accountId, string fileName, Statement statement, int loaded) => new(
        accountId,
        fileName,
        Format,
        statement.Rejection is null ? "loaded" : "rejected",
        statement.RowsRead,
        loaded,
        statement.Quarantined.Count,
        statement.Rejection);
}
