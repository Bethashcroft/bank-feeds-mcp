namespace BankFeeds.Core.Definitions;

public static class SignalLimits
{
    public const int CashFallPercent = 15;

    public const int RegularPayments = 4;
    public const int FewestDaysBetweenPayments = 25;
    public const int MostDaysBetweenPayments = 35;
    public const int MostDaysLate = 5;

    public const int MonthsOfHistory = 3;
    public const int LargeSupplierPercent = 10;
}
