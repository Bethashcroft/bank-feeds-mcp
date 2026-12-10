namespace BankFeeds.Core.Definitions;

public sealed record Definition(string Term, string Meaning);

public static class Glossary
{
    public static IReadOnlyList<Definition> All { get; } =
    [
        new("income", "Money received from outside the business. It is cash received, including VAT, so it is not the same as sales or profit."),
        new("spending", "Money paid to anyone outside the business. It is cash paid, including VAT, and is shown as a positive figure."),
        new("internal transfer", $"""
            Money moved between the business's own accounts. It is neither income nor spending. Both sides must be described as a transfer,
            be for the same amount in the same currency, and be at most {TransferPairs.MostDaysApart} days apart. If only one side is found,
            it counts as income or spending, with a warning. Foreign money moved this way keeps the value in pounds it left with.
            """.ReplaceLineEndings(" ")),
        new("cash", "The opening balance of every account plus every transaction since. Money on its way between two of the business's accounts still counts."),
        new("month-end", "The last calendar day of the month, in UK time."),
        new("currency", $"Every total is in {Currency.Reporting}. Other currencies are converted at the exchange rate for the month of the transaction, rounded to the penny, and are not revalued later."),
        new("this month and last quarter", "Both are counted from the date of the latest transaction loaded, not from today. This month is the calendar month that date falls in. Last quarter is the calendar quarter before the one it falls in."),
        new("held-back row", "A line in a statement that could not be used, such as one with an impossible date. It is kept with a reason and is not in any figure."),
        new("duplicate", "A transaction that was already loaded from another file. It is counted once."),
        new("customer or supplier name", "The description on the statement without the type of payment or the invoice, batch or reference number, so that one customer is not counted as several."),
        new("cash falling", $"Cash has dropped by {SignalLimits.CashFallPercent}% or more over an unbroken run of months in which more was paid out than came in, or by any amount if there was no cash to begin with."),
        new("late payment", $"""
            A customer whose last {SignalLimits.RegularPayments} payments were each {SignalLimits.FewestDaysBetweenPayments} to {SignalLimits.MostDaysBetweenPayments} days apart
            has not paid again within {SignalLimits.MostDaysLate} days of the usual date. It is reported in the month it becomes late,
            and only if transactions are loaded for that account for the whole time.
            """.ReplaceLineEndings(" ")),
        new("new large supplier", $"""
            A supplier paid for the first time, with payments that month worth at least {SignalLimits.LargeSupplierPercent}% of average monthly spending
            over the {SignalLimits.MonthsOfHistory} months before. Anyone who has paid the business before is not new, so a refund to a customer does not count. It is not judged without {SignalLimits.MonthsOfHistory} full months of history.
            """.ReplaceLineEndings(" ")),
    ];
}
