using BankFeeds.Core.Statements;
using Dapper;
using Npgsql;

namespace BankFeeds.Data;

public static class QuarantineStore
{
    const string InsertSql = """
        insert into quarantined_rows (import_id, line_number, raw_line, reason, booked_on)
        select @import, line_number, raw_line, reason, booked_on
        from unnest(@lines, @rawLines, @reasons, @days) as source (line_number, raw_line, reason, booked_on)
        """;

    const string AllSql = """
        select line_number as LineNumber, raw_line as RawLine, reason as Reason, booked_on as BookedOn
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
        command.Parameters.AddWithValue("days", rows.Select(row => row.BookedOn).ToArray());
        await command.ExecuteNonQueryAsync();
    }

    public static async Task<IReadOnlyList<QuarantinedRow>> All(NpgsqlDataSource db)
    {
        await using var connection = await db.OpenConnectionAsync();
        return [.. await connection.QueryAsync<QuarantinedRow>(AllSql)];
    }
}
