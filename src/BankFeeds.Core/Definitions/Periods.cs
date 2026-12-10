namespace BankFeeds.Core.Definitions;

public sealed record Period(DateOnly From, DateOnly To)
{
    public bool Includes(DateOnly day) => day >= From && day <= To;
}

public sealed record Periods(DateOnly LatestDate, Period ThisMonth, Period LastQuarter)
{
    const int MonthsInQuarter = 3;

    public static Periods AsOf(DateOnly latestDate) =>
        new(latestDate, Month.Whole(latestDate), QuarterBefore(latestDate));

    static Period QuarterBefore(DateOnly date)
    {
        var monthsIntoQuarter = (date.Month - 1) % MonthsInQuarter;
        var thisQuarter = Month.Of(date).AddMonths(-monthsIntoQuarter);
        return new Period(thisQuarter.AddMonths(-MonthsInQuarter), thisQuarter.AddDays(-1));
    }
}
