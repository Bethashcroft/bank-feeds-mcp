namespace BankFeeds.Seed;

static class Customers
{
    static readonly DateOnly OakfieldStopsPaying = new(2026, 11, 1);
    const int FirstOakfieldInvoice = 1038;

    public static IEnumerable<LedgerRow> Rows() => SeedYear.Months().SelectMany(Monthly);

    static IEnumerable<LedgerRow> Monthly(DateOnly month, int index)
    {
        if (month < OakfieldStopsPaying)
            yield return Paid(month.AddDays(4), $"FASTER PAYMENT FROM OAKFIELD CAFES, INV {FirstOakfieldInvoice + index}", 3_800m, 50);
        yield return Paid(month.AddDays(7), "FASTER PAYMENT FROM RIVERSIDE DELI", 1_200m, 60);
        yield return Paid(month.AddDays(19), "FASTER PAYMENT FROM THE GREEN KITCHEN", 900m, 50);
    }

    static LedgerRow Paid(DateOnly day, string description, decimal usual, int range) =>
        new(day, description, usual + Jitter.Pounds(day, range));
}
