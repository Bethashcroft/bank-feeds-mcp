using BankFeeds.Core.Statements;
using CsvHelper;

namespace BankFeeds.Core.Accounts;

public static class AccountsFile
{
    const string FileName = "accounts.csv";
    static readonly string[] Header = ["id", "bank"];

    public static IReadOnlyList<Account> Load(string folder)
    {
        var path = Path.Combine(folder, FileName);
        if (!File.Exists(path))
            throw new SetupException($"There is no {FileName} in {folder}.");
        return Read(File.ReadAllText(path));
    }

    public static IReadOnlyList<Account> Read(string csv)
    {
        using var reader = CsvReader.FromText(csv, new CsvReaderOptions { Separator = ',', HasHeader = true, TrackLineNumbers = true });
        if (!reader.Headers.SequenceEqual(Header))
            throw new SetupException($"{FileName} should start with the header \"id,bank\".");
        var accounts = new List<Account>();
        while (reader.Read())
            accounts.Add(AccountOn(reader));
        return EachListedOnce(accounts);
    }

    static Account AccountOn(CsvReader row)
    {
        if (row.FieldCount != Header.Length)
            throw new SetupException($"{FileName} line {row.LineNumber} should have {Header.Length} fields, not {row.FieldCount}.");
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
