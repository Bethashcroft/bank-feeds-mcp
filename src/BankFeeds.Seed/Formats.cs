using System.Globalization;

namespace BankFeeds.Seed;

static class Formats
{
    public static string Day(DateOnly day, string pattern) => day.ToString(pattern, CultureInfo.InvariantCulture);

    public static string Short(DateOnly day) => Day(day, "yyMMdd");

    public static string Utc(DateTimeOffset time) =>
        time.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);

    public static string Plain(decimal amount) => amount.ToString("0.00", CultureInfo.InvariantCulture);

    public static string WithCommas(decimal amount) => amount.ToString("#,##0.00", CultureInfo.InvariantCulture);

    public static string Pounds(decimal amount) => $"£{WithCommas(amount)}";
}
