using BankFeeds.Core.Accounts;
using BankFeeds.Core.Setup;

namespace BankFeeds.Core.Tests.Accounts;

public class AccountsFileTests
{
    [Fact]
    public void Reads_each_account_and_its_bank()
    {
        var accounts = AccountsFile.Read("id,bank\nlarkspur-current,Larkspur Bank\ncopperbeech-suppliers,Copperbeech Bank\n");

        Assert.Equal([new Account("larkspur-current", "Larkspur Bank"), new Account("copperbeech-suppliers", "Copperbeech Bank")], accounts);
    }

    [Theory]
    [InlineData("", "accounts.csv should start with the header \"id,bank\".")]
    [InlineData("name,bank\nlarkspur-current,Larkspur Bank\n", "accounts.csv should start with the header \"id,bank\".")]
    [InlineData("id,bank\nlarkspur-current,Larkspur Bnak\n", "accounts.csv line 2: \"Larkspur Bnak\" is not a bank we know.")]
    [InlineData("id,bank\nlarkspur-current\n", "accounts.csv line 2 should have 2 fields, not 1.")]
    [InlineData("id,bank\nlarkspur-current,Larkspur Bank,Copperbeech Bank\n", "accounts.csv line 2 should have 2 fields, not 3.")]
    [InlineData("id,bank\n,Larkspur Bank\n", "accounts.csv line 2 has no account id.")]
    [InlineData("id,bank\nlarkspur-current,Larkspur Bank\nlarkspur-current,Copperbeech Bank\n", "accounts.csv lists larkspur-current more than once.")]
    public void Refuses_an_accounts_file_it_cannot_trust(string csv, string problem)
    {
        var error = Assert.Throws<SetupException>(() => AccountsFile.Read(csv));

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
