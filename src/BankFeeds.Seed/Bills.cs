namespace BankFeeds.Seed;

static class Bills
{
    static readonly DateOnly PayRise = new(2026, 9, 1);
    static readonly int[] VatMonths = [1, 4, 7, 10];
    static readonly int[] CoffeeDays = [3, 10, 17];
    static readonly DateOnly TwoCoffeeDay = new(2026, 3, 12);
    static readonly DateOnly[] ReliefStaffDays = [new(2026, 6, 10), new(2026, 6, 11)];

    public static IEnumerable<LedgerRow> Rows() =>
    [
        .. SeedYear.Months().SelectMany(Monthly),
        Coffee(TwoCoffeeDay),
        Coffee(TwoCoffeeDay),
        .. ReliefStaffDays.Select(day => new LedgerRow(day, "CARD PAYMENT TO BRIGHTHANDS STAFFING", -250m)),
    ];

    static IEnumerable<LedgerRow> Monthly(DateOnly month)
    {
        yield return new(month, "STANDING ORDER TO ASHGROVE ESTATES", -2_400m);
        if (VatMonths.Contains(month.Month))
            yield return new(month.AddDays(6), "HMRC VAT", -3_200m);
        yield return new(month.AddDays(11), "DIRECT DEBIT BRIGHTWATT ENERGY", -(Energy(month.Month) + Jitter.Pounds(month, 30)));
        yield return new(month.AddDays(27), "BACS PAYROLL HOLLOWMERE STAFF", month < PayRise ? -9_800m : -11_200m);
        foreach (var day in CoffeeDays)
            yield return Coffee(month.AddDays(day - 1));
    }

    static decimal Energy(int month) => month switch
    {
        12 or 1 or 2 => 680m,
        3 or 4 or 5 => 560m,
        6 or 7 or 8 => 420m,
        _ => 520m,
    };

    static LedgerRow Coffee(DateOnly day) => new(day, "CARD PAYMENT TO BEAN THERE COFFEE", -4.20m);
}
