using System.Text;

namespace BankFeeds.Seed;

public static class Seeder
{
    static readonly UTF8Encoding WithoutByteOrderMark = new(encoderShouldEmitUTF8Identifier: false);

    public static void Write(string folder)
    {
        foreach (var file in Files(Hollowmere.Year()))
        {
            var path = Path.Combine(folder, file.Path);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, file.Text, WithoutByteOrderMark);
        }
    }

    static IEnumerable<SeedFile> Files(Ledger ledger) =>
    [
        SetupFiles.Accounts(),
        SetupFiles.ExchangeRates(),
        .. LarkspurFiles.From(ledger.For(Ledger.LarkspurCurrent)),
        .. CopperbeechFiles.From(ledger.For(Ledger.CopperbeechSuppliers)),
        .. HarbourlineFiles.From(ledger.For(Ledger.HarbourlineTakings)),
    ];
}
