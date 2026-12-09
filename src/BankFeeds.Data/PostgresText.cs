namespace BankFeeds.Data;

static class PostgresText
{
    public static string WithoutNul(string text) => text.Replace("\0", "\\0");
}
