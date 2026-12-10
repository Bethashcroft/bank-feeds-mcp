using System.Globalization;
using BankFeeds.Core.Accounts;
using BankFeeds.Core.Definitions;
using BankFeeds.Core.Statements;
using BankFeeds.Seed;

namespace BankFeeds.Data.Tests;

public class SeedTests(PostgresServer server)
{
    static readonly string[] PlantedReasons =
    [
        "Amount \"-4.205\" has a fraction of a penny.",
        "Amount \"N/A\" is not a number.",
        "currency \"eur\" is not a three-letter currency code.",
        "Date \"31/02/2026\" is not a real date in the form dd/MM/yyyy.",
        "Description is empty.",
        "Money In and Money Out are both filled.",
        "Money Out \"-35.00\" should not be negative.",
        "Posted \"31 Sep 2026\" is not a real date in the form dd MMM yyyy.",
        "There is no EUR rate for 2026-02.",
        "timestamp \"2026-05-16 21:00:00\" is not a UTC time in the form yyyy-MM-ddTHH:mm:ssZ.",
        "Transaction Date \"03/08/2026\" is not a real date in the form yyyy-MM-dd.",
    ];

    [Theory]
    [InlineData("en-GB")]
    [InlineData("de-DE")]
    [InlineData("th-TH")]
    public void Writes_the_same_bytes_on_a_computer_set_to(string culture)
    {
        using var usual = new SeedFolder();
        using var elsewhere = SeededUnder(culture);

        Assert.Equal(usual.Files(), elsewhere.Files());
        Assert.NotEmpty(usual.Files());
    }

    [Fact]
    public void Writes_unix_line_endings_and_no_byte_order_mark()
    {
        using var seed = new SeedFolder();

        Assert.All(seed.Files(), file => Assert.DoesNotContain("\r", file.OneCharPerByte, StringComparison.Ordinal));
        Assert.All(seed.Files(), file => Assert.DoesNotContain("ï»¿", file.OneCharPerByte, StringComparison.Ordinal));
    }

    [Fact]
    public void Opens_each_account_with_the_balance_its_first_statement_starts_from()
    {
        using var seed = new SeedFolder();

        var accounts = AccountsFile.Load(seed.Path).ToDictionary(account => account.Id);

        Assert.All(accounts.Values, account => Assert.Equal(new DateOnly(2025, 12, 1), account.OpeningDate));
        Assert.Equal(15_000m, accounts[Ledger.LarkspurCurrent].OpeningBalance);
        Assert.Equal("01/12/2025,STANDING ORDER TO ASHGROVE ESTATES,-2400.00,12600.00", FirstRow(seed, Ledger.LarkspurCurrent));
        Assert.Equal(3_000m, accounts[Ledger.CopperbeechSuppliers].OpeningBalance);
        Assert.Equal("02 Dec 2025,TRANSFER FROM LARKSPUR,\"£6,500.00\",,\"£9,500.00\"", FirstRow(seed, Ledger.CopperbeechSuppliers));
        Assert.Equal(0m, accounts[Ledger.HarbourlineTakings].OpeningBalance);
    }

    [Fact]
    public async Task Imports_every_ledger_row_once_and_catches_every_planted_problem()
    {
        await using var db = await server.NewDatabase();
        using var seed = new SeedFolder();

        var records = await FolderImporter.Import(db, seed.Path);

        Assert.Equal(
            [("copperbeech-suppliers", "2026-03.csv", "The same file was already loaded as 2026-03 (1).csv.")],
            records.Where(record => record.Status != "loaded").Select(record => (record.AccountId, record.FileName, record.Reason)));
        Assert.Equal(PlantedReasons, (await QuarantineStore.All(db)).Select(row => row.Reason).Order(StringComparer.OrdinalIgnoreCase));
        foreach (var account in Ledger.AccountIds)
            Assert.Equal(Expected(account), Sorted(await TransactionStore.ForAccount(db, account)));
    }

    [Fact]
    public async Task Imports_the_planted_edge_cases_as_the_definitions_say()
    {
        await using var db = await server.NewDatabase();
        using var seed = new SeedFolder();

        var records = await FolderImporter.Import(db, seed.Path);

        Assert.Equal(2, records.Sum(record => record.RowsDuplicate));
        Assert.Equal(2, (await TransactionStore.ForAccount(db, "larkspur-current")).Count(row => row.BookedOn == new DateOnly(2026, 3, 12) && row.Description == "CARD PAYMENT TO BEAN THERE COFFEE"));
        var lateSale = Assert.Single(await TransactionStore.ForAccount(db, "harbourline-takings"), row => row.BookedAt == DateTimeOffset.Parse("2026-03-31T23:30:00Z"));
        Assert.Equal(new DateOnly(2026, 4, 1), lateSale.BookedOn);
    }

    [Fact]
    public async Task Running_the_import_again_changes_no_data()
    {
        await using var db = await server.NewDatabase();
        using var seed = new SeedFolder();
        await FolderImporter.Import(db, seed.Path);
        var transactions = await AllTransactions(db);
        var quarantined = await QuarantineStore.All(db);

        var again = await FolderImporter.Import(db, seed.Path);

        Assert.All(again, record => Assert.Equal("skipped", record.Status));
        Assert.Equal(transactions, await AllTransactions(db));
        Assert.Equal(quarantined, await QuarantineStore.All(db));
    }

    [Fact]
    public void Never_splits_a_day_across_larkspur_or_copperbeech_files()
    {
        using var seed = new SeedFolder();

        foreach (var account in new[] { "larkspur-current", "copperbeech-suppliers" })
        {
            var days = Directory.GetFiles(Path.Combine(seed.Path, account))
                .SelectMany(path => CsvStatement.Read(File.ReadAllText(path)).Transactions.GroupBy(row => row.BookedOn)
                    .Select(day => (Day: day.Key, Rows: string.Join("\n", day.Select(row => $"{row.Amount}|{row.Description}")))));
            Assert.All(days.GroupBy(day => day.Day), copies => Assert.Single(copies.Select(copy => copy.Rows).Distinct()));
        }
    }

    [Fact]
    public void Tells_the_cash_story_month_by_month()
    {
        var netByMonth = Ledger.AccountIds
            .SelectMany(account => Hollowmere.Year().For(account))
            .Where(row => row.Currency == "GBP")
            .GroupBy(row => Month.Of(row.Date))
            .OrderBy(month => month.Key)
            .Select(month => month.Sum(row => row.Amount))
            .ToList();

        Assert.Equal(12, netByMonth.Count);
        Assert.All(netByMonth.Take(9), net => Assert.True(net > 0, $"Cash should rise before September, but changed by {net}."));
        Assert.All(netByMonth.Skip(9), net => Assert.True(net < 0, $"Cash should fall from September, but changed by {net}."));
    }

    [Fact]
    public void Tells_the_late_customer_story()
    {
        var paidOn = Hollowmere.Year().For(Ledger.LarkspurCurrent)
            .Where(row => row.Description.Contains("OAKFIELD CAFES"))
            .Select(row => row.Date);

        Assert.Equal(Enumerable.Range(0, 11).Select(month => new DateOnly(2025, 12, 5).AddMonths(month)), paidOn);
    }

    [Fact]
    public void Tells_the_new_supplier_story()
    {
        var bought = Assert.Single(Hollowmere.Year().For(Ledger.CopperbeechSuppliers), row => row.Description == "GREYSTONE OVENS LTD");

        Assert.Equal((new DateOnly(2026, 11, 19), -7_450m), (bought.Date, bought.Amount));
    }

    static string FirstRow(SeedFolder seed, string account) => File.ReadLines(Path.Combine(seed.Path, account, "2025-12.csv")).ElementAt(1);

    static SeedFolder SeededUnder(string culture)
    {
        var usual = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
        try
        {
            return new SeedFolder();
        }
        finally
        {
            CultureInfo.CurrentCulture = usual;
        }
    }

    static List<(DateOnly, decimal, string, string)> Expected(string account) =>
    [
        .. Hollowmere.Year().For(account)
            .Where(row => !(row.Currency == "EUR" && row.Date.Month == 2))
            .Select(row => (row.Date, row.Amount, row.Currency, row.Reference == "" ? row.Description : $"{row.Description} {row.Reference}"))
            .OrderBy(row => row.Date).ThenBy(row => row.Item4, StringComparer.Ordinal).ThenBy(row => row.Amount),
    ];

    static List<(DateOnly, decimal, string, string)> Sorted(IReadOnlyList<BankTransaction> rows) =>
    [
        .. rows.Select(row => (row.BookedOn, row.Amount, row.Currency, row.Description))
            .OrderBy(row => row.BookedOn).ThenBy(row => row.Description, StringComparer.Ordinal).ThenBy(row => row.Amount),
    ];

    static async Task<List<BankTransaction>> AllTransactions(Npgsql.NpgsqlDataSource db)
    {
        var rows = new List<BankTransaction>();
        foreach (var account in Ledger.AccountIds)
            rows.AddRange(await TransactionStore.ForAccount(db, account));
        return rows;
    }
}
