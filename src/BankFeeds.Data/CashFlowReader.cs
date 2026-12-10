using BankFeeds.Core.Definitions;
using BankFeeds.Core.Reports;
using Dapper;
using Npgsql;

namespace BankFeeds.Data;

public static class CashFlowReader
{
    const string BookingsSql = """
        select account_id as AccountId, booked_on as BookedOn, amount as Amount, currency as Currency,
               amount_gbp as AmountGbp, description as Description
        from transactions
        order by booked_on, id
        """;

    public static async Task<IReadOnlyList<CashFlowMonth>> ByMonth(NpgsqlDataSource db)
    {
        await using var connection = await db.OpenConnectionAsync();
        return CashFlow.ByMonth(
            await AccountStore.All(connection),
            [.. await connection.QueryAsync<Booking>(BookingsSql)],
            await DataGapStore.All(connection));
    }
}
