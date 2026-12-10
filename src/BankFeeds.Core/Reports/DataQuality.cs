namespace BankFeeds.Core.Reports;

public sealed record UnreadableFile(string File, string Reason);

public sealed record HeldBackRow(string File, long LineNumber, DateOnly? Date, string Reason, string RawLine);

public sealed record DataQuality(
    int FilesLoaded,
    int RowsRead,
    int RowsLoaded,
    int RowsDuplicate,
    int RowsHeldBack,
    IReadOnlyList<UnreadableFile> UnreadableFiles,
    IReadOnlyList<HeldBackRow> HeldBackRows);
