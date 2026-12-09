using System.Globalization;
using System.Text.RegularExpressions;

namespace BankFeeds.Core.Cleaning;

public sealed partial class RowCheck
{
    const int LongestText = 500;
    const string UtcPattern = "yyyy-MM-dd'T'HH:mm:ss'Z'";

    readonly List<string> problems = [];

    public bool Passed => problems.Count == 0;

    public string Problems => string.Join(" ", problems);

    public DateOnly Date(string column, string text, string pattern) =>
        DateOnly.TryParseExact(text, pattern, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date
            : Fail<DateOnly>($"{column} \"{text}\" is not a real date in the form {pattern}.");

    public DateTimeOffset? UtcTime(string column, string text) =>
        DateTimeOffset.TryParseExact(text, UtcPattern, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var time)
            ? time
            : Fail<DateTimeOffset?>($"{column} \"{text}\" is not a UTC time in the form yyyy-MM-ddTHH:mm:ssZ.");

    public string Text(string column, string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return Fail<string>($"{column} is empty.");
        if (text.Length > LongestText)
            return Fail<string>($"{column} is longer than {LongestText} characters.");
        return text.Contains('\0') ? Fail<string>($"{column} contains a NUL character.") : text;
    }

    public string CurrencyCode(string column, string text) =>
        CurrencyShape().IsMatch(text) ? text : Fail<string>($"{column} \"{text}\" is not a three-letter currency code.");

    [GeneratedRegex(@"^[A-Z]{3}\z")]
    private static partial Regex CurrencyShape();

    T Fail<T>(string problem)
    {
        problems.Add(problem);
        return default!;
    }
}
