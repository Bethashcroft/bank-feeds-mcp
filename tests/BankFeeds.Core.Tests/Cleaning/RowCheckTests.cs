using BankFeeds.Core.Cleaning;

namespace BankFeeds.Core.Tests.Cleaning;

public class RowCheckTests
{
    public static TheoryData<string, decimal> AmountsWithThousands => new()
    {
        { "1,234.56", 1234.56m },
        { "-12,345,678.90", -12345678.90m },
        { "1234.56", 1234.56m },
        { "4.200", 4.20m },
    };

    [Fact]
    public void Refuses_text_longer_than_any_real_bank_description()
    {
        var justFits = new RowCheck();
        var tooLong = new RowCheck();

        justFits.Text("Description", new string('A', 500));
        tooLong.Text("Description", new string('A', 501));

        Assert.True(justFits.Passed);
        Assert.Equal("Description is longer than 500 characters.", tooLong.Problems);
    }

    [Fact]
    public void Refuses_a_fraction_of_a_penny_too_small_for_a_decimal_to_hold()
    {
        var check = new RowCheck();

        check.Amount("Amount", "4.20000000000000000000000000001");

        Assert.Equal("Amount \"4.20000000000000000000000000001\" has a fraction of a penny.", check.Problems);
    }

    [Theory]
    [InlineData("-4,20")]
    [InlineData("4,2,0")]
    [InlineData("1,23.45")]
    [InlineData("12,3456.00")]
    public void Refuses_an_amount_with_a_comma_out_of_place(string text)
    {
        var check = new RowCheck();

        check.Amount("Amount", text);

        Assert.Equal($"Amount \"{text}\" is not a number.", check.Problems);
    }

    [Theory]
    [MemberData(nameof(AmountsWithThousands))]
    public void Reads_an_amount_with_commas_between_thousands(string text, decimal expected)
    {
        var check = new RowCheck();

        var amount = check.Amount("Amount", text);

        Assert.True(check.Passed);
        Assert.Equal(expected, amount);
    }
}
