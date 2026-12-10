namespace BankFeeds.Seed;

public sealed class Ledger(IReadOnlyDictionary<string, IReadOnlyList<LedgerRow>> rowsByAccount)
{
    public const string LarkspurCurrent = "larkspur-current";
    public const string CopperbeechSuppliers = "copperbeech-suppliers";
    public const string HarbourlineTakings = "harbourline-takings";

    public static readonly IReadOnlyList<string> AccountIds = [CopperbeechSuppliers, HarbourlineTakings, LarkspurCurrent];

    public IReadOnlyList<LedgerRow> For(string accountId) => rowsByAccount[accountId];
}
