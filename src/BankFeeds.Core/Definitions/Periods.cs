namespace BankFeeds.Core.Definitions;

public sealed record Period(DateOnly From, DateOnly To);

public sealed record Periods(DateOnly LatestDate, Period ThisMonth, Period LastQuarter)
{
    const int MonthsInQuarter = 3;

    public static Periods AsOf(DateOnly latestDate) =>
        new(latestDate, new Period(Month.Of(latestDate), Month.EndOf(latestDate)), QuarterBefore(latestDate));

    static Period QuarterBefore(DateOnly date)
    {
        var monthsIntoQuarter = (date.Month - 1) % MonthsInQuarter;
        var thisQuarter = Month.Of(date).AddMonths(-monthsIntoQuarter);
        return new Period(thisQuarter.AddMonths(-MonthsInQuarter), thisQuarter.AddDays(-1));
    }
}
