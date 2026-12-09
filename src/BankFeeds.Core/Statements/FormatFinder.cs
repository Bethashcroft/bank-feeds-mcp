namespace BankFeeds.Core.Statements;

public static class FormatFinder
{
    public static readonly IReadOnlyList<StatementFormat> Known = [Larkspur.V1, Larkspur.V2, Copperbeech.V1, Harbourline.V1];

    public static StatementFormat? ForHeader(IEnumerable<string> header) =>
        Known.FirstOrDefault(format => header.SequenceEqual(format.Header));

    public static bool IsKnownBank(string bank) => Known.Any(format => format.Bank == bank);
}
