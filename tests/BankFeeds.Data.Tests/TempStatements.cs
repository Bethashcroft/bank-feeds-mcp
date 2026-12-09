namespace BankFeeds.Data.Tests;

sealed class TempStatements : IDisposable
{
    readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("bankfeeds-");

    public TempStatements()
    {
        File.Copy(Path.Combine(FixturePaths.Statements, "accounts.csv"), AccountsPath);
        File.Copy(Path.Combine(FixturePaths.Statements, "exchange_rates.csv"), ExchangeRatesPath);
    }

    public string Folder => folder.FullName;

    public string AccountsPath => Path.Combine(Folder, "accounts.csv");

    public string ExchangeRatesPath => Path.Combine(Folder, "exchange_rates.csv");

    public string Add(string account, string fileName, byte[] bytes)
    {
        var path = Path.Combine(folder.CreateSubdirectory(account).FullName, fileName);
        File.WriteAllBytes(path, bytes);
        return path;
    }

    public string AddFixture(string account, string fixtureName, string fileName) =>
        AddFixtureFrom(account, fixtureName, account, fileName);

    public string AddFixtureFrom(string fixtureAccount, string fixtureName, string account, string fileName) =>
        Add(account, fileName, File.ReadAllBytes(Path.Combine(FixturePaths.Statements, fixtureAccount, fixtureName)));

    public void Dispose() => folder.Delete(recursive: true);
}
