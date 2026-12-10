using BankFeeds.Core.Reports;
using Npgsql;

namespace BankFeeds.Data;

public static class CashFlowReader
{
    public static async Task<IReadOnlyList<CashFlowMonth>> ByMonth(NpgsqlDataSource db) => (await LedgerReader.Read(db)).CashFlow;
}
