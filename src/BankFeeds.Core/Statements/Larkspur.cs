using BankFeeds.Core.Cleaning;
using CsvHelper;

namespace BankFeeds.Core.Statements;

public static class Larkspur
{
    const string Bank = "Larkspur Bank";

    public static readonly StatementFormat V1 = new("larkspur-v1", Bank, ["Date", "Description", "Amount", "Balance"], ReadV1);

    public static readonly StatementFormat V2 = new("larkspur-v2", Bank, ["Transaction Date", "Transaction Details", "Amount (GBP)", "Balance (GBP)"], ReadV2);

    static BankTransaction ReadV1(CsvReader row, RowCheck check) => new(
        row.LineNumber,
        check.Date("Date", row.GetString("Date"), "dd/MM/yyyy"),
        check.Amount("Amount", row.GetString("Amount")),
        "GBP",
        check.Text("Description", row.GetString("Description")));

    static BankTransaction ReadV2(CsvReader row, RowCheck check) => new(
        row.LineNumber,
        check.Date("Transaction Date", row.GetString("Transaction Date"), "yyyy-MM-dd"),
        check.Amount("Amount (GBP)", row.GetString("Amount (GBP)")),
        "GBP",
        check.Text("Transaction Details", row.GetString("Transaction Details")));
}
