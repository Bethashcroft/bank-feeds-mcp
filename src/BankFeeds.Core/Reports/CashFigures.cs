namespace BankFeeds.Core.Reports;

public sealed record CashFigures(decimal Opening, decimal Income, decimal Spending)
{
    public decimal Net => Income - Spending;

    public decimal Closing => Opening + Net;

    public static CashFigures Over(IReadOnlyList<CashFlowMonth> months) =>
        new(months[0].Opening, months.Sum(month => month.Income), months.Sum(month => month.Spending));
}
