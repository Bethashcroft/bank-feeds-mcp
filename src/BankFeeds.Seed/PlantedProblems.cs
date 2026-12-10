namespace BankFeeds.Seed;

static class PlantedProblems
{
    static readonly (string AccountId, DatedLine Line)[] All =
    [
        (Ledger.LarkspurCurrent, new(new(2026, 2, 28), "31/02/2026,CARD PAYMENT TO BEAN THERE COFFEE,-4.20,")),
        (Ledger.LarkspurCurrent, new(new(2026, 3, 20), "20/03/2026,CASH DEPOSIT,N/A,")),
        (Ledger.LarkspurCurrent, new(new(2026, 5, 14), "14/05/2026,CARD PAYMENT TO BEAN THERE COFFEE,-4.205,")),
        (Ledger.LarkspurCurrent, new(new(2026, 6, 9), "09/06/2026,,-18.50,")),
        (Ledger.LarkspurCurrent, new(new(2026, 8, 3), "03/08/2026,CARD PAYMENT TO BEAN THERE COFFEE,-4.20,")),
        (Ledger.CopperbeechSuppliers, new(new(2026, 1, 15), "15 Jan 2026,DALE FARM DAIRY,£12.00,£12.00,")),
        (Ledger.CopperbeechSuppliers, new(new(2026, 4, 22), "22 Apr 2026,MILLSTONE FLOUR LTD,,-35.00,")),
        (Ledger.CopperbeechSuppliers, new(new(2026, 9, 30), "31 Sep 2026,PACKRIGHT PACKAGING,,£41.60,")),
        (Ledger.HarbourlineTakings, new(new(2026, 5, 16), "2026-05-16 21:00:00,CARD SALES,BATCH 260516 RETRY,48.00,GBP,in")),
        (Ledger.HarbourlineTakings, new(new(2026, 10, 3), "2026-10-03T13:00:00Z,EURO CARD SALES,BATCH 261003 EUR,96.00,eur,in")),
    ];

    public static IEnumerable<DatedLine> For(string accountId) =>
        All.Where(planted => planted.AccountId == accountId).Select(planted => planted.Line);
}
