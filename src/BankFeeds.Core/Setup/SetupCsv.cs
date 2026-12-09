using CsvHelper;

namespace BankFeeds.Core.Setup;

static class SetupCsv
{
    public static string Load(string folder, string fileName)
    {
        var path = Path.Combine(folder, fileName);
        if (!File.Exists(path))
            throw new SetupException($"There is no {fileName} in {folder}.");
        return File.ReadAllText(path);
    }

    public static List<T> Read<T>(string csv, string fileName, string[] header, Func<CsvReader, T> toItem)
    {
        using var reader = CsvReader.FromText(csv, new CsvReaderOptions { Separator = ',', HasHeader = true, TrackLineNumbers = true });
        if (!reader.Headers.SequenceEqual(header))
            throw new SetupException($"{fileName} should start with the header \"{string.Join(',', header)}\".");
        var items = new List<T>();
        while (reader.Read())
            items.Add(ItemOn(reader, fileName, header, toItem));
        return items;
    }

    static T ItemOn<T>(CsvReader row, string fileName, string[] header, Func<CsvReader, T> toItem)
    {
        if (row.FieldCount != header.Length)
            throw new SetupException($"{fileName} line {row.LineNumber} should have {header.Length} fields, not {row.FieldCount}.");
        return toItem(row);
    }
}
