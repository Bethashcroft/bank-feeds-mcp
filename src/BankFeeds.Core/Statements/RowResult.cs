namespace BankFeeds.Core.Statements;

sealed record RowResult(BankTransaction? Transaction, QuarantinedRow? Quarantined, string RawLine)
{
    public static RowResult Good(BankTransaction transaction, string rawLine) => new(transaction, null, rawLine);

    public static RowResult Bad(long lineNumber, string rawLine, string reason) =>
        new(null, new QuarantinedRow(lineNumber, rawLine, reason), rawLine);
}
