using BankFeeds.Core.Statements;
using Dapper;
using Npgsql;

namespace BankFeeds.Data;

public static class QuarantineStore
{
    const string InsertSql = """
        insert into quarantined_rows (import_id, line_number, raw_line, reason)
        select @import, line_number, raw_line, reason
        from unnest(@lines, @rawLines, @reasons) as source (line_number, raw_line, reason)
        """;

    const string AllSql = """
        select line_number as LineNumber, raw_line as RawLine, reason as Reason
        from quarantined_rows
        order by import_id, line_number
        """;

    public static async Task Insert(NpgsqlConnection connection, long importId, IReadOnlyList<QuarantinedRow> rows)
    {
        await using var command = new NpgsqlCommand(InsertSql, connection);
        command.Parameters.AddWithValue("import", importId);
        command.Parameters.AddWithValue("lines", rows.Select(row => row.LineNumber).ToArray());
        command.Parameters.AddWithValue("rawLines", rows.Select(row => PostgresText.WithoutNul(row.RawLine)).ToArray());
        command.Parameters.AddWithValue("reasons", rows.Select(row => PostgresText.WithoutNul(row.Reason)).ToArray());
        await command.ExecuteNonQueryAsync();
    }

    public static async Task<IReadOnlyList<QuarantinedRow>> All(NpgsqlDataSource db)
    {
        await using var connection = await db.OpenConnectionAsync();
        return [.. await connection.QueryAsync<QuarantinedRow>(AllSql)];
    }
}
