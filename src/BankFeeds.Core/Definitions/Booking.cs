namespace BankFeeds.Core.Definitions;

public sealed record Booking(string AccountId, DateOnly BookedOn, decimal Amount, string Currency, decimal AmountGbp, string Description);
