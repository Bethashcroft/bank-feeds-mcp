namespace BankFeeds.Core.Statements;

public sealed record BankTransaction(long LineNumber, DateOnly BookedOn, decimal Amount, string Currency, string Description, DateTimeOffset? BookedAt = null)
{
    public decimal? AmountGbp { get; init; }
}
