using System.Globalization;

namespace BankFeeds.Core.Definitions;

public static class Money
{
    public static decimal ToPenny(decimal amount) => Math.Round(amount, 2, MidpointRounding.AwayFromZero);

    public static string InPounds(decimal amount) => amount.ToString("£#,##0.00;-£#,##0.00", CultureInfo.InvariantCulture);
}
