using System.Globalization;

namespace BankFeeds.Seed;

static class SeedYear
{
    static readonly DateOnly First = new(2025, 12, 1);
    static readonly DateOnly Last = new(2026, 11, 30);

    public static IEnumerable<DateOnly> Days()
    {
        for (var day = First; day <= Last; day = day.AddDays(1))
            yield return day;
    }

    public static IEnumerable<DateOnly> Months() => Days().Where(day => day.Day == 1);

    public static IEnumerable<DateOnly> Mondays() => Days().Where(day => day.DayOfWeek == DayOfWeek.Monday);

    public static StatementPeriod MonthOf(DateOnly month) =>
        new($"{month.ToString("yyyy-MM", CultureInfo.InvariantCulture)}.csv", month, month.AddMonths(1).AddDays(-1));

    public static DateTimeOffset At(DateOnly day, int hour, int minute = 0) =>
        new(day.ToDateTime(new TimeOnly(hour, minute)), TimeSpan.Zero);
}
