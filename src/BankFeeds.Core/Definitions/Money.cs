namespace BankFeeds.Core.Definitions;

public static class Money
{
    public static decimal ToPenny(decimal amount) => Math.Round(amount, 2, MidpointRounding.AwayFromZero);
}
