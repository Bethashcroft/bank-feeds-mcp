using System.Text;
using BankFeeds.Core.Cleaning;
using CsvHelper;

namespace BankFeeds.Core.Statements;

public static class CsvStatement
{
    public static Statement Read(string csv)
    {
        var brokenLines = new HashSet<long>();
        using var reader = CsvReader.FromText(csv, OptionsNoting(brokenLines));
        if (!reader.Headers.Any())
            return Statement.Rejected("The file has no header.");
        var format = FormatFinder.ForHeader(reader.Headers);
        return format is null
            ? Statement.Rejected($"The header columns {Quoted(reader.Headers)} don't match any bank format we know.")
            : Statement.From(format, ReadRows(reader, format, brokenLines));
    }

    static List<RowResult> ReadRows(CsvReader reader, StatementFormat format, HashSet<long> brokenLines)
    {
        var rows = new List<RowResult>();
        while (reader.Read())
            rows.Add(ReadRow(reader, format, brokenLines));
        return rows;
    }

    static RowResult ReadRow(CsvReader row, StatementFormat format, HashSet<long> brokenLines)
    {
        var rawLine = Encoding.UTF8.GetString(row.RawRecord);
        if (brokenLines.Contains(row.LineNumber))
            return RowResult.Bad(row.LineNumber, rawLine, "The row has broken quotes.");
        if (row.FieldCount != format.Header.Count)
            return RowResult.Bad(row.LineNumber, rawLine, $"The row has {row.FieldCount} fields but the header has {format.Header.Count}.");
        var check = new RowCheck();
        var transaction = format.ToTransaction(row, check);
        return check.Passed ? RowResult.Good(transaction, rawLine) : RowResult.Bad(row.LineNumber, rawLine, check.Problems, DayOf(transaction));
    }

    static DateOnly? DayOf(BankTransaction transaction) => transaction.BookedOn == default ? null : transaction.BookedOn;

    static string Quoted(IEnumerable<string> names) => string.Join(", ", names.Select(name => $"\"{name}\""));

    static CsvReaderOptions OptionsNoting(HashSet<long> brokenLines) => new()
    {
        Separator = ',',
        HasHeader = true,
        TrackLineNumbers = true,
        AllowLineBreaksInQuotes = false,
        OnMalformedRecord = malformed => brokenLines.Add(malformed.LineNumber),
    };
}
