using BankFeeds.Core.Reports;
using BankFeeds.Mcp.Answers;

namespace BankFeeds.Mcp.Page;

public sealed record MonthOnPage(DateOnly Month, CashFlowAnswer Cash, SignalsAnswer Signals, TransactionsAnswer? Transactions)
{
    public static MonthOnPage For(Ledger ledger, DateOnly month)
    {
        var onlyThis = new MonthRange(month, month);
        return new MonthOnPage(
            month,
            CashFlowAnswer.For(ledger, onlyThis),
            SignalsAnswer.For(ledger, month),
            IsWithinTheTransactions(ledger, month) ? TransactionsAnswer.For(ledger, onlyThis, name: null) : null);
    }

    static bool IsWithinTheTransactions(Ledger ledger, DateOnly month) =>
        Core.Definitions.Month.EndOf(month) >= ledger.FirstDate && month <= ledger.LatestDate;
}
