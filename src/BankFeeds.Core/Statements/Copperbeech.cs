using BankFeeds.Core.Cleaning;
using CsvHelper;

namespace BankFeeds.Core.Statements;

public static class Copperbeech
{
    public static readonly StatementFormat V1 = new("copperbeech-v1", "Copperbeech Bank", ["Posted", "Payee", "Money In", "Money Out", "Balance"], Read);

    static BankTransaction Read(CsvReader row, RowCheck check) => new(
        row.LineNumber,
        check.Date("Posted", row.GetString("Posted"), "dd MMM yyyy"),
        check.PoundsInOrOut("Money In", row.GetString("Money In"), "Money Out", row.GetString("Money Out")),
        "GBP",
        check.Text("Payee", row.GetString("Payee")));
}
