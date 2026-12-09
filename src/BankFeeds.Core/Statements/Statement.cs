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

    public static Statement Rejected(string reason) => new(null, [], reason);

    public Statement ForAccount(Account account) =>
        Format is not null && Format.Bank != account.Bank
            ? new(Format, [], $"This is a {Format.Bank} statement, but {account.Id} is a {account.Bank} account.")
            : this;

    public Statement InPounds(ExchangeRates rates) => new(Format, [.. rows.Select(row => InPounds(row, rates))], Rejection);

    internal static Statement From(StatementFormat format, IReadOnlyList<RowResult> rows) => new(format, rows, null);

    static RowResult InPounds(RowResult row, ExchangeRates rates)
    {
        if (row.Transaction is not { } transaction)
            return row;
        return Currency.ToGbp(transaction, rates) is { } gbp
            ? RowResult.Good(transaction with { AmountGbp = gbp }, row.RawLine)
            : RowResult.Bad(transaction.LineNumber, row.RawLine, $"There is no {transaction.Currency} rate for {MonthOf(transaction)}.");
    }

    static string MonthOf(BankTransaction row) =>
        Currency.MonthOf(row.BookedOn).ToString("yyyy-MM", CultureInfo.InvariantCulture);
}
