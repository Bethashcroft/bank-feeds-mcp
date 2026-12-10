using BankFeeds.Core.Definitions;

namespace BankFeeds.Seed;

static class CardSales
{
    static readonly DateOnly QuietFrom = new(2026, 9, 1);
    const decimal QuietShare = 0.7m;
    static readonly DateTimeOffset LateSettlement = new(2026, 3, 31, 23, 30, 0, TimeSpan.Zero);
    static readonly DateOnly WinterEuroDay = new(2026, 2, 14);
    static readonly int[] SummerEuroMonths = [6, 7, 8, 9];
    static readonly int[] SummerEuroDays = [10, 24];

    public static IEnumerable<LedgerRow> Rows() =>
    [
        .. SeedYear.Days().Select(Daily),
        LedgerRow.At(LateSettlement, "CARD SALES", "BATCH 260331 LATE", 64.50m),
        Euro(WinterEuroDay),
        .. SummerEuroMonths.SelectMany(month => SummerEuroDays.Select(day => Euro(new DateOnly(2026, month, day)))),
    ];

    static LedgerRow Daily(DateOnly day) =>
        LedgerRow.At(SeedYear.At(day, 22), "CARD SALES", $"BATCH {Formats.Short(day)}", Takings(day));

    static decimal Takings(DateOnly day)
    {
        var usual = Usual(day.DayOfWeek) + Jitter.Pounds(day, 40);
        return day < QuietFrom ? usual : Money.ToPenny(usual * QuietShare);
    }

    static decimal Usual(DayOfWeek day) => day switch
    {
        DayOfWeek.Saturday => 780m,
        DayOfWeek.Sunday => 450m,
        _ => 520m,
    };

    static LedgerRow Euro(DateOnly day) =>
        LedgerRow.At(SeedYear.At(day, 14), "EURO CARD SALES", $"BATCH {Formats.Short(day)} EUR", 220m + Jitter.Pounds(day, 60), "EUR");
}
