using BankFeeds.Core.Reports;

namespace BankFeeds.Data.Tests;

public class DataQualityReaderTests(PostgresServer server)
{
    [Fact]
    public async Task Accounts_for_every_row_in_the_seeded_year()
    {
        await using var db = await server.NewDatabase();
        using var seed = new SeedFolder();
        await FolderImporter.Import(db, seed.Path);
        await FolderImporter.Import(db, seed.Path);

        var quality = await DataQualityReader.Read(db);

        Assert.Equal((36, 736, 11), (quality.FilesLoaded, quality.RowsLoaded, quality.RowsHeldBack));
        Assert.True(quality.RowsDuplicate > 0);
        Assert.Equal(quality.RowsRead, quality.RowsLoaded + quality.RowsDuplicate + quality.RowsHeldBack);
        Assert.Equal(11, quality.HeldBackRows.Count);
        Assert.Empty(quality.UnreadableFiles);
    }

    [Fact]
    public async Task Shows_where_a_held_back_row_came_from_and_why()
    {
        await using var db = await server.NewDatabase();
        using var statements = new TempStatements();
        statements.Add("larkspur-current", "2026-04.csv", "Date,Description,Amount,Balance\n03/04/2026,COFFEE,N/A,-4.20\n31/04/2026,TEA,-4.20,-8.40\n"u8.ToArray());
        await FolderImporter.Import(db, statements.Folder);

        var rows = (await DataQualityReader.Read(db)).HeldBackRows;

        Assert.Equal(["larkspur-current/2026-04.csv", "larkspur-current/2026-04.csv"], rows.Select(row => row.File));
        Assert.Equal([2, 3], rows.Select(row => row.LineNumber));
        Assert.Equal([new DateOnly(2026, 4, 3), null], rows.Select(row => row.Date));
        Assert.Equal(["03/04/2026,COFFEE,N/A,-4.20", "31/04/2026,TEA,-4.20,-8.40"], rows.Select(row => row.RawLine));
        Assert.Contains("31/04/2026", rows[1].Reason);
    }

    [Fact]
    public async Task Lists_a_file_it_could_not_read_once_until_a_good_copy_is_loaded()
    {
        await using var db = await server.NewDatabase();
        using var statements = new TempStatements();
        statements.Add("larkspur-current", "2026-04.csv", "When,What\n03/04/2026,COFFEE\n"u8.ToArray());
        await FolderImporter.Import(db, statements.Folder);
        statements.Add("larkspur-current", "2026-04.csv", "Date,Details,Amount\n03/04/2026,COFFEE,-4.20\n"u8.ToArray());
        await FolderImporter.Import(db, statements.Folder);

        var unreadable = Assert.Single((await DataQualityReader.Read(db)).UnreadableFiles);
        Assert.Equal("larkspur-current/2026-04.csv", unreadable.File);
        Assert.Contains("Details", unreadable.Reason);

        statements.Add("larkspur-current", "2026-04.csv", "Date,Description,Amount,Balance\n03/04/2026,COFFEE,-4.20,-4.20\n"u8.ToArray());
        await FolderImporter.Import(db, statements.Folder);
        Assert.Empty((await DataQualityReader.Read(db)).UnreadableFiles);
    }
}
