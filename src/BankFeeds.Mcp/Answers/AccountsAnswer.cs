using BankFeeds.Core.Definitions;
using BankFeeds.Core.Reports;

namespace BankFeeds.Mcp.Answers;

public sealed record AccountsAnswer(
    string Currency,
    DateOnly? From,
    DateOnly? To,
    decimal TotalBalance,
    IReadOnlyList<AccountSummary> Accounts,
    IReadOnlyList<string> Warnings,
    Periods? Dates)
{
    public static AccountsAnswer For(Ledger ledger)
    {
        var accounts = AccountSummary.Each(ledger.Accounts, ledger.Bookings);
        return new AccountsAnswer(
            Currency: Core.Definitions.Currency.Reporting,
            From: ledger.FirstDate,
            To: ledger.LatestDate,
            TotalBalance: accounts.Sum(account => account.Balance),
            Accounts: accounts,
            Warnings: [.. ledger.MissingTransactions, .. Missing(ledger.Gaps)],
            Dates: ledger.Periods);
    }

    static IEnumerable<string> Missing(IReadOnlyList<DataGap> gaps)
    {
        var files = gaps.Count(gap => gap.WholeFile);
        if (gaps.Count > 0)
            yield return $"Balances may be wrong. Rows held back: {gaps.Count - files}. Files that could not be read: {files}. get_data_quality lists them.";
    }
}
