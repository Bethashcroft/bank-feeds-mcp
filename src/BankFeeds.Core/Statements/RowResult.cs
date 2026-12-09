namespace BankFeeds.Core.Statements;

sealed record RowResult(BankTransaction? Transaction, QuarantinedRow? Quarantined)
{
    public static RowResult Good(BankTransaction transaction) => new(transaction, null);

    public static RowResult Bad(long lineNumber, string rawLine, string reason) =>
        new(null, new QuarantinedRow(lineNumber, rawLine, reason));
}
