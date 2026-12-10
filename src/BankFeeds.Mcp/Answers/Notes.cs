using System.Globalization;
using BankFeeds.Core.Definitions;
using ModelContextProtocol;

namespace BankFeeds.Mcp.Answers;

static class Notes
{
    public static McpException NothingThen(DateOnly firstMonth, DateOnly lastMonth) =>
        new($"There are no figures for those months. They run from {Name(firstMonth)} to {Name(lastMonth)}.");

    public static IEnumerable<string> NotLoaded(MonthRange asked, DateOnly firstMonth, DateOnly lastMonth)
    {
        if (asked.From < firstMonth)
            yield return $"There are no figures before {Name(firstMonth)}.";
        if (asked.To > lastMonth)
            yield return $"There are no figures after {Name(lastMonth)}.";
    }

    public static IEnumerable<string> NotFinished(DateOnly month, DateOnly? latestDate)
    {
        if (latestDate < Month.EndOf(month))
            yield return string.Create(CultureInfo.InvariantCulture, $"The latest transaction loaded is dated {latestDate:dd MMM yyyy}, so {Name(month)} may not be complete.");
    }

    public static string Name(DateOnly month) => month.ToString("MMMM yyyy", CultureInfo.InvariantCulture);
}
