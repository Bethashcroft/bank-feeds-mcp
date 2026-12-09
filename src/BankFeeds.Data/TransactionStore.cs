using BankFeeds.Core.Cleaning;
using BankFeeds.Core.Statements;
using Npgsql;

namespace BankFeeds.Data;

public static class TransactionStore
{
    const string InsertSql = """
        insert into transactions (account_id, import_id, line_number, booked_on, booked_at, amount, currency, amount_gbp, description, fingerprint)
        select @account, @import, line_number, booked_on, booked_at, amount, currency, amount_gbp, description, fingerprint
        from unnest(@lines, @dates, @times, @amounts, @currencies, @amountsGbp, @descriptions, @fingerprints)
            as source (line_number, booked_on, booked_at, amount, currency, amount_gbp, description, fingerprint)
        on conflict (account_id, fingerprint) do nothing
        """;

    const string ForAccountSql = """
        select line_number, booked_on, amount, currency, description, booked_at, amount_gbp
        from transactions
        where account_id = @account
        order by booked_on, import_id, line_number
        """;

    public static async Task<int> Insert(NpgsqlConnection connection, string accountId, long importId, IReadOnlyList<BankTransaction> rows)
    {
        await using var command = new NpgsqlCommand(InsertSql, connection);
        command.Parameters.AddWithValue("account", accountId);
        command.Parameters.AddWithValue("import", importId);
        command.Parameters.AddWithValue("lines", rows.Select(row => row.LineNumber).ToArray());
        command.Parameters.AddWithValue("dates", rows.Select(row => row.BookedOn).ToArray());
        command.Parameters.AddWithValue("times", rows.Select(row => row.BookedAt?.ToUniversalTime()).ToArray());
        command.Parameters.AddWithValue("amounts", rows.Select(row => row.Amount).ToArray());
        command.Parameters.AddWithValue("currencies", rows.Select(row => row.Currency).ToArray());
        command.Parameters.AddWithValue("amountsGbp", rows.Select(row => row.AmountGbp).ToArray());
        command.Parameters.AddWithValue("descriptions", rows.Select(row => row.Description).ToArray());
        command.Parameters.AddWithValue("fingerprints", Fingerprint.ForEach(rows).ToArray());
        return await command.ExecuteNonQueryAsync();
    }

    public static async Task<IReadOnlyList<BankTransaction>> ForAccount(NpgsqlDataSource db, string accountId)
    {
        await using var command = db.CreateCommand(ForAccountSql);
        command.Parameters.AddWithValue("account", accountId);
        await using var reader = await command.ExecuteReaderAsync();
        var rows = new List<BankTransaction>();
        while (await reader.ReadAsync())
            rows.Add(ReadRow(reader));
        return rows;
    }

    static BankTransaction ReadRow(NpgsqlDataReader reader) => new(
        reader.GetInt64(0),
        reader.GetFieldValue<DateOnly>(1),
        reader.GetDecimal(2),
        reader.GetString(3),
        reader.GetString(4),
        reader.IsDBNull(5) ? null : reader.GetFieldValue<DateTimeOffset>(5))
    {
        AmountGbp = reader.GetDecimal(6),
    };
}
