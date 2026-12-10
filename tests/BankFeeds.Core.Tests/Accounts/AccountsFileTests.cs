using BankFeeds.Core.Accounts;
using BankFeeds.Core.Setup;

namespace BankFeeds.Core.Tests.Accounts;

public class AccountsFileTests
{
    [Fact]
    public void Reads_each_account_and_its_bank()
    {
        var accounts = AccountsFile.Read("id,bank,opening_balance,opening_date\nlarkspur-current,Larkspur Bank,15000.50,2025-12-01\ncopperbeech-suppliers,Copperbeech Bank,-200,2026-01-15\n");

        Assert.Equal(
            [
                new Account("larkspur-current", "Larkspur Bank", 15000.50m, new DateOnly(2025, 12, 1)),
                new Account("copperbeech-suppliers", "Copperbeech Bank", -200m, new DateOnly(2026, 1, 15)),
            ],
            accounts);
    }

    [Theory]
    [InlineData("")]
    [InlineData("id,bank\nlarkspur-current,Larkspur Bank\n")]
    public void Refuses_a_header_it_does_not_expect(string csv)
    {
        var error = Assert.Throws<SetupException>(() => AccountsFile.Read(csv));

        Assert.Equal("accounts.csv should start with the header \"id,bank,opening_balance,opening_date\".", error.Message);
    }

    [Theory]
    [InlineData("larkspur-current,Larkspur Bnak,0.00,2025-12-01", "accounts.csv line 2: \"Larkspur Bnak\" is not a bank we know.")]
    [InlineData("larkspur-current,Larkspur Bank", "accounts.csv line 2 should have 4 fields, not 2.")]
    [InlineData("larkspur-current,Larkspur Bank,0.00,2025-12-01,GBP", "accounts.csv line 2 should have 4 fields, not 5.")]
    [InlineData(",Larkspur Bank,0.00,2025-12-01", "accounts.csv line 2 has no account id.")]
    [InlineData("larkspur-current,Larkspur Bank,,2025-12-01", "accounts.csv line 2: opening_balance \"\" should be pounds and pence, such as 1500.00.")]
    [InlineData("larkspur-current,Larkspur Bank,15000.505,2025-12-01", "accounts.csv line 2: opening_balance \"15000.505\" should be pounds and pence, such as 1500.00.")]
    [InlineData("larkspur-current,Larkspur Bank,\"15,000.00\",2025-12-01", "accounts.csv line 2: opening_balance \"15,000.00\" should be pounds and pence, such as 1500.00.")]
    [InlineData("larkspur-current,Larkspur Bank,0.00,01/12/2025", "accounts.csv line 2: opening_date \"01/12/2025\" is not a real date in the form yyyy-MM-dd.")]
    [InlineData("larkspur-current,Larkspur Bank,0.00,2025-12-01\nlarkspur-current,Copperbeech Bank,0.00,2025-12-01", "accounts.csv lists larkspur-current more than once.")]
    public void Refuses_an_account_it_cannot_trust(string lines, string problem)
    {
        var error = Assert.Throws<SetupException>(() => AccountsFile.Read($"id,bank,opening_balance,opening_date\n{lines}\n"));

        Assert.Equal(problem, error.Message);
    }

    [Fact]
    public void Refuses_a_statements_folder_with_no_accounts_file()
    {
        var folder = Directory.CreateTempSubdirectory("bankfeeds-");
        try
        {
            var error = Assert.Throws<SetupException>(() => AccountsFile.Load(folder.FullName));

            Assert.Equal($"There is no accounts.csv in {folder.FullName}.", error.Message);
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }
}
