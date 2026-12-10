using BankFeeds.Core.Accounts;
using BankFeeds.Core.Definitions;
using BankFeeds.Core.Reports;
using BankFeeds.Core.Signals;

namespace BankFeeds.Core.Tests.Signals;

static class SignalLedger
{
    public static Account Account(string id, decimal opening = 10_000m) => new(id, "Larkspur Bank", opening, new DateOnly(2026, 1, 1));

    public static Booking Paid(string day, decimal amount, string description, string account = "current") =>
        new(account, DateOnly.Parse(day), amount, "GBP", amount, description);

    public static IReadOnlyList<Signal> SignalsIn(string month, IEnumerable<Booking> bookings, params Account[] accounts) =>
        SignalsIn(month, bookings, [], accounts);

    public static IReadOnlyList<Signal> SignalsIn(string month, IEnumerable<Booking> bookings, IReadOnlyList<DataGap> gaps, params Account[] accounts) =>
        MonthlySignals.For(new Ledger(accounts.Length == 0 ? [Account("current")] : accounts, [.. bookings], gaps), DateOnly.Parse($"{month}-01"));
}
