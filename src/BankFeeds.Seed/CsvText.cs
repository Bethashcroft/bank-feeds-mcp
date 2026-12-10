namespace BankFeeds.Seed;

static class CsvText
{
    static readonly char[] NeedsQuotes = [',', '"', '\r', '\n'];

    public static string Line(params IEnumerable<string> fields) => string.Join(',', fields.Select(Quoted));

    public static string File(IEnumerable<string> lines) => string.Concat(lines.Select(line => line + "\n"));

    static string Quoted(string field) =>
        field.IndexOfAny(NeedsQuotes) < 0 ? field : $"\"{field.Replace("\"", "\"\"")}\"";
}
