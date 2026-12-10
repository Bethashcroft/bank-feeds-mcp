namespace BankFeeds.Core.Accounts;

public sealed record Account(string Id, string Bank, decimal OpeningBalance, DateOnly OpeningDate);
