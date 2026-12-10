using BankFeeds.Core.Definitions;
using BankFeeds.Core.Signals;

namespace BankFeeds.Data.Tests;

public class SeededSignalsTests(PostgresServer server)
{
    [Fact]
    public async Task Finds_the_three_planted_stories_and_no_false_alarms()
    {
        await using var db = await server.NewDatabase();
        using var seed = new SeedFolder();
        await FolderImporter.Import(db, seed.Path);
        var ledger = await LedgerReader.Read(db);

        var found = ledger.CashFlow.SelectMany(month => MonthlySignals.For(ledger, month.Month).Select(signal => $"{month.Month:yyyy-MM} {signal.Summary}"));

        Assert.Equal(
            [
                "2026-10 Cash has fallen 2 months in a row, from £44,499.69 to £36,444.91 on 31 Oct 2026, a drop of 18%.",
                "2026-11 Cash has fallen 3 months in a row, from £44,499.69 to £22,996.76 on 30 Nov 2026, a drop of 48%.",
                "2026-11 OAKFIELD CAFES usually pays about £3,807.85 once a month. The payment due around 05 Nov 2026 had not arrived by 30 Nov 2026, the latest date loaded for that account.",
                "2026-11 GREYSTONE OVENS LTD was paid £7,450.00 in November 2026. No earlier payment to it is loaded, going back to 01 Dec 2025. Spending in the 3 months before averaged £20,487.74 a month.",
            ],
            found);
    }

    [Fact]
    public async Task Knows_each_customer_and_supplier_by_one_name()
    {
        await using var db = await server.NewDatabase();
        using var seed = new SeedFolder();
        await FolderImporter.Import(db, seed.Path);

        var names = (await LedgerReader.Read(db)).Bookings.Where(booking => !TransferPairs.LooksLikeOne(booking)).Select(booking => Counterparty.Of(booking.Description));

        Assert.Equal(
            [
                "ASHGROVE ESTATES", "BEAN THERE COFFEE", "BRIGHTHANDS STAFFING", "BRIGHTWATT ENERGY", "CARD SALES", "DALE FARM DAIRY", "EURO CARD SALES",
                "GREYSTONE OVENS LTD", "HMRC VAT", "MILLSTONE FLOUR LTD", "OAKFIELD CAFES", "PACKRIGHT PACKAGING", "PAYROLL HOLLOWMERE STAFF", "RIVERSIDE DELI", "THE GREEN KITCHEN",
            ],
            names.Distinct().Order(StringComparer.Ordinal));
    }
}
