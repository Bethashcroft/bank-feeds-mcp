using BankFeeds.Core.Statements;
using Dapper;
using Npgsql;

namespace BankFeeds.Data;

public static class ImportLog
{
    const string StartSql = """
        insert into imports (account_id, file_name, file_sha256, format, first_day, last_day, status)
        values (@accountId, @Name, @Sha256, @Format, @FirstDay, @LastDay, 'started')
        returning id
        """;

    const string FinishSql = """
        update imports
        set status = @Status, rows_read = @RowsRead, rows_loaded = @RowsLoaded,
            rows_duplicate = @RowsDuplicate, rows_quarantined = @RowsQuarantined, reason = @Reason
        where id = @importId
        """;

    const string AllSql = """
        select account_id as AccountId, file_name as FileName, format as Format, status as Status,
               rows_read as RowsRead, rows_loaded as RowsLoaded, rows_duplicate as RowsDuplicate,
               rows_quarantined as RowsQuarantined,
               reason as Reason
        from imports
        order by id
        """;

    const string LoadedAsSql = """
        select file_name
        from imports
        where account_id = @accountId and file_sha256 = @sha256 and status = 'loaded'
        """;

    public static Task<string?> LoadedAs(NpgsqlConnection connection, string accountId, string sha256) =>
        connection.QuerySingleOrDefaultAsync<string?>(LoadedAsSql, new { accountId, sha256 });

    public static Task<long> Start(NpgsqlConnection connection, string accountId, StatementFile file, Statement statement) =>
        connection.ExecuteScalarAsync<long>(StartSql, new { accountId, file.Name, file.Sha256, Format = statement.Format?.Name, statement.FirstDay, statement.LastDay });

    public static Task Finish(NpgsqlConnection connection, long importId, ImportRecord record) =>
        connection.ExecuteAsync(FinishSql, new
        {
            importId,
            record.Status,
            record.RowsRead,
            record.RowsLoaded,
            record.RowsDuplicate,
            record.RowsQuarantined,
            Reason = record.Reason is null ? null : PostgresText.WithoutNul(record.Reason),
        });

    public static async Task<IReadOnlyList<ImportRecord>> All(NpgsqlDataSource db)
    {
        await using var connection = await db.OpenConnectionAsync();
        return [.. await connection.QueryAsync<ImportRecord>(AllSql)];
    }
}
