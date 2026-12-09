using System.Globalization;
using BankFeeds.Core.Rates;
using BankFeeds.Core.Setup;
using Dapper;
using Npgsql;

namespace BankFeeds.Data;

static class ExchangeRateStore
{
    const string AddSql = "insert into exchange_rates (currency, month, gbp_per_unit) values (@Currency, @Month, @GbpPerUnit) on conflict (currency, month) do nothing";
    const string StoredSql = "select gbp_per_unit from exchange_rates where currency = @Currency and month = @Month";

    public static async Task AddOrCheckAll(NpgsqlDataSource db, ExchangeRates rates)
    {
        await using var connection = await db.OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        foreach (var rate in rates.All)
            await AddOrCheck(connection, rate);
        await transaction.CommitAsync();
    }

    static async Task AddOrCheck(NpgsqlConnection connection, ExchangeRate rate)
    {
        await connection.ExecuteAsync(AddSql, rate);
        var stored = await connection.ExecuteScalarAsync<decimal>(StoredSql, rate);
        if (stored != rate.GbpPerUnit)
            throw new SetupException($"exchange_rates.csv gives the {rate.Currency} rate for {Text(rate.Month)} as {Text(rate.GbpPerUnit)}, but the database already has {Text(stored)}.");
    }

    static string Text(DateOnly month) => month.ToString("yyyy-MM", CultureInfo.InvariantCulture);

    static string Text(decimal rate) => rate.ToString(CultureInfo.InvariantCulture);
}
