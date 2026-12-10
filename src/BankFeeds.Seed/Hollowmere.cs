using BankFeeds.Core.Definitions;

namespace BankFeeds.Seed;

public static class Hollowmere
{
    public static Ledger Year()
    {
        var sales = CardSales.Rows().ToList();
        var payouts = Transfers.Payouts(sales).ToList();
        var toCopperbeech = Transfers.ToCopperbeech().ToList();
        return new(new Dictionary<string, IReadOnlyList<LedgerRow>>
        {
            [Ledger.LarkspurCurrent] = InOrder(
            [
                .. Bills.Rows(),
                .. Customers.Rows(),
                .. toCopperbeech.Select(transfer => new LedgerRow(transfer.Date, "TRANSFER TO COPPERBEECH", -transfer.Amount)),
                .. payouts.Select(payout => new LedgerRow(UkDate.Of(payout.At), "TRANSFER FROM HARBOURLINE", payout.Amount)),
            ]),
            [Ledger.CopperbeechSuppliers] = InOrder(
            [
                .. toCopperbeech.Select(transfer => new LedgerRow(transfer.Date, "TRANSFER FROM LARKSPUR", transfer.Amount)),
                .. Suppliers.Rows(),
            ]),
            [Ledger.HarbourlineTakings] = InOrder(
            [
                .. sales,
                .. payouts.Select(payout => LedgerRow.At(payout.At, "TRANSFER TO LARKSPUR", $"PAYOUT {Formats.Short(UkDate.Of(payout.At))}", -payout.Amount)),
            ]),
        });
    }

    static List<LedgerRow> InOrder(IEnumerable<LedgerRow> rows) => [.. rows.OrderBy(row => row.Date).ThenBy(row => row.Utc)];
}
