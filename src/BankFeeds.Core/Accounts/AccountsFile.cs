using System.Globalization;
using System.Text.RegularExpressions;
using BankFeeds.Core.Setup;
using BankFeeds.Core.Statements;
using CsvHelper;

namespace BankFeeds.Core.Accounts;

public static partial class AccountsFile
{
    const string FileName = "accounts.csv";
    static readonly string[] Header = ["id", "bank", "opening_balance", "opening_date"];

    public static IReadOnlyList<Account> Load(string folder) => Read(SetupCsv.Load(folder, FileName));

    public static IReadOnlyList<Account> Read(string csv) => EachListedOnce(SetupCsv.Read(csv, FileName, Header, AccountOn));

    static Account AccountOn(CsvReader row)
    {
        var id = row.GetString("id");
        var bank = row.GetString("bank");
        if (string.IsNullOrWhiteSpace(id))
            throw new SetupException($"{FileName} line {row.LineNumber} has no account id.");
        if (!FormatFinder.IsKnownBank(bank))
            throw Problem(row.LineNumber, $"\"{bank}\" is not a bank we know.");
        return new Account(id, bank, BalanceOn(row.GetString("opening_balance"), row.LineNumber), DateOn(row.GetString("opening_date"), row.LineNumber));
    }

    static decimal BalanceOn(string text, long line) =>
        PoundsAndPence().IsMatch(text)
            ? decimal.Parse(text, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture)
            : throw Problem(line, $"opening_balance \"{text}\" should be pounds and pence, such as 1500.00.");

    static DateOnly DateOn(string text, long line) =>
        DateOnly.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date
            : throw Problem(line, $"opening_date \"{text}\" is not a real date in the form yyyy-MM-dd.");

    static List<Account> EachListedOnce(List<Account> accounts)
    {
        var repeated = accounts.GroupBy(account => account.Id).FirstOrDefault(group => group.Count() > 1);
        return repeated is null ? accounts : throw new SetupException($"{FileName} lists {repeated.Key} more than once.");
    }

    static SetupException Problem(long line, string problem) => new($"{FileName} line {line}: {problem}");

    [GeneratedRegex(@"^-?[0-9]{1,15}(\.[0-9]{1,2})?\z")]
    private static partial Regex PoundsAndPence();
}
