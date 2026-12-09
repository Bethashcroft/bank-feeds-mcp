using System.Text;

namespace BankFeeds.Data.Tests;

public class DuplicateTests(PostgresServer server)
{
    const string Header = "Date,Description,Amount,Balance\n";
    const string Transfer = "01/04/2026,TRANSFER FROM HARBOURLINE,2000.00,2000.00\n";
    const string Coffee = "03/04/2026,CARD PAYMENT TO BEAN THERE COFFEE,-4.20,1995.80\n";
    const string Oakfield = "05/04/2026,FASTER PAYMENT FROM OAKFIELD CAFES,3800.00,5791.60\n";
    const string Flour = "08/04/2026,DIRECT DEBIT MILLSTONE FLOUR,-612.40,5179.20\n";

    [Fact]
    public async Task Skips_a_file_already_loaded_even_under_another_name()
    {
        await using var db = await server.NewDatabase();
        using var statements = new TempStatements();
        statements.AddFixture("larkspur-current", "2026-04.csv", "2026-04-a.csv");
        statements.AddFixture("larkspur-current", "2026-04.csv", "2026-04-b.csv");

        await FolderImporter.Import(db, statements.Folder);
        await FolderImporter.Import(db, statements.Folder);

        Assert.Equal(
            [
                new ImportRecord("larkspur-current", "2026-04-a.csv", "larkspur-v1", "loaded", 3, 3, 0, 0, null),
                Skipped("2026-04-b.csv", "2026-04-a.csv"),
                Skipped("2026-04-a.csv", "2026-04-a.csv"),
                Skipped("2026-04-b.csv", "2026-04-a.csv"),
            ],
            await ImportLog.All(db));
        Assert.Equal(3, (await TransactionStore.ForAccount(db, "larkspur-current")).Count);
    }

    [Fact]
    public async Task Loads_only_the_new_rows_of_a_statement_that_overlaps_an_earlier_one()
    {
        await using var db = await server.NewDatabase();
        using var statements = new TempStatements();
        statements.Add("larkspur-current", "2026-04-a.csv", Encoding.UTF8.GetBytes(Header + Transfer + Coffee + Coffee + Oakfield));
        statements.Add("larkspur-current", "2026-04-b.csv", Encoding.UTF8.GetBytes(Header + Coffee + Coffee + Oakfield + Flour));

        await FolderImporter.Import(db, statements.Folder);

        Assert.Equal(
            [
                new ImportRecord("larkspur-current", "2026-04-a.csv", "larkspur-v1", "loaded", 4, 4, 0, 0, null),
                new ImportRecord("larkspur-current", "2026-04-b.csv", "larkspur-v1", "loaded", 4, 1, 3, 0, null),
            ],
            await ImportLog.All(db));
        Assert.Equal(
            ["TRANSFER FROM HARBOURLINE", "CARD PAYMENT TO BEAN THERE COFFEE", "CARD PAYMENT TO BEAN THERE COFFEE", "FASTER PAYMENT FROM OAKFIELD CAFES", "DIRECT DEBIT MILLSTONE FLOUR"],
            (await TransactionStore.ForAccount(db, "larkspur-current")).Select(row => row.Description));
    }

    static ImportRecord Skipped(string fileName, string loadedAs) =>
        new("larkspur-current", fileName, "larkspur-v1", "skipped", 0, 0, 0, 0, $"The same file was already loaded as {loadedAs}.");
}
