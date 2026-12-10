using BankFeeds.Core.Definitions;

namespace BankFeeds.Core.Tests.Definitions;

public class GlossaryTests
{
    [Fact]
    public void Explains_every_term_the_answers_use()
    {
        Assert.Equal(
            ["income", "spending", "internal transfer", "cash", "month-end", "currency", "this month and last quarter", "held-back row", "duplicate", "customer or supplier name", "cash falling", "late payment", "new large supplier"],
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
        Assert.Contains($"{SignalLimits.CashFallPercent}% or more", MeaningOf("cash falling"));
        Assert.Contains("or by any amount if there was no cash to begin with", MeaningOf("cash falling"));
        Assert.Contains($"within {SignalLimits.MostDaysLate} days of the usual date", MeaningOf("late payment"));
        Assert.Contains($"at least {SignalLimits.LargeSupplierPercent}%", MeaningOf("new large supplier"));
        Assert.Contains("a refund to a customer does not count", MeaningOf("new large supplier"));
        Assert.Contains("keeps the value in pounds it left with", MeaningOf("internal transfer"));
    }

    static string MeaningOf(string term) => Glossary.All.Single(definition => definition.Term == term).Meaning;
}
