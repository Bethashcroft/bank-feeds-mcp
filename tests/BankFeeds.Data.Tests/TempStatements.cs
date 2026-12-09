namespace BankFeeds.Data.Tests;

sealed class TempStatements : IDisposable
{
    readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("bankfeeds-");

    public string Folder => folder.FullName;

    public string Add(string account, string fileName, byte[] bytes)
    {
        var path = Path.Combine(folder.CreateSubdirectory(account).FullName, fileName);
        File.WriteAllBytes(path, bytes);
        return path;
    }

    public string AddFixture(string account, string fixtureName, string fileName) =>
        Add(account, fileName, File.ReadAllBytes(Path.Combine(FixturePaths.Statements, account, fixtureName)));

    public void Dispose() => folder.Delete(recursive: true);
}
