using System.Globalization;
using System.Text.RegularExpressions;

namespace BankFeeds.Core.Cleaning;

public sealed partial class RowCheck
{
    const decimal TooLarge = 10_000_000_000_000_000m;
    const int LongestText = 500;

    readonly List<string> problems = [];

    public bool Passed => problems.Count == 0;

    public string Problems => string.Join(" ", problems);

    public DateOnly Date(string column, string text, string pattern) =>
        DateOnly.TryParseExact(text, pattern, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date
            : Fail<DateOnly>($"{column} \"{text}\" is not a real date in the form {pattern}.");

    public decimal Amount(string column, string text)
    {
        var shape = NumberShape().Match(text);
        if (!shape.Success || !decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out var amount))
            return Fail<decimal>($"{column} \"{text}\" is not a number.");
        if (shape.Groups["decimals"].Value.TrimEnd('0').Length > 2)
            return Fail<decimal>($"{column} \"{text}\" has a fraction of a penny.");
        return Math.Abs(amount) < TooLarge ? amount : Fail<decimal>($"{column} \"{text}\" is too large.");
    }

    public string Text(string column, string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return Fail<string>($"{column} is empty.");
        if (text.Length > LongestText)
            return Fail<string>($"{column} is longer than {LongestText} characters.");
        return text.Contains('\0') ? Fail<string>($"{column} contains a NUL character.") : text;
    }

    [GeneratedRegex(@"^\s*[-+]?([0-9]{1,3}(,[0-9]{3})+|[0-9]+)(\.(?<decimals>[0-9]+))?\s*$")]
    private static partial Regex NumberShape();

    T Fail<T>(string problem)
    {
        problems.Add(problem);
        return default!;
    }
}
