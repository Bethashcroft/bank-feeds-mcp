using System.Globalization;

namespace BankFeeds.Core.Statements;

public static class Amount
{
    public static decimal Parse(string text)
    {
        var amount = decimal.Parse(text, NumberStyles.Number, CultureInfo.InvariantCulture);
        return amount == decimal.Round(amount, 2)
            ? amount
            : throw new FormatException($"Amount {text} has a fraction of a penny.");
    }
}
