namespace BankFeeds.Seed;

static class Transfers
{
    const decimal MonthlyFloat = 6_500m;
    static readonly DateOnly OvenMoneyDay = new(2026, 11, 18);
    const decimal OvenMoney = 7_500m;

    public static IEnumerable<(DateOnly Date, decimal Amount)> ToCopperbeech() =>
    [
        .. SeedYear.Months().Select(month => (month.AddDays(1), MonthlyFloat)),
        (OvenMoneyDay, OvenMoney),
    ];

    public static IEnumerable<(DateTimeOffset At, decimal Amount)> Payouts(IReadOnlyList<LedgerRow> sales)
    {
        var since = DateTimeOffset.MinValue;
        foreach (var monday in SeedYear.Mondays())
        {
            var at = SeedYear.At(monday, 6);
            var amount = sales.Where(sale => sale.Currency == "GBP" && sale.Utc > since && sale.Utc <= at).Sum(sale => sale.Amount);
            since = at;
            if (amount > 0)
                yield return (at, amount);
        }
    }
}
