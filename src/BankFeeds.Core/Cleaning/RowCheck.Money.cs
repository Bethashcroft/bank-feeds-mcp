using System.Globalization;
using System.Text.RegularExpressions;

namespace BankFeeds.Core.Cleaning;

public sealed partial class RowCheck
{
    const decimal TooLarge = 10_000_000_000_000_000m;

    public decimal Amount(string column, string text) => Number(column, text, text);

    public decimal PoundsInOrOut(string inColumn, string inText, string outColumn, string outText)
    {
        var hasIn = !string.IsNullOrWhiteSpace(inText);
        var hasOut = !string.IsNullOrWhiteSpace(outText);
        if (hasIn && hasOut)
            return Fail<decimal>($"{inColumn} and {outColumn} are both filled.");
        if (!hasIn && !hasOut)
            return Fail<decimal>($"{inColumn} and {outColumn} are both empty.");
        return hasIn ? Unsigned(inColumn, inText, WithoutPoundSign(inText)) : -Unsigned(outColumn, outText, WithoutPoundSign(outText));
    }

    public decimal AmountInDirection(string amountColumn, string amountText, string directionColumn, string directionText)
    {
        var amount = Unsigned(amountColumn, amountText, amountText);
        return directionText switch
        {
            "in" => amount,
            "out" => -amount,
            _ => Fail<decimal>($"{directionColumn} \"{directionText}\" should be in or out."),
        };
    }

    decimal Unsigned(string column, string text, string digits)
    {
        var amount = Number(column, text, digits);
        return amount < 0 ? Fail<decimal>($"{column} \"{text}\" should not be negative.") : amount;
    }

    static string WithoutPoundSign(string text)
    {
        var trimmed = text.Trim();
        return trimmed.StartsWith('£') ? trimmed[1..] : trimmed;
    }

    decimal Number(string column, string text, string digits)
    {
        var shape = NumberShape().Match(digits);
        if (!shape.Success || !decimal.TryParse(digits, NumberStyles.Number, CultureInfo.InvariantCulture, out var amount))
            return Fail<decimal>($"{column} \"{text}\" is not a number.");
        if (shape.Groups["decimals"].Value.TrimEnd('0').Length > 2)
            return Fail<decimal>($"{column} \"{text}\" has a fraction of a penny.");
        return Math.Abs(amount) < TooLarge ? amount : Fail<decimal>($"{column} \"{text}\" is too large.");
    }

    [GeneratedRegex(@"^\s*[-+]?([0-9]{1,3}(,[0-9]{3})+|[0-9]+)(\.(?<decimals>[0-9]+))?\s*$")]
    private static partial Regex NumberShape();
}
