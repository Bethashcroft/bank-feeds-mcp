using BankFeeds.Core.Definitions;

namespace BankFeeds.Core.Reports;

public sealed record DataGap(string File, bool WholeFile, DateOnly From, DateOnly? To)
{
    public static IEnumerable<string> WarningsFor(Period period, IReadOnlyList<DataGap> gaps) =>
        gaps.Where(gap => gap.CouldBeIn(period))
            .GroupBy(gap => (gap.File, gap.WholeFile))
            .Select(file => file.Key.WholeFile ? $"{file.Key.File} could not be read." : HeldBack(file.Count(), file.Key.File));

    public bool CouldBeBefore(DateOnly month) => From < month;

    public bool IsIn(string accountId) => File.StartsWith($"{accountId}/", StringComparison.Ordinal);

    public bool CouldBeIn(Period period) => From <= period.To && (To is null || To >= period.From);

    static string HeldBack(int rows, string file) =>
        rows == 1 ? $"1 row was held back from {file}." : $"{rows} rows were held back from {file}.";
}
