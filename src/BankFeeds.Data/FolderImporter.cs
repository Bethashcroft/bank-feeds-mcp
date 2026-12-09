using BankFeeds.Core.Statements;
using Npgsql;

namespace BankFeeds.Data;

public static class FolderImporter
{
    static readonly EnumerationOptions EveryCsvFile = new()
    {
        MatchCasing = MatchCasing.CaseInsensitive,
        AttributesToSkip = 0,
        IgnoreInaccessible = false,
    };

    public static async Task<IReadOnlyList<ImportRecord>> Import(NpgsqlDataSource db, string folder)
    {
        var records = new List<ImportRecord>();
        foreach (var accountFolder in Sorted(Directory.GetDirectories(folder)))
            foreach (var path in Sorted(Directory.GetFiles(accountFolder, "*.csv", EveryCsvFile)))
                records.Add(await StatementImporter.Import(db, Path.GetFileName(accountFolder), StatementFile.Load(path)));
        return records;
    }

    static IEnumerable<string> Sorted(string[] paths) => paths.Order(StringComparer.Ordinal);
}
