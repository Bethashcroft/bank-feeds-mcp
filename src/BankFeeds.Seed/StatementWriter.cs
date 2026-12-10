using BankFeeds.Core.Statements;

namespace BankFeeds.Seed;

static class StatementWriter
{
    public static SeedFile File(string accountId, StatementFormat format, StatementPeriod period, IEnumerable<DatedLine> lines) =>
        new(Path.Combine(accountId, period.FileName), CsvText.File(
        [
            CsvText.Line(format.Header),
            .. lines.Concat(PlantedProblems.For(accountId))
                .Where(line => period.Holds(line.Date))
                .OrderBy(line => line.Date)
                .Select(line => line.Text),
        ]));
}
