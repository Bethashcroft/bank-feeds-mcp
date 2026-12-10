using BankFeeds.Core.Reports;
using Npgsql;

namespace BankFeeds.Data.Tests;

public class CashFlowReaderTests(PostgresServer server)
{
    const string AccountsHeader = "id,bank,opening_balance,opening_date\n";
    const string LarkspurHeader = "Date,Description,Amount,Balance\n";

    [Fact]
    public async Task Reports_the_seeded_year()
    {
        await using var db = await server.NewDatabase();
        using var seed = new SeedFolder();
        await FolderImporter.Import(db, seed.Path);

        var months = await CashFlowReader.ByMonth(db);

        Assert.Equal(
            [21341.73m, 22278.16m, 25216.91m, 28783.70m, 29594.46m, 34332.60m, 37397.12m, 38823.48m, 44499.69m, 41639.29m, 36444.91m, 22996.76m],
            months.Select(month => month.Closing));
        Assert.Equal((36444.91m, 13637.76m, 27085.91m), (months[^1].Opening, months[^1].Income, months[^1].Spending));
        Assert.DoesNotContain(months.SelectMany(month => month.Warnings), warning => warning.Contains("transfer"));
    }

    [Fact]
    public async Task Ends_with_the_cash_the_banks_say_is_there()
    {
        await using var db = await server.NewDatabase();
        using var seed = new SeedFolder();
        await FolderImporter.Import(db, seed.Path);

        var months = await CashFlowReader.ByMonth(db);

        Assert.EndsWith(",\"9,755.93\"", LastRow(seed, "larkspur-current"));
        Assert.EndsWith(",\"£11,330.56\"", LastRow(seed, "copperbeech-suppliers"));
        var takingsStillAtHarbourline = (await TransactionStore.ForAccount(db, "harbourline-takings")).Sum(row => row.AmountGbp);
        Assert.Equal(9755.93m + 11330.56m + takingsStillAtHarbourline, months[^1].Closing);
    }

    [Fact]
    public async Task Warns_about_rows_held_back_in_the_seeded_year()
    {
        await using var db = await server.NewDatabase();
        using var seed = new SeedFolder();
        await FolderImporter.Import(db, seed.Path);

        var months = await CashFlowReader.ByMonth(db);

        Assert.Equal(
            ["1 row was held back from harbourline-takings/2026-02.csv.", "1 row was held back from larkspur-current/2026-02.csv."],
            months[2].Warnings);
        Assert.Equal(11, months.Sum(month => month.Warnings.Count));
        Assert.Empty(months[^1].Warnings);
    }

    [Fact]
    public async Task Warns_about_an_unreadable_file_until_a_good_copy_is_loaded()
    {
        await using var db = await server.NewDatabase();
        using var statements = OnlyLarkspur();
        Add(statements, "2026-05.csv", "03/05/2026,COFFEE,-4.20,-8.40");
        statements.Add("larkspur-current", "2026-04.csv", "Date,Details,Amount\n03/04/2026,COFFEE,-4.20\n"u8.ToArray());
        await FolderImporter.Import(db, statements.Folder);
        Assert.Equal(["larkspur-current/2026-04.csv could not be read."], await WarningsAfterImporting(db, statements));

        Add(statements, "2026-04.csv", "03/04/2026,COFFEE,-4.20,-4.20");
        Assert.Empty(await WarningsAfterImporting(db, statements));
    }

    [Fact]
    public async Task Warns_when_a_loaded_file_is_replaced_by_an_unreadable_one_until_it_is_put_back()
    {
        await using var db = await server.NewDatabase();
        using var statements = OnlyLarkspur();
        Add(statements, "2026-04.csv", "03/04/2026,COFFEE,-4.20,-4.20");
        Assert.Empty(await WarningsAfterImporting(db, statements));

        statements.Add("larkspur-current", "2026-04.csv", "Date,Details,Amount\n03/04/2026,COFFEE,-4.20\n"u8.ToArray());
        Assert.Equal(["larkspur-current/2026-04.csv could not be read."], await WarningsAfterImporting(db, statements));

        Add(statements, "2026-04.csv", "03/04/2026,COFFEE,-4.20,-4.20");
        Assert.Empty(await WarningsAfterImporting(db, statements));
    }

    [Fact]
    public async Task Stops_warning_about_a_statement_once_it_is_moved_to_its_own_account()
    {
        await using var db = await server.NewDatabase();
        using var statements = new TempStatements();
        File.WriteAllText(statements.AccountsPath, $"{AccountsHeader}larkspur-current,Larkspur Bank,0.00,2026-01-01\ncopperbeech-suppliers,Copperbeech Bank,0.00,2026-01-01\n");
        Add(statements, "2026-04.csv", "03/04/2026,COFFEE,-4.20,-4.20");
        var misfiled = statements.AddFixtureFrom("copperbeech-suppliers", "2026-04.csv", "larkspur-current", "suppliers.csv");
        Assert.Contains("larkspur-current/suppliers.csv could not be read.", await WarningsAfterImporting(db, statements));

        File.Delete(misfiled);
        statements.AddFixture("copperbeech-suppliers", "2026-04.csv", "2026-04.csv");
        Assert.DoesNotContain(await WarningsAfterImporting(db, statements), warning => warning.Contains("could not be read"));
    }

    [Fact]
    public async Task Warns_in_the_month_of_a_held_back_row_when_its_date_can_be_read()
    {
        await using var db = await server.NewDatabase();
        using var statements = OnlyLarkspur(opened: "2026-03-01");
        Add(statements, "spring.csv", "03/03/2026,COFFEE,-4.20,-4.20\n03/04/2026,COFFEE,N/A,-4.20\n03/05/2026,COFFEE,-4.20,-8.40");
        await FolderImporter.Import(db, statements.Folder);

        var months = await CashFlowReader.ByMonth(db);

        Assert.Equal([0, 1, 0], months.Select(HeldBack));
    }

    [Fact]
    public async Task Warns_in_the_months_its_file_covers_when_a_held_back_rows_date_cannot_be_read()
    {
        await using var db = await server.NewDatabase();
        using var statements = OnlyLarkspur(opened: "2026-03-01");
        Add(statements, "a.csv", "03/03/2026,COFFEE,-4.20,-4.20\n03/04/2026,TEA,-2.00,-6.20");
        Add(statements, "b.csv", "03/04/2026,TEA,-2.00,-6.20\n31/04/2026,COFFEE,-4.20,-10.40");
        await FolderImporter.Import(db, statements.Folder);

        var months = await CashFlowReader.ByMonth(db);

        Assert.Equal([0, 1], months.Select(HeldBack));
    }

    [Fact]
    public async Task Does_not_warn_about_rows_the_opening_balance_already_counts()
    {
        await using var db = await server.NewDatabase();
        using var statements = OnlyLarkspur();
        Add(statements, "2025-12.csv", "30/12/2025,COFFEE,-4.20,4.20\n32/12/2025,COFFEE,-4.20,0.00");
        Add(statements, "2026-01.csv", "03/01/2026,COFFEE,-4.20,-4.20");

        Assert.Empty(await WarningsAfterImporting(db, statements));
        Assert.DoesNotContain(await CashFlowReader.ByMonth(db), month => month.CarriesEarlierGaps);
        Assert.Equal(2, (await QuarantineStore.All(db)).Count);
    }

    [Fact]
    public async Task Says_the_first_month_carries_over_an_unreadable_file_from_the_part_month_before_it()
    {
        await using var db = await server.NewDatabase();
        using var statements = OnlyLarkspur(opened: "2026-03-15");
        statements.Add("larkspur-current", "2026-03.csv", "Date,Details,Amount\n20/03/2026,COFFEE,-4.20\n"u8.ToArray());
        Add(statements, "2026-04.csv", "03/04/2026,COFFEE,-4.20,-8.40");
        await FolderImporter.Import(db, statements.Folder);

        var april = Assert.Single(await CashFlowReader.ByMonth(db));

        Assert.True(april.CarriesEarlierGaps);
    }

    [Fact]
    public async Task Does_not_say_cash_carries_over_anything_from_before_the_opening_balance()
    {
        await using var db = await server.NewDatabase();
        using var statements = OnlyLarkspur();
        Add(statements, "new-year.csv", "30/12/2025,COFFEE,-4.20,0.00\n32/01/2026,COFFEE,-4.20,-4.20\n20/01/2026,COFFEE,-4.20,-8.40");
        Add(statements, "2026-02.csv", "03/02/2026,COFFEE,-4.20,-12.60");
        await FolderImporter.Import(db, statements.Folder);

        var months = await CashFlowReader.ByMonth(db);

        Assert.Equal([false, true], months.Select(month => month.CarriesEarlierGaps));
    }

    [Fact]
    public async Task Counts_the_opening_balance_of_an_account_with_no_statements()
    {
        await using var db = await server.NewDatabase();
        using var statements = new TempStatements();
        File.WriteAllText(statements.AccountsPath, $"{AccountsHeader}larkspur-current,Larkspur Bank,100.00,2026-04-01\nsavings,Larkspur Bank,20000.00,2026-04-01\n");
        Add(statements, "2026-04.csv", "03/04/2026,COFFEE,-4.20,95.80");

        Assert.Equal(["No transactions are loaded for savings, so only its opening balance is counted."], await WarningsAfterImporting(db, statements));
        Assert.Equal(20095.80m, (await CashFlowReader.ByMonth(db))[^1].Closing);
    }

    static TempStatements OnlyLarkspur(string opened = "2026-01-01")
    {
        var statements = new TempStatements();
        File.WriteAllText(statements.AccountsPath, $"{AccountsHeader}larkspur-current,Larkspur Bank,0.00,{opened}\n");
        return statements;
    }

    static void Add(TempStatements statements, string fileName, string rows) =>
        statements.Add("larkspur-current", fileName, System.Text.Encoding.UTF8.GetBytes($"{LarkspurHeader}{rows}\n"));

    static async Task<IReadOnlyList<string>> WarningsAfterImporting(NpgsqlDataSource db, TempStatements statements)
    {
        await FolderImporter.Import(db, statements.Folder);
        return (await CashFlowReader.ByMonth(db))[^1].Warnings;
    }

    static int HeldBack(CashFlowMonth month) => month.Warnings.Count(warning => warning.Contains("held back"));

    static string LastRow(SeedFolder seed, string account) => File.ReadLines(Path.Combine(seed.Path, account, "2026-11.csv")).Last();
}
