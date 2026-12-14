using BankFeeds.Core.Reports;
using BankFeeds.Mcp.Answers;

namespace BankFeeds.Mcp.Page;

public sealed record PageFigures(IReadOnlyList<MonthOnPage> Months, DataQualityAnswer DataQuality, DefinitionsAnswer Definitions)
{
    public static PageFigures For(Ledger ledger, DataQuality quality) => new(
        [.. ledger.CashFlow.Select(month => MonthOnPage.For(ledger, month.Month))],
        DataQualityAnswer.For(ledger, quality),
        DefinitionsAnswer.For(ledger));
}
