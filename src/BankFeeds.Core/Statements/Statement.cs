namespace BankFeeds.Core.Statements;

public sealed record Statement(IReadOnlyList<BankTransaction> Transactions, IReadOnlyList<QuarantinedRow> Quarantined, string? Rejection)
{
    public int RowsRead => Transactions.Count + Quarantined.Count;

    public static Statement Rejected(string reason) => new([], [], reason);

    internal static Statement From(IReadOnlyList<RowResult> rows) => new(
        [.. rows.Select(row => row.Transaction).OfType<BankTransaction>()],
        [.. rows.Select(row => row.Quarantined).OfType<QuarantinedRow>()],
        null);
}
