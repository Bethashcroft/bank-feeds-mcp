namespace BankFeeds.Data;

sealed record Migration(string Name, string Sql)
{
    const string Prefix = "migrations/";

    public static IEnumerable<Migration> All() =>
        typeof(Migration).Assembly.GetManifestResourceNames()
            .Where(name => name.StartsWith(Prefix, StringComparison.Ordinal))
            .Order(StringComparer.Ordinal)
            .Select(name => new Migration(name[Prefix.Length..], ReadResource(name)));

    static string ReadResource(string name)
    {
        using var stream = typeof(Migration).Assembly.GetManifestResourceStream(name)!;
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
