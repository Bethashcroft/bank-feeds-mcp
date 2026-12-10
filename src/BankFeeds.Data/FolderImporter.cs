using BankFeeds.Core.Accounts;
using BankFeeds.Core.Rates;
using BankFeeds.Core.Setup;
using BankFeeds.Core.Statements;
using Npgsql;

namespace BankFeeds.Data;

public static class FolderImporter
{
    static readonly EnumerationOptions EveryCsvFile = new()
    {
        MatchCasing = MatchCasing.CaseInsensitive,
        AttributesToSkip = 0,
        IgnoreInaccessible = false,
    };

    public static async Task<IReadOnlyList<ImportRecord>> Import(NpgsqlDataSource db, string folder)
    {
        var accounts = AccountsFile.Load(folder);
        var accountFolders = AccountFolders(folder, accounts);
        var rates = ExchangeRatesFile.Load(folder);
        await AccountStore.AddOrCheckAll(db, accounts);
        await ExchangeRateStore.AddOrCheckAll(db, rates);
        var records = new List<ImportRecord>();
        foreach (var (accountFolder, account) in accountFolders)
            foreach (var path in Sorted(Directory.GetFiles(accountFolder, "*.csv", EveryCsvFile)))
                records.Add(await StatementImporter.Import(db, account, StatementFile.Load(path), rates));
        return records;
    }

    static List<(string Folder, Account Account)> AccountFolders(string folder, IReadOnlyList<Account> accounts) =>
        [.. Sorted(Directory.GetDirectories(folder)).Select(path => (path, AccountFor(path, accounts)))];

    static Account AccountFor(string folder, IReadOnlyList<Account> accounts)
    {
        var id = Path.GetFileName(folder);
        return accounts.FirstOrDefault(account => account.Id == id)
            ?? throw new SetupException($"The folder {id} has no line in accounts.csv.");
    }

    static IEnumerable<string> Sorted(string[] paths) => paths.Order(StringComparer.Ordinal);
}
