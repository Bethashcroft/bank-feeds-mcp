using BankFeeds.Core.Statements;
using Npgsql;

namespace BankFeeds.Data;

public static class StatementImporter
{
    const string Bank = "Larkspur Bank";
    const string Format = "larkspur-v1";

    public static async Task<ImportRecord> Import(NpgsqlDataSource db, string accountId, StatementFile file)
    {
        var rows = Larkspur.Read(file.Text);
        await using var connection = await db.OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await AccountStore.AddIfNew(connection, accountId, Bank);
        var importId = await ImportLog.Start(connection, accountId, file, Format);
        var loaded = await TransactionStore.Insert(connection, accountId, importId, rows);
        var record = new ImportRecord(accountId, file.Name, Format, "loaded", rows.Count, loaded);
        await ImportLog.Finish(connection, importId, record);
        await transaction.CommitAsync();
        return record;
    }
}
