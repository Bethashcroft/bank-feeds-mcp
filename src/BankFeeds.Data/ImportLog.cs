using BankFeeds.Core.Statements;
using Dapper;
using Npgsql;

namespace BankFeeds.Data;

public static class ImportLog
{
    const string StartSql = """
        insert into imports (account_id, file_name, file_sha256, format, status)
        values (@accountId, @Name, @Sha256, @format, 'started')
        returning id
        """;

    const string FinishSql = """
        update imports
        set status = @Status, rows_read = @RowsRead, rows_loaded = @RowsLoaded,
            rows_quarantined = @RowsQuarantined, reason = @Reason
        where id = @importId
        """;

    const string AllSql = """
        select account_id as AccountId, file_name as FileName, format as Format, status as Status,
               rows_read as RowsRead, rows_loaded as RowsLoaded, rows_quarantined as RowsQuarantined,
               reason as Reason
        from imports
        order by id
        """;

    public static Task<long> Start(NpgsqlConnection connection, string accountId, StatementFile file, string format) =>
        connection.ExecuteScalarAsync<long>(StartSql, new { accountId, file.Name, file.Sha256, format });

    public static Task Finish(NpgsqlConnection connection, long importId, ImportRecord record) =>
        connection.ExecuteAsync(FinishSql, new
        {
            importId,
            record.Status,
            record.RowsRead,
            record.RowsLoaded,
            record.RowsQuarantined,
            Reason = record.Reason is null ? null : PostgresText.WithoutNul(record.Reason),
        });

    public static async Task<IReadOnlyList<ImportRecord>> All(NpgsqlDataSource db)
    {
        await using var connection = await db.OpenConnectionAsync();
        return [.. await connection.QueryAsync<ImportRecord>(AllSql)];
    }
}
