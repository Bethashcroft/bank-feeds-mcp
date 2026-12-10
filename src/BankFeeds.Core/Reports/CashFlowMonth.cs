namespace BankFeeds.Core.Reports;

public sealed record CashFlowMonth(DateOnly Month, decimal Opening, decimal Income, decimal Spending, IReadOnlyList<string> Warnings)
{
    public bool CarriesEarlierGaps { get; init; }

    public CashFigures Figures => new(Opening, Income, Spending);

    public decimal Net => Figures.Net;

    public decimal Closing => Figures.Closing;
}
