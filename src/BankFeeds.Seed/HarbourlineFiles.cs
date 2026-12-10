using BankFeeds.Core.Statements;

namespace BankFeeds.Seed;

static class HarbourlineFiles
{
    public static IEnumerable<SeedFile> From(IReadOnlyList<LedgerRow> rows)
    {
        var lines = rows.Select(Line).ToList();
        return SeedYear.Months().Select(month => StatementWriter.File(Ledger.HarbourlineTakings, Harbourline.V1, SeedYear.MonthOf(month), lines));
    }

    static DatedLine Line(LedgerRow row)
    {
        var utc = row.Utc!.Value;
        return new(DateOnly.FromDateTime(utc.UtcDateTime), CsvText.Line(
            Formats.Utc(utc),
            row.Description,
            row.Reference,
            Formats.Plain(Math.Abs(row.Amount)),
            row.Currency,
            row.Amount < 0 ? "out" : "in"));
    }
}
