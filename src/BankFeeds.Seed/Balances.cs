namespace BankFeeds.Seed;

sealed record BalancedRow(LedgerRow Row, decimal Balance);

static class Balances
{
    public static List<BalancedRow> Running(IEnumerable<LedgerRow> rows, decimal opening)
    {
        var balance = opening;
        var balanced = new List<BalancedRow>();
        foreach (var row in rows)
        {
            balance += row.Amount;
            balanced.Add(new BalancedRow(row, balance));
        }
        return balanced;
    }
}
