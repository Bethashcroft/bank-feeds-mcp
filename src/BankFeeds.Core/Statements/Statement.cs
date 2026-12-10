using System.Globalization;
using BankFeeds.Core.Accounts;
using BankFeeds.Core.Definitions;
using BankFeeds.Core.Rates;

namespace BankFeeds.Core.Statements;

public sealed class Statement
{
    readonly IReadOnlyList<RowResult> rows;

    Statement(StatementFormat? format, IReadOnlyList<RowResult> rows, string? rejection)
    {
        Format = format;
        Rejection = rejection;
        this.rows = rows;
        Transactions = [.. rows.Select(row => row.Transaction).OfType<BankTransaction>()];
        Quarantined = [.. rows.Select(row => row.Quarantined).OfType<QuarantinedRow>()];
    }

    public StatementFormat? Format { get; }

    public IReadOnlyList<BankTransaction> Transactions { get; }

    public IReadOnlyList<QuarantinedRow> Quarantined { get; }

    public string? Rejection { get; }

    public int RowsRead => rows.Count;

    public DateOnly? FirstDay => Days.Min();

    public DateOnly? LastDay => Days.Max();

    IEnumerable<DateOnly?> Days => rows.Select(row => row.Transaction?.BookedOn ?? row.Quarantined?.BookedOn);

    public static Statement Rejected(string reason) => new(null, [], reason);

    public Statement ForAccount(Account account) =>
        Format is not null && Format.Bank != account.Bank
            ? new(Format, [], $"This is a {Format.Bank} statement, but {account.Id} is a {account.Bank} account.")
            : this;

    public Statement Since(DateOnly openingDate) => new(Format, [.. rows.Select(row => Since(row, openingDate))], Rejection);

    public Statement InPounds(ExchangeRates rates) => new(Format, [.. rows.Select(row => InPounds(row, rates))], Rejection);

    internal static Statement From(StatementFormat format, IReadOnlyList<RowResult> rows) => new(format, rows, null);

    static RowResult Since(RowResult row, DateOnly openingDate) =>
        row.Transaction is { } transaction && transaction.BookedOn < openingDate
            ? RowResult.Bad(transaction.LineNumber, row.RawLine, $"The row is from {Day(transaction.BookedOn)}, before the opening balance on {Day(openingDate)}.", transaction.BookedOn)
            : row;

    static RowResult InPounds(RowResult row, ExchangeRates rates)
    {
        if (row.Transaction is not { } transaction)
            return row;
        return Currency.ToGbp(transaction, rates) is { } gbp
            ? RowResult.Good(transaction with { AmountGbp = gbp }, row.RawLine)
            : RowResult.Bad(transaction.LineNumber, row.RawLine, $"There is no {transaction.Currency} rate for {MonthOf(transaction)}.", transaction.BookedOn);
    }

    static string Day(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    static string MonthOf(BankTransaction row) =>
        Month.Of(row.BookedOn).ToString("yyyy-MM", CultureInfo.InvariantCulture);
}
