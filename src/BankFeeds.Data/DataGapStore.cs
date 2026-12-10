using BankFeeds.Core.Reports;
using Dapper;
using Npgsql;

namespace BankFeeds.Data;

static class DataGapStore
{
    const string UnreadableFilesSql = """
        select rejected.account_id || '/' || rejected.file_name as File, true as WholeFile, accounts.opening_date as "From", null::date as "To"
        from imports as rejected
        join accounts on accounts.id = rejected.account_id
        where rejected.status = 'rejected' and not exists (
            select from imports as later
            where later.id > rejected.id and later.status in ('loaded', 'skipped')
              and (later.file_sha256 = rejected.file_sha256
                   or (later.account_id = rejected.account_id and later.file_name = rejected.file_name)))
        group by rejected.account_id, rejected.file_name, accounts.opening_date
        order by min(rejected.id)
        """;

    const string HeldBackRowsSql = """
        select imports.account_id || '/' || imports.file_name as File, false as WholeFile,
               greatest(coalesce(held.booked_on, imports.first_day), accounts.opening_date) as "From",
               coalesce(held.booked_on, imports.last_day) as "To"
        from quarantined_rows as held
        join imports on imports.id = held.import_id
        join accounts on accounts.id = imports.account_id
        where coalesce(held.booked_on, imports.last_day, accounts.opening_date) >= accounts.opening_date
        order by held.id
        """;

    public static async Task<IReadOnlyList<DataGap>> All(NpgsqlConnection connection) =>
    [
        .. await connection.QueryAsync<DataGap>(UnreadableFilesSql),
        .. await connection.QueryAsync<DataGap>(HeldBackRowsSql),
    ];
}
