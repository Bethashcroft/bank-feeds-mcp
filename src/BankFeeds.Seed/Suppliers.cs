namespace BankFeeds.Seed;

static class Suppliers
{
    static readonly DateOnly NewOvenDay = new(2026, 11, 19);

    public static IEnumerable<LedgerRow> Rows() =>
    [
        .. SeedYear.Days().SelectMany(Weekly),
        .. SeedYear.Months().Select(month => Paid(month.AddDays(14), "PACKRIGHT PACKAGING", 380m, 25)),
        new(NewOvenDay, "GREYSTONE OVENS LTD", -7_450m),
    ];

    static IEnumerable<LedgerRow> Weekly(DateOnly day) => day.DayOfWeek switch
    {
        DayOfWeek.Tuesday => [Paid(day, "MILLSTONE FLOUR LTD", 950m, 80)],
        DayOfWeek.Thursday => [Paid(day, "DALE FARM DAIRY", 300m, 30)],
        _ => [],
    };

    static LedgerRow Paid(DateOnly day, string payee, decimal usual, int range) =>
        new(day, payee, -(usual + Jitter.Pounds(day, range)));
}
