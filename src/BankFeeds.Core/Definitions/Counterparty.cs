using System.Text.RegularExpressions;

namespace BankFeeds.Core.Definitions;

public static partial class Counterparty
{
    public static string Of(string description)
    {
        var oneSpaced = Spaces().Replace(description.Trim(), " ").ToUpperInvariant();
        return Reference().Replace(PaymentType().Replace(oneSpaced, ""), "");
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();

    [GeneratedRegex("^(FASTER PAYMENT|CARD PAYMENT|STANDING ORDER|DIRECT DEBIT|BACS)( FROM| TO)? ")]
    private static partial Regex PaymentType();

    [GeneratedRegex(@"[ ,(-]+(INVOICE|INV|REFERENCE|REF|BATCH|PAYOUT)( NO| NUMBER)?([ .:#-]+\S*\d|\d).*$")]
    private static partial Regex Reference();
}
