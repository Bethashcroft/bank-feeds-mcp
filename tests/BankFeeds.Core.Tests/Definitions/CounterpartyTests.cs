using BankFeeds.Core.Definitions;

namespace BankFeeds.Core.Tests.Definitions;

public class CounterpartyTests
{
    [Theory]
    [InlineData("FASTER PAYMENT FROM OAKFIELD CAFES, INV 1046", "OAKFIELD CAFES")]
    [InlineData("Faster Payment From  Oakfield Cafes INV1047", "OAKFIELD CAFES")]
    [InlineData("OAKFIELD CAFES INVOICE 1046", "OAKFIELD CAFES")]
    [InlineData("OAKFIELD CAFES INV-1046", "OAKFIELD CAFES")]
    [InlineData("OAKFIELD CAFES INV: 1046", "OAKFIELD CAFES")]
    [InlineData("OAKFIELD CAFES - INV NO. 1046", "OAKFIELD CAFES")]
    [InlineData("OAKFIELD CAFES (INV 1046)", "OAKFIELD CAFES")]
    [InlineData("OAKFIELD CAFES REFERENCE AB1046", "OAKFIELD CAFES")]
    [InlineData("FROZEN BATCHES 24 LTD", "FROZEN BATCHES 24 LTD")]
    [InlineData("CARD PAYMENT TO BEAN THERE COFFEE", "BEAN THERE COFFEE")]
    [InlineData("STANDING ORDER TO ASHGROVE ESTATES", "ASHGROVE ESTATES")]
    [InlineData("DIRECT DEBIT BRIGHTWATT ENERGY", "BRIGHTWATT ENERGY")]
    [InlineData("BACS PAYROLL HOLLOWMERE STAFF", "PAYROLL HOLLOWMERE STAFF")]
    [InlineData("CARD SALES BATCH 260214 LATE", "CARD SALES")]
    [InlineData("GREYSTONE OVENS LTD", "GREYSTONE OVENS LTD")]
    [InlineData("HMRC VAT", "HMRC VAT")]
    [InlineData("SMITH INV TRUST", "SMITH INV TRUST")]
    [InlineData("REFRIGERATION 24 LTD", "REFRIGERATION 24 LTD")]
    [InlineData("DIRECT DEBIT", "DIRECT DEBIT")]
    public void Is_the_name_without_the_payment_type_or_reference(string description, string name)
    {
        Assert.Equal(name, Counterparty.Of(description));
    }
}
