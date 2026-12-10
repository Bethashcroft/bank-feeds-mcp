using System.Globalization;
using BankFeeds.Core.Definitions;
using BankFeeds.Core.Reports;

namespace BankFeeds.Core.Signals;

static class LatePayments
{
    public static IEnumerable<Signal> In(DateOnly month, Ledger ledger, IReadOnlyList<KnownBooking> known) =>
        known.Where(row => row.Kind == MoneyKind.Income && !row.IsOneSidedTransfer)
            .GroupBy(row => Counterparty.Of(row.Booking.Description), row => row.Booking)
            .OrderBy(customer => customer.Key, StringComparer.Ordinal)
            .SelectMany(customer => From(customer.Key, [.. customer.OrderBy(payment => payment.BookedOn)], month, ledger));

    static IEnumerable<Signal> From(string customer, IReadOnlyList<Booking> payments, DateOnly month, Ledger ledger)
    {
        for (var next = SignalLimits.RegularPayments; next <= payments.Count; next++)
        {
            List<Booking> recent = [.. payments.Skip(next - SignalLimits.RegularPayments).Take(SignalLimits.RegularPayments)];
            var due = UsualDateAfter(recent);
            var lateFrom = due.AddDays(SignalLimits.MostDaysLate + 1);
            DateOnly? arrived = next < payments.Count ? payments[next].BookedOn : null;
            if (Month.Of(lateFrom) == month && AreMonthly(recent) && !(arrived < lateFrom) && IsLoaded(new Period(recent[^1].BookedOn, lateFrom), recent[^1].AccountId, ledger))
                yield return Late(customer, recent, due, arrived, ledger);
        }
    }

    static DateOnly UsualDateAfter(IReadOnlyList<Booking> recent)
    {
        var usual = recent.Select((payment, position) => payment.BookedOn.AddMonths(recent.Count - position)).Order().ElementAt(recent.Count / 2);
        var monthAfterLast = recent[^1].BookedOn.AddMonths(1);
        return usual > monthAfterLast ? usual : monthAfterLast;
    }

    static bool AreMonthly(IReadOnlyList<Booking> payments) =>
        payments.Zip(payments.Skip(1), (earlier, later) => later.BookedOn.DayNumber - earlier.BookedOn.DayNumber)
            .All(days => days is >= SignalLimits.FewestDaysBetweenPayments and <= SignalLimits.MostDaysBetweenPayments);

    static bool IsLoaded(Period period, string accountId, Ledger ledger) =>
        ledger.Bookings.Any(booking => booking.AccountId == accountId && booking.BookedOn >= period.To)
        && !HasMissingMonth(period, accountId, ledger);

    static bool HasMissingMonth(Period period, string accountId, Ledger ledger) =>
        ledger.Missing.Any(missing => missing.AccountId == accountId && missing.Month <= period.To && Month.EndOf(missing.Month.Value) >= period.From);

    static Signal Late(string customer, IReadOnlyList<Booking> recent, DateOnly due, DateOnly? arrived, Ledger ledger)
    {
        var usual = Money.ToPenny(recent.Average(payment => payment.AmountGbp));
        var accountId = recent[^1].AccountId;
        var latest = ledger.Bookings.Where(booking => booking.AccountId == accountId).Max(booking => booking.BookedOn);
        var outcome = arrived is { } day
            ? string.Create(CultureInfo.InvariantCulture, $"arrived on {day:dd MMM yyyy}, {day.DayNumber - due.DayNumber} days late")
            : string.Create(CultureInfo.InvariantCulture, $"had not arrived by {latest:dd MMM yyyy}, the latest date loaded for that account");
        var summary = string.Create(CultureInfo.InvariantCulture,
            $"{customer} usually pays about {Money.InPounds(usual)} once a month. The payment due around {due:dd MMM yyyy} {outcome}.{CouldBeMissing(new Period(recent[^1].BookedOn, arrived ?? latest), accountId, ledger)}");
        return new Signal(SignalKind.LatePayment, summary, usual, customer);
    }

    static string CouldBeMissing(Period unpaid, string accountId, Ledger ledger) =>
        HasMissingMonth(unpaid, accountId, ledger) || ledger.Gaps.Any(gap => gap.IsIn(accountId) && gap.CouldBeIn(unpaid))
            ? " It could be in a statement or row that is not loaded. get_data_quality lists those."
            : "";
}
