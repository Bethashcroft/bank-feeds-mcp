using BankFeeds.Core.Definitions;

namespace BankFeeds.Core.Tests.Definitions;

public class MoneyKindTests
{
    [Fact]
    public void Money_in_from_outside_is_income_and_money_out_is_spending()
    {
        Assert.Equal([MoneyKind.Income, MoneyKind.Spending], KindsOf(
            Booked("current", 5, 3800m, "FASTER PAYMENT FROM OAKFIELD CAFES"),
            Booked("current", 6, -4.20m, "CARD PAYMENT TO BEAN THERE COFFEE")));
    }

    [Theory]
    [InlineData(10, 10)]
    [InlineData(10, 12)]
    [InlineData(12, 10)]
    public void Money_moved_between_own_accounts_within_two_days_is_neither(int leftOn, int arrivedOn)
    {
        Assert.Equal([MoneyKind.InternalTransfer, MoneyKind.InternalTransfer], KindsOf(
            Booked("current", leftOn, -6500m, "TRANSFER TO COPPERBEECH"),
            Booked("suppliers", arrivedOn, 6500m, "Transfer from Larkspur")));
    }

    [Theory]
    [InlineData("suppliers", 13, "6500.00", "GBP", "TRANSFER FROM LARKSPUR")]
    [InlineData("suppliers", 10, "6500.01", "GBP", "TRANSFER FROM LARKSPUR")]
    [InlineData("suppliers", 10, "6500.00", "EUR", "TRANSFER FROM LARKSPUR")]
    [InlineData("suppliers", 10, "6500.00", "GBP", "FASTER PAYMENT FROM OAKFIELD CAFES")]
    [InlineData("suppliers", 10, "6500.00", "GBP", "TRANSFERWELL LTD INVOICE 12")]
    [InlineData("current", 10, "6500.00", "GBP", "TRANSFER FROM LARKSPUR")]
    public void A_near_miss_is_not_a_transfer(string account, int day, string amount, string currency, string description)
    {
        Assert.Equal([MoneyKind.Spending, MoneyKind.Income], KindsOf(
            Booked("current", 10, -6500m, "TRANSFER TO COPPERBEECH"),
            Booked(account, day, decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture), description, currency)));
    }

    [Fact]
    public void One_arrival_matches_only_one_of_two_equal_transfers()
    {
        Assert.Equal([MoneyKind.InternalTransfer, MoneyKind.Spending, MoneyKind.InternalTransfer], KindsOf(
            Booked("current", 10, -500m, "TRANSFER TO COPPERBEECH"),
            Booked("current", 11, -500m, "TRANSFER TO COPPERBEECH"),
            Booked("suppliers", 11, 500m, "TRANSFER FROM LARKSPUR")));
    }

    [Fact]
    public void Two_equal_transfers_close_together_both_find_their_other_side()
    {
        Assert.Equal(Enumerable.Repeat(MoneyKind.InternalTransfer, 4), KindsOf(
            Booked("current", 12, -500m, "TRANSFER TO COPPERBEECH"),
            Booked("current", 13, -500m, "TRANSFER TO COPPERBEECH"),
            Booked("suppliers", 10, 500m, "TRANSFER FROM LARKSPUR"),
            Booked("suppliers", 13, 500m, "TRANSFER FROM LARKSPUR")));
    }

    [Fact]
    public void Money_passed_through_three_accounts_in_a_day_is_two_transfers()
    {
        Assert.Equal(Enumerable.Repeat(MoneyKind.InternalTransfer, 4), KindsOf(
            Booked("suppliers", 10, 6500m, "TRANSFER FROM LARKSPUR"),
            Booked("takings", 10, -6500m, "TRANSFER TO LARKSPUR"),
            Booked("current", 10, 6500m, "TRANSFER FROM HARBOURLINE"),
            Booked("current", 10, -6500m, "TRANSFER TO COPPERBEECH")));
    }

    static IEnumerable<MoneyKind> KindsOf(params Booking[] bookings) =>
        KnownBooking.Each(bookings).Select(known => known.Kind);

    static Booking Booked(string account, int day, decimal amount, string description, string currency = "GBP") =>
        new(account, new DateOnly(2026, 3, day), amount, currency, amount, description);
}
