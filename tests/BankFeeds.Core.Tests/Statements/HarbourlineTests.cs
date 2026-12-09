using BankFeeds.Core.Statements;

namespace BankFeeds.Core.Tests.Statements;

public class HarbourlineTests
{
    const string Header = "timestamp,counterparty,reference,amount,currency,direction\n";

    [Fact]
    public void Reads_takings_in_and_payouts_out_on_their_uk_date()
    {
        var statement = CsvStatement.Read(Header + """
            2026-03-31T09:15:00Z,CARD SALES,BATCH 0331A,412.50,GBP,in
            2026-03-31T23:30:00Z,CARD SALES,BATCH 0331B,38.00,EUR,in
            2026-04-01T08:00:00Z,TRANSFER TO LARKSPUR,,"2,000.00",GBP,out
            """);

        Assert.Equal("harbourline-v1", statement.Format?.Name);
        Assert.Equal(
            [
                new BankTransaction(2, new DateOnly(2026, 3, 31), 412.50m, "GBP", "CARD SALES BATCH 0331A", Utc("2026-03-31T09:15:00Z")),
                new BankTransaction(3, new DateOnly(2026, 4, 1), 38.00m, "EUR", "CARD SALES BATCH 0331B", Utc("2026-03-31T23:30:00Z")),
                new BankTransaction(4, new DateOnly(2026, 4, 1), -2000.00m, "GBP", "TRANSFER TO LARKSPUR", Utc("2026-04-01T08:00:00Z")),
            ],
            statement.Transactions);
    }

    [Fact]
    public void Quarantines_each_bad_row_with_a_reason()
    {
        var statement = CsvStatement.Read(Header + $"""
            2026-03-31 09:15:00,CARD SALES,BATCH 1,4.20,GBP,in
            2026-02-30T09:15:00Z,CARD SALES,BATCH 2,4.20,GBP,in
            2026-03-31T09:15:00+01:00,CARD SALES,BATCH 3,4.20,GBP,in
            2026-03-31T09:15:00Z,CARD SALES,BATCH 4,4.20,GBP,sideways
            2026-03-31T09:15:00Z,CARD SALES,BATCH 5,-4.20,GBP,out
            2026-03-31T09:15:00Z,CARD SALES,BATCH 6,N/A,GBP,in
            2026-03-31T09:15:00Z,CARD SALES,BATCH 7,4.20,eur,in
            2026-03-31T09:15:00Z,,BATCH 8,4.20,GBP,in
            2026-03-31T09:15:00Z,CARD SALES,{new string('9', 490)},4.20,GBP,in
            """);

        Assert.Empty(statement.Transactions);
        Assert.Equal(
            [
                "timestamp \"2026-03-31 09:15:00\" is not a UTC time in the form yyyy-MM-ddTHH:mm:ssZ.",
                "timestamp \"2026-02-30T09:15:00Z\" is not a UTC time in the form yyyy-MM-ddTHH:mm:ssZ.",
                "timestamp \"2026-03-31T09:15:00+01:00\" is not a UTC time in the form yyyy-MM-ddTHH:mm:ssZ.",
                "direction \"sideways\" should be in or out.",
                "amount \"-4.20\" should not be negative.",
                "amount \"N/A\" is not a number.",
                "currency \"eur\" is not a three-letter currency code.",
                "counterparty is empty.",
                "counterparty with its reference is longer than 500 characters.",
            ],
            statement.Quarantined.Select(row => row.Reason));
    }

    static DateTimeOffset Utc(string text) => DateTimeOffset.Parse(text);
}
