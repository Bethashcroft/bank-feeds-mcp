namespace BankFeeds.Data;

public sealed record ImportRecord(
    string AccountId,
    string FileName,
    string? Format,
    string Status,
    int RowsRead,
    int RowsLoaded,
    int RowsDuplicate,
    int RowsQuarantined,
    string? Reason);
