using BankFeeds.Core.Accounts;

namespace BankFeeds.Core.Statements;

public sealed record Statement(StatementFormat? Format, IReadOnlyList<BankTransaction> Transactions, IReadOnlyList<QuarantinedRow> Quarantined, string? Rejection)
{
    public int RowsRead => Transactions.Count + Quarantined.Count;

    public static Statement Rejected(string reason) => new(null, [], [], reason);

    public Statement ForAccount(Account account) =>
        Format is not null && Format.Bank != account.Bank
            ? new(Format, [], [], $"This is a {Format.Bank} statement, but {account.Id} is a {account.Bank} account.")
            : this;

    internal static Statement From(StatementFormat format, IReadOnlyList<RowResult> rows) => new(
        format,
        [.. rows.Select(row => row.Transaction).OfType<BankTransaction>()],
        [.. rows.Select(row => row.Quarantined).OfType<QuarantinedRow>()],
        null);
}
