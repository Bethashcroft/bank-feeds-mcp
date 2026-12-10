using BankFeeds.Core.Accounts;

namespace BankFeeds.Data.Tests;

static class TestAccounts
{
    public static readonly Account LarkspurCurrent = new("larkspur-current", "Larkspur Bank", 0.00m, new DateOnly(2026, 1, 1));
}
