using BankFeeds.Core.Reports;
using Dapper;
using Npgsql;

namespace BankFeeds.Data;

public static class DataQualityReader
{
    const string HeldBackRowsSql = """
        select imports.account_id || '/' || imports.file_name as File, held.line_number as LineNumber,
               held.booked_on as "Date", held.reason as Reason, held.raw_line as RawLine
        from quarantined_rows as held
        join imports on imports.id = held.import_id
        order by held.import_id, held.line_number
        """;

    public static async Task<DataQuality> Read(NpgsqlDataSource db)
    {
        IReadOnlyList<ImportRecord> loaded = [.. (await ImportLog.All(db)).Where(record => record.Status == "loaded")];
        await using var connection = await db.OpenConnectionAsync();
        return new DataQuality(
            loaded.Count,
            loaded.Sum(record => record.RowsRead),
            loaded.Sum(record => record.RowsLoaded),
            loaded.Sum(record => record.RowsDuplicate),
            loaded.Sum(record => record.RowsQuarantined),
            await DataGapStore.UnreadableFiles(connection),
            [.. await connection.QueryAsync<HeldBackRow>(HeldBackRowsSql)]);
    }
}
