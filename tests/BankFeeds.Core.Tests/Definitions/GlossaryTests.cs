using BankFeeds.Core.Definitions;

namespace BankFeeds.Core.Tests.Definitions;

public class GlossaryTests
{
    [Fact]
    public void Explains_every_term_the_answers_use()
    {
        Assert.Equal(
            ["income", "spending", "internal transfer", "cash", "month-end", "currency", "this month and last quarter", "held-back row", "duplicate"],
            Glossary.All.Select(definition => definition.Term));
        Assert.All(Glossary.All, definition => Assert.EndsWith(".", definition.Meaning));
    }

    [Fact]
    public void Says_income_is_cash_received_including_vat()
    {
        Assert.Contains("cash received, including VAT", MeaningOf("income"));
        Assert.Contains("cash paid, including VAT", MeaningOf("spending"));
    }

    [Fact]
    public void Takes_its_numbers_from_the_rules_themselves()
    {
        Assert.Contains($"at most {TransferPairs.MostDaysApart} days apart", MeaningOf("internal transfer"));
        Assert.Contains(Currency.Reporting, MeaningOf("currency"));
        Assert.Contains("keeps the value in pounds it left with", MeaningOf("internal transfer"));
    }

    static string MeaningOf(string term) => Glossary.All.Single(definition => definition.Term == term).Meaning;
}
