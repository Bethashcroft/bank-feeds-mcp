using BankFeeds.Core.Statements;

namespace BankFeeds.Seed;

static class LarkspurFiles
{
    const decimal Opening = 15_000m;
    static readonly DateOnly NewFormatMonth = new(2026, 7, 1);
    static readonly DateOnly NewFormatReachesBackTo = new(2026, 6, 28);

    public static IEnumerable<SeedFile> From(IReadOnlyList<LedgerRow> rows)
    {
        var balanced = Balances.Running(rows, Opening);
        return SeedYear.Months().Select(month => month < NewFormatMonth
            ? StatementWriter.File(Ledger.LarkspurCurrent, Larkspur.V1, SeedYear.MonthOf(month), balanced.Select(V1Line))
            : StatementWriter.File(Ledger.LarkspurCurrent, Larkspur.V2, V2Period(month), balanced.Select(V2Line)));
    }

    static StatementPeriod V2Period(DateOnly month) =>
        month == NewFormatMonth ? SeedYear.MonthOf(month) with { From = NewFormatReachesBackTo } : SeedYear.MonthOf(month);

    static DatedLine V1Line(BalancedRow line) => new(line.Row.Date, CsvText.Line(
        Formats.Day(line.Row.Date, "dd/MM/yyyy"),
        line.Row.Description,
        Formats.Plain(line.Row.Amount),
        Formats.Plain(line.Balance)));

    static DatedLine V2Line(BalancedRow line) => new(line.Row.Date, CsvText.Line(
        Formats.Day(line.Row.Date, "yyyy-MM-dd"),
        line.Row.Description,
        Formats.WithCommas(line.Row.Amount),
        Formats.WithCommas(line.Balance)));
}
