namespace BankFeeds.Core.Reports;

public sealed record CashFlowMonth(DateOnly Month, decimal Opening, decimal Income, decimal Spending, IReadOnlyList<string> Warnings)
{
    public bool CarriesEarlierGaps { get; init; }

    public decimal Net => Income - Spending;

    public decimal Closing => Opening + Net;
}
