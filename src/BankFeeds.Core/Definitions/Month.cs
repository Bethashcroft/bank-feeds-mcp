namespace BankFeeds.Core.Definitions;

public static class Month
{
    public static DateOnly Of(DateOnly ukDate) => new(ukDate.Year, ukDate.Month, 1);

    public static DateOnly EndOf(DateOnly month) => Of(month).AddMonths(1).AddDays(-1);

    public static Period Whole(DateOnly day) => new(Of(day), EndOf(day));

    public static DateOnly FirstFullFrom(DateOnly day) => day == Of(day) ? day : Of(day).AddMonths(1);
}
