using System.Text;
using BankFeeds.Seed;

namespace BankFeeds.Data.Tests;

sealed class SeedFolder : IDisposable
{
    readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("bankfeeds-seed-");

    public SeedFolder() => Seeder.Write(folder.FullName);

    public string Path => folder.FullName;

    public List<(string Name, string OneCharPerByte)> Files() =>
    [
        .. Directory.GetFiles(Path, "*", SearchOption.AllDirectories)
            .Order(StringComparer.Ordinal)
            .Select(file => (System.IO.Path.GetRelativePath(Path, file), Encoding.Latin1.GetString(File.ReadAllBytes(file)))),
    ];

    public void Dispose() => folder.Delete(recursive: true);
}
