using BankFeeds.Core.Cleaning;
using CsvHelper;

namespace BankFeeds.Core.Statements;

public static class Larkspur
{
    static readonly string[] Header = ["Date", "Description", "Amount", "Balance"];

    public static Statement Read(string csv) => CsvStatement.Read(csv, "Larkspur", Header, ToTransaction);

    static BankTransaction ToTransaction(CsvReader row, RowCheck check) => new(
        row.LineNumber,
        check.Date("Date", row.GetString("Date"), "dd/MM/yyyy"),
        check.Amount("Amount", row.GetString("Amount")),
        "GBP",
        check.Text("Description", row.GetString("Description")));
}
