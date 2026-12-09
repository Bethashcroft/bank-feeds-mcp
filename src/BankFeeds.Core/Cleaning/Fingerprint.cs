using System.Globalization;
using BankFeeds.Core.Statements;

namespace BankFeeds.Core.Cleaning;

public static class Fingerprint
{
    public static IReadOnlyList<string> ForEach(IReadOnlyList<BankTransaction> rows)
    {
        var timesSeen = new Dictionary<string, int>();
        return [.. rows.Select(row => Numbered(Key(row), timesSeen))];
    }

    static string Key(BankTransaction row)
    {
        var key = string.Join('|',
            row.BookedOn.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            row.Amount.ToString("0.00", CultureInfo.InvariantCulture),
            row.Currency,
            Tidied(row.Description));
        return row.BookedAt is { } time ? $"{key}|{UtcText(time)}" : key;
    }

    static string UtcText(DateTimeOffset time) =>
        time.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);

    static string Numbered(string key, Dictionary<string, int> timesSeen)
    {
        timesSeen[key] = timesSeen.GetValueOrDefault(key) + 1;
        return $"{key}|{timesSeen[key]}";
    }

    static string Tidied(string description) =>
        string.Join(' ', description.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).ToUpperInvariant();
}
