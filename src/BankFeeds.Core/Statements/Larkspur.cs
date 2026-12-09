using System.Globalization;
using CsvHelper;

namespace BankFeeds.Core.Statements;

public static class Larkspur
{
    static readonly CsvReaderOptions Options = new()
    {
        Separator = ',',
        HasHeader = true,
        TrackLineNumbers = true,
    };

    public static IReadOnlyList<BankTransaction> Read(string csv)
    {
        using var reader = CsvReader.FromText(csv, Options);
        var rows = new List<BankTransaction>();
        while (reader.Read())
            rows.Add(ToTransaction(reader));
        return rows;
    }

    static BankTransaction ToTransaction(CsvReader row) => new(
        row.LineNumber,
        DateOnly.ParseExact(row.GetString("Date"), "dd/MM/yyyy", CultureInfo.InvariantCulture),
        Amount.Parse(row.GetString("Amount")),
        "GBP",
        row.GetString("Description"));
}
