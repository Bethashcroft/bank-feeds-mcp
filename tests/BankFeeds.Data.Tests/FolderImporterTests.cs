using BankFeeds.Core.Setup;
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
                new BankTransaction(2, new DateOnly(2026, 4, 1), 2000.00m, "GBP", "TRANSFER FROM HARBOURLINE") { AmountGbp = 2000.00m },
                new BankTransaction(3, new DateOnly(2026, 4, 3), -4.20m, "GBP", "CARD PAYMENT TO BEAN THERE COFFEE") { AmountGbp = -4.20m },
                new BankTransaction(4, new DateOnly(2026, 4, 5), 3800.00m, "GBP", "FASTER PAYMENT FROM OAKFIELD CAFES, INV 1042") { AmountGbp = 3800.00m },
            ],
            await TransactionStore.ForAccount(db, "larkspur-current"));
        Assert.Equal(
            [
                new BankTransaction(2, new DateOnly(2026, 4, 1), 5000.00m, "GBP", "TRANSFER FROM LARKSPUR") { AmountGbp = 5000.00m },
                new BankTransaction(3, new DateOnly(2026, 4, 2), -1612.40m, "GBP", "MILLSTONE FLOUR LTD") { AmountGbp = -1612.40m },
            ],
            await TransactionStore.ForAccount(db, "copperbeech-suppliers"));
        Assert.Equal(
            [
                new BankTransaction(2, new DateOnly(2026, 3, 31), 412.50m, "GBP", "CARD SALES BATCH 0331A", DateTimeOffset.Parse("2026-03-31T09:15:00Z")) { AmountGbp = 412.50m },
                new BankTransaction(3, new DateOnly(2026, 4, 1), 38.00m, "EUR", "CARD SALES BATCH 0331B", DateTimeOffset.Parse("2026-03-31T23:30:00Z")) { AmountGbp = 32.68m },
                new BankTransaction(4, new DateOnly(2026, 4, 1), -2000.00m, "GBP", "TRANSFER TO LARKSPUR PAYOUT 0401", DateTimeOffset.Parse("2026-04-01T08:00:00Z")) { AmountGbp = -2000.00m },
            ],
            await TransactionStore.ForAccount(db, "harbourline-takings"));
    }

    [Fact]
    public async Task Imports_a_statement_whatever_the_case_of_its_extension()
    {
        await using var db = await server.NewDatabase();
        using var statements = new TempStatements();
        statements.AddFixture("larkspur-current", "2026-04.csv", "2026-04.CSV");

        var records = await FolderImporter.Import(db, statements.Folder);

        Assert.Equal(["2026-04.CSV"], records.Select(record => record.FileName));
    }

    [Fact]
    public async Task Imports_a_statement_even_when_it_is_a_hidden_file()
    {
        await using var db = await server.NewDatabase();
        using var statements = new TempStatements();
        var path = statements.AddFixture("larkspur-current", "2026-04.csv", "2026-04.csv");
        File.SetAttributes(path, FileAttributes.Hidden);

        var records = await FolderImporter.Import(db, statements.Folder);

        Assert.Equal(["2026-04.csv"], records.Select(record => record.FileName));
    }

    [Fact]
    public async Task Logs_each_file_it_imports_with_its_format()
    {
        await using var db = await server.NewDatabase();

        await FolderImporter.Import(db, FixturePaths.Statements);

        Assert.Equal(
            [
                new ImportRecord("copperbeech-suppliers", "2026-04.csv", "copperbeech-v1", "loaded", 2, 2, 0, 0, null),
                new ImportRecord("harbourline-takings", "2026-03.csv", "harbourline-v1", "loaded", 3, 3, 0, 0, null),
                new ImportRecord("larkspur-current", "2026-04.csv", "larkspur-v1", "loaded", 3, 3, 0, 0, null),
            ],
            await ImportLog.All(db));
    }

    [Fact]
    public async Task Logs_a_rejected_file_and_carries_on_with_the_next()
    {
        await using var db = await server.NewDatabase();
        using var statements = new TempStatements();
        statements.Add("larkspur-current", "2026-02.csv", "Date,Details,Amount\n03/02/2026,COFFEE,-4.20\n"u8.ToArray());
        statements.Add("larkspur-current", "2026-03.csv", [.. "Date,Description,Amount,Balance\n03/03/2026,CAF"u8, 0xC9, .. ",-4.20,1995.80\n"u8]);
        statements.AddFixture("larkspur-current", "2026-04.csv", "2026-04.csv");

        await FolderImporter.Import(db, statements.Folder);

        Assert.Equal(
            [
                new ImportRecord("larkspur-current", "2026-02.csv", null, "rejected", 0, 0, 0, 0, "The header columns \"Date\", \"Details\", \"Amount\" don't match any bank format we know."),
                new ImportRecord("larkspur-current", "2026-03.csv", null, "rejected", 0, 0, 0, 0, "The file is not UTF-8 text."),
                new ImportRecord("larkspur-current", "2026-04.csv", "larkspur-v1", "loaded", 3, 3, 0, 0, null),
            ],
            await ImportLog.All(db));
    }

    [Fact]
    public async Task Rejects_a_statement_filed_under_another_banks_account()
    {
        await using var db = await server.NewDatabase();
        using var statements = new TempStatements();
        statements.AddFixtureFrom("copperbeech-suppliers", "2026-04.csv", "larkspur-current", "2026-04.csv");

        await FolderImporter.Import(db, statements.Folder);

        Assert.Equal(
            [new ImportRecord("larkspur-current", "2026-04.csv", "copperbeech-v1", "rejected", 0, 0, 0, 0, "This is a Copperbeech Bank statement, but larkspur-current is a Larkspur Bank account.")],
            await ImportLog.All(db));
        Assert.Empty(await TransactionStore.ForAccount(db, "larkspur-current"));
    }

    [Fact]
    public async Task Imports_nothing_when_a_folder_has_no_line_in_the_accounts_file()
    {
        await using var db = await server.NewDatabase();
        using var statements = new TempStatements();
        statements.AddFixture("larkspur-current", "2026-04.csv", "2026-04.csv");
        statements.AddFixtureFrom("larkspur-current", "2026-04.csv", "mystery-account", "2026-04.csv");

        var error = await Assert.ThrowsAsync<SetupException>(() => FolderImporter.Import(db, statements.Folder));

        Assert.Equal("The folder mystery-account has no line in accounts.csv.", error.Message);
        Assert.Empty(await ImportLog.All(db));
    }

    [Fact]
    public async Task Imports_nothing_when_an_accounts_bank_has_changed_since_it_was_first_loaded()
    {
        await using var db = await server.NewDatabase();
        using var statements = new TempStatements();
        statements.AddFixture("larkspur-current", "2026-04.csv", "2026-04.csv");
        await FolderImporter.Import(db, statements.Folder);
        statements.AddFixture("copperbeech-suppliers", "2026-04.csv", "2026-04.csv");
        File.WriteAllText(statements.AccountsPath, "id,bank,opening_balance,opening_date\ncopperbeech-suppliers,Copperbeech Bank,0.00,2026-01-01\nlarkspur-current,Copperbeech Bank,0.00,2026-01-01\n");

        var error = await Assert.ThrowsAsync<SetupException>(() => FolderImporter.Import(db, statements.Folder));

        Assert.Equal("accounts.csv says larkspur-current is a Copperbeech Bank account, but it was first loaded as a Larkspur Bank account.", error.Message);
        Assert.Equal(["larkspur-current"], (await ImportLog.All(db)).Select(record => record.AccountId));
    }

    [Theory]
    [InlineData("10.00,2026-01-01", "accounts.csv says larkspur-current had 10.00 on 2026-01-01, but it was first loaded with 0.00 on 2026-01-01.")]
    [InlineData("0.00,2025-12-01", "accounts.csv says larkspur-current had 0.00 on 2025-12-01, but it was first loaded with 0.00 on 2026-01-01.")]
    public async Task Imports_nothing_when_an_opening_balance_has_changed_since_it_was_first_loaded(string opening, string problem)
    {
        await using var db = await server.NewDatabase();
        using var statements = new TempStatements();
        statements.AddFixture("larkspur-current", "2026-04.csv", "2026-04.csv");
        await FolderImporter.Import(db, statements.Folder);
        File.WriteAllText(statements.AccountsPath, $"id,bank,opening_balance,opening_date\nlarkspur-current,Larkspur Bank,{opening}\n");

        var error = await Assert.ThrowsAsync<SetupException>(() => FolderImporter.Import(db, statements.Folder));

        Assert.Equal(problem, error.Message);
        Assert.Single(await ImportLog.All(db));
    }

    [Fact]
    public async Task Quarantines_a_row_from_before_the_opening_balance()
    {
        await using var db = await server.NewDatabase();
        using var statements = new TempStatements();
        statements.Add("larkspur-current", "2026-01.csv", "Date,Description,Amount,Balance\n31/12/2025,COFFEE,-4.20,0.00\n01/01/2026,COFFEE,-4.20,-4.20\n"u8.ToArray());

        await FolderImporter.Import(db, statements.Folder);

        Assert.Equal([new ImportRecord("larkspur-current", "2026-01.csv", "larkspur-v1", "loaded", 2, 1, 0, 1, null)], await ImportLog.All(db));
        Assert.Equal("The row is from 2025-12-31, before the opening balance on 2026-01-01.", Assert.Single(await QuarantineStore.All(db)).Reason);
    }

    [Fact]
    public async Task Quarantines_a_foreign_row_with_no_rate_for_its_month()
    {
        await using var db = await server.NewDatabase();
        using var statements = new TempStatements();
        statements.Add("harbourline-takings", "2026-05.csv", """
            timestamp,counterparty,reference,amount,currency,direction
            2026-05-02T09:00:00Z,CARD SALES,BATCH 0502A,10.00,GBP,in
            2026-05-02T10:00:00Z,CARD SALES,BATCH 0502B,38.00,EUR,in
            """u8.ToArray());

        await FolderImporter.Import(db, statements.Folder);

        Assert.Equal([new ImportRecord("harbourline-takings", "2026-05.csv", "harbourline-v1", "loaded", 2, 1, 0, 1, null)], await ImportLog.All(db));
        Assert.Equal("There is no EUR rate for 2026-05.", Assert.Single(await QuarantineStore.All(db)).Reason);
    }

    [Fact]
    public async Task Imports_nothing_when_a_rate_has_changed_since_it_was_first_loaded()
    {
        await using var db = await server.NewDatabase();
        using var statements = new TempStatements();
        await FolderImporter.Import(db, statements.Folder);
        statements.AddFixture("larkspur-current", "2026-04.csv", "2026-04.csv");
        File.WriteAllText(statements.ExchangeRatesPath, "currency,month,gbp_per_unit\nEUR,2026-03,0.8500\nEUR,2026-04,0.8700\n");

        var error = await Assert.ThrowsAsync<SetupException>(() => FolderImporter.Import(db, statements.Folder));

        Assert.Equal("exchange_rates.csv gives the EUR rate for 2026-04 as 0.8700, but the database already has 0.8600.", error.Message);
        Assert.Empty(await ImportLog.All(db));
    }

    [Fact]
    public async Task Imports_nothing_without_an_exchange_rates_file()
    {
        await using var db = await server.NewDatabase();
        using var statements = new TempStatements();
        statements.AddFixture("larkspur-current", "2026-04.csv", "2026-04.csv");
        File.Delete(statements.ExchangeRatesPath);

        var error = await Assert.ThrowsAsync<SetupException>(() => FolderImporter.Import(db, statements.Folder));

        Assert.Equal($"There is no exchange_rates.csv in {statements.Folder}.", error.Message);
        Assert.Empty(await ImportLog.All(db));
    }

    [Fact]
    public async Task Imports_nothing_without_an_accounts_file()
    {
        await using var db = await server.NewDatabase();
        using var statements = new TempStatements();
        statements.AddFixture("larkspur-current", "2026-04.csv", "2026-04.csv");
        File.Delete(statements.AccountsPath);

        var error = await Assert.ThrowsAsync<SetupException>(() => FolderImporter.Import(db, statements.Folder));

        Assert.Equal($"There is no accounts.csv in {statements.Folder}.", error.Message);
        Assert.Empty(await ImportLog.All(db));
    }
}
