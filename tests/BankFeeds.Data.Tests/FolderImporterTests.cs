using BankFeeds.Core.Statements;

namespace BankFeeds.Data.Tests;

public class FolderImporterTests(PostgresServer server)
{
    [Fact]
    public async Task Loads_every_row_of_each_statement()
    {
        await using var db = await server.NewDatabase();

        await FolderImporter.Import(db, FixturePaths.Statements);

        Assert.Equal(
            [
                new BankTransaction(2, new DateOnly(2026, 4, 1), 2000.00m, "GBP", "TRANSFER FROM HARBOURLINE"),
                new BankTransaction(3, new DateOnly(2026, 4, 3), -4.20m, "GBP", "CARD PAYMENT TO BEAN THERE COFFEE"),
                new BankTransaction(4, new DateOnly(2026, 4, 5), 3800.00m, "GBP", "FASTER PAYMENT FROM OAKFIELD CAFES, INV 1042"),
            ],
            await TransactionStore.ForAccount(db, "larkspur-current"));
    }

    [Fact]
    public async Task Imports_a_statement_whatever_the_case_of_its_extension()
    {
        await using var db = await server.NewDatabase();
        var folder = Directory.CreateTempSubdirectory("bankfeeds-");
        try
        {
            var account = folder.CreateSubdirectory("larkspur-current");
            File.Copy(Path.Combine(FixturePaths.Statements, "larkspur-current", "2026-04.csv"), Path.Combine(account.FullName, "2026-04.CSV"));

            var records = await FolderImporter.Import(db, folder.FullName);

            Assert.Equal(["2026-04.CSV"], records.Select(record => record.FileName));
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    [Fact]
    public async Task Imports_a_statement_even_when_it_is_a_hidden_file()
    {
        await using var db = await server.NewDatabase();
        var folder = Directory.CreateTempSubdirectory("bankfeeds-");
        try
        {
            var account = folder.CreateSubdirectory("larkspur-current");
            var path = Path.Combine(account.FullName, "2026-04.csv");
            File.Copy(Path.Combine(FixturePaths.Statements, "larkspur-current", "2026-04.csv"), path);
            File.SetAttributes(path, FileAttributes.Hidden);

            var records = await FolderImporter.Import(db, folder.FullName);

            Assert.Equal(["2026-04.csv"], records.Select(record => record.FileName));
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    [Fact]
    public async Task Logs_each_file_it_imports()
    {
        await using var db = await server.NewDatabase();

        await FolderImporter.Import(db, FixturePaths.Statements);

        Assert.Equal(
            [new ImportRecord("larkspur-current", "2026-04.csv", "larkspur-v1", "loaded", 3, 3)],
            await ImportLog.All(db));
    }
}
