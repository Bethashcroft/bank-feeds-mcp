using System.Text;
using BankFeeds.Core.Cleaning;
using CsvHelper;

namespace BankFeeds.Core.Statements;

public delegate BankTransaction TransactionFromRow(CsvReader row, RowCheck check);

public static class CsvStatement
{
    public static Statement Read(string csv, string bank, IReadOnlyList<string> header, TransactionFromRow toTransaction)
    {
        var brokenLines = new HashSet<long>();
        using var reader = CsvReader.FromText(csv, OptionsNoting(brokenLines));
        var headerProblem = HeaderProblem(reader.Headers, bank, header);
        if (headerProblem is not null)
            return Statement.Rejected(headerProblem);
        var rows = new List<RowResult>();
        while (reader.Read())
            rows.Add(ReadRow(reader, header.Count, brokenLines, toTransaction));
        return Statement.From(rows);
    }

    static RowResult ReadRow(CsvReader row, int columns, HashSet<long> brokenLines, TransactionFromRow toTransaction)
    {
        var rawLine = Encoding.UTF8.GetString(row.RawRecord);
        if (brokenLines.Contains(row.LineNumber))
            return RowResult.Bad(row.LineNumber, rawLine, "The row has broken quotes.");
        if (row.FieldCount != columns)
            return RowResult.Bad(row.LineNumber, rawLine, $"The row has {row.FieldCount} fields but the header has {columns}.");
        var check = new RowCheck();
        var transaction = toTransaction(row, check);
        return check.Passed ? RowResult.Good(transaction) : RowResult.Bad(row.LineNumber, rawLine, check.Problems);
    }

    static string? HeaderProblem(IEnumerable<string> actual, string bank, IReadOnlyList<string> expected)
    {
        if (!actual.Any())
            return "The file has no header.";
        return actual.SequenceEqual(expected) ? null : $"The header columns {Quoted(actual)} are not {bank}'s {Quoted(expected)}.";
    }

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
