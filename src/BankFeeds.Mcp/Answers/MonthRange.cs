using System.Globalization;
using BankFeeds.Core.Definitions;
using ModelContextProtocol;

namespace BankFeeds.Mcp.Answers;

public sealed record MonthRange(DateOnly? From, DateOnly? To)
{
    const string Shape = "yyyy-MM";

    public static MonthRange Parse(string? from, string? to)
    {
        var range = new MonthRange(ReadMonth("from", from), ReadMonth("to", to));
        return range.From > range.To ? throw new McpException($"from ({from}) is after to ({to}).") : range;
    }

    public bool Includes(DateOnly month) => !(month < From) && !(month > To);

    public Period? Within(DateOnly firstMonth, DateOnly lastMonth) =>
        From > lastMonth || To < firstMonth
            ? null
            : new Period(From > firstMonth ? From.Value : firstMonth, Month.EndOf(To < lastMonth ? To.Value : lastMonth));

    public static DateOnly? ReadMonth(string name, string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return null;
        return DateOnly.TryParseExact(text, Shape, CultureInfo.InvariantCulture, DateTimeStyles.None, out var month)
            ? month
            : throw new McpException($"{name} should be a month such as 2026-07, not \"{text}\".");
    }
}
