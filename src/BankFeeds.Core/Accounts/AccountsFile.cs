using BankFeeds.Core.Setup;
using BankFeeds.Core.Statements;
using CsvHelper;

namespace BankFeeds.Core.Accounts;

public static class AccountsFile
{
    const string FileName = "accounts.csv";
    static readonly string[] Header = ["id", "bank"];

    public static IReadOnlyList<Account> Load(string folder) => Read(SetupCsv.Load(folder, FileName));

    public static IReadOnlyList<Account> Read(string csv) => EachListedOnce(SetupCsv.Read(csv, FileName, Header, AccountOn));

    static Account AccountOn(CsvReader row)
    {
        var id = row.GetString("id");
        var bank = row.GetString("bank");
        if (string.IsNullOrWhiteSpace(id))
            throw new SetupException($"{FileName} line {row.LineNumber} has no account id.");
        if (!FormatFinder.IsKnownBank(bank))
            throw new SetupException($"{FileName} line {row.LineNumber}: \"{bank}\" is not a bank we know.");
        return new Account(id, bank);
    }

    static List<Account> EachListedOnce(List<Account> accounts)
    {
        var repeated = accounts.GroupBy(account => account.Id).FirstOrDefault(group => group.Count() > 1);
        return repeated is null ? accounts : throw new SetupException($"{FileName} lists {repeated.Key} more than once.");
    }
}
