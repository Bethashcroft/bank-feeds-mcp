using BankFeeds.Core.Definitions;
using BankFeeds.Core.Reports;

namespace BankFeeds.Mcp.Answers;

public sealed record DefinitionsAnswer(IReadOnlyList<Definition> Definitions, Periods? Dates)
{
    public static DefinitionsAnswer For(Ledger ledger) => new(Glossary.All, ledger.Periods);
}
