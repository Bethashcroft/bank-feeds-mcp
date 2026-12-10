using BankFeeds.Core.Statements;

namespace BankFeeds.Seed;

static class CopperbeechFiles
{
    const decimal Opening = 3_000m;
    static readonly DateOnly ExportedTwice = new(2026, 3, 1);

    public static IEnumerable<SeedFile> From(IReadOnlyList<LedgerRow> rows)
    {
        var lines = Balances.Running(rows, Opening).Select(Line).ToList();
        foreach (var month in SeedYear.Months())
        {
            var file = StatementWriter.File(Ledger.CopperbeechSuppliers, Copperbeech.V1, SeedYear.MonthOf(month), lines);
            yield return file;
            if (month == ExportedTwice)
                yield return file with { Path = file.Path.Replace(".csv", " (1).csv") };
        }
    }

    static DatedLine Line(BalancedRow line) => new(line.Row.Date, CsvText.Line(
        Formats.Day(line.Row.Date, "dd MMM yyyy"),
        line.Row.Description,
        line.Row.Amount > 0 ? Formats.Pounds(line.Row.Amount) : "",
        line.Row.Amount < 0 ? Formats.Pounds(-line.Row.Amount) : "",
        Formats.Pounds(line.Balance)));
}
