using System.Globalization;
using BankFeeds.Core.Definitions;
using BankFeeds.Core.Reports;

namespace BankFeeds.Core.Signals;

static class CashFalling
{
    public static IEnumerable<Signal> In(DateOnly month, IReadOnlyList<CashFlowMonth> months)
    {
        List<CashFlowMonth> falling = [.. months.Where(each => each.Month <= month).Reverse().TakeWhile(each => each.Net < 0)];
        if (falling.Count == 0)
            yield break;
        var (from, to) = (falling[^1].Opening, falling[0].Closing);
        var fall = from - to;
        if (from <= 0 || fall * 100 >= from * SignalLimits.CashFallPercent)
            yield return new Signal(SignalKind.CashFalling, $"{HowLong(falling.Count, month)}, from {Money.InPounds(from)} to {Money.InPounds(to)} on {Day(Month.EndOf(month))}{Share(fall, from)}.", fall);
    }

    static string HowLong(int months, DateOnly month) => months == 1
        ? string.Create(CultureInfo.InvariantCulture, $"Cash fell in {month:MMMM yyyy}")
        : $"Cash has fallen {months} months in a row";

    static string Day(DateOnly day) => day.ToString("dd MMM yyyy", CultureInfo.InvariantCulture);

    static string Share(decimal fall, decimal from) =>
        from > 0 ? string.Create(CultureInfo.InvariantCulture, $", a drop of {fall / from * 100:0}%") : "";
}
