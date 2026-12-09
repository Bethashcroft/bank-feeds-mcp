using BankFeeds.Core.Cleaning;
using BankFeeds.Core.Statements;

namespace BankFeeds.Core.Tests.Cleaning;

public class FingerprintTests
{
    static BankTransaction Coffee(long line, string description = "CARD PAYMENT TO BEAN THERE COFFEE") =>
        new(line, new DateOnly(2026, 4, 3), -4.2m, "GBP", description);

    [Fact]
    public void Writes_a_fingerprint_a_person_can_read()
    {
        Assert.Equal(["2026-04-03|-4.20|GBP|CARD PAYMENT TO BEAN THERE COFFEE|1"], Fingerprint.ForEach([Coffee(2)]));
    }

    [Fact]
    public void Ignores_case_and_spacing_in_the_description()
    {
        var messy = Fingerprint.ForEach([Coffee(2, "  card payment to \t Bean There COFFEE ")]);

        Assert.Equal(Fingerprint.ForEach([Coffee(2)]), messy);
    }

    [Fact]
    public void Includes_the_time_when_the_bank_gives_one()
    {
        var sale = new BankTransaction(3, new DateOnly(2026, 4, 1), 38m, "EUR", "CARD SALES BATCH 0331B", DateTimeOffset.Parse("2026-03-31T23:30:00Z"));

        Assert.Equal(["2026-04-01|38.00|EUR|CARD SALES BATCH 0331B|2026-03-31T23:30:00Z|1"], Fingerprint.ForEach([sale]));
    }

    [Fact]
    public void Numbers_identical_rows_so_two_real_payments_are_both_kept()
    {
        Assert.Equal(
            [
                "2026-04-03|-4.20|GBP|CARD PAYMENT TO BEAN THERE COFFEE|1",
                "2026-04-03|-4.20|GBP|CARD PAYMENT TO BEAN THERE COFFEE|2",
            ],
            Fingerprint.ForEach([Coffee(2), Coffee(3)]));
    }
}
