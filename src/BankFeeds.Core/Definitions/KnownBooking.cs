namespace BankFeeds.Core.Definitions;

public enum MoneyKind
{
    Income,
    Spending,
    InternalTransfer,
}

public sealed record KnownBooking(Booking Booking, MoneyKind Kind)
{
    public bool IsOneSidedTransfer => Kind != MoneyKind.InternalTransfer && TransferPairs.LooksLikeOne(Booking);

    public static IReadOnlyList<KnownBooking> Each(IReadOnlyList<Booking> bookings)
    {
        var departureOf = TransferPairs.DepartureOfEachArrival(bookings);
        var departures = departureOf.Values.ToHashSet();
        return [.. bookings.Select((booking, position) => departureOf.TryGetValue(position, out var departure)
            ? new KnownBooking(WithValueItLeftWith(booking, bookings[departure]), MoneyKind.InternalTransfer)
            : new KnownBooking(booking, KindOf(booking, departures.Contains(position))))];
    }

    static Booking WithValueItLeftWith(Booking arrival, Booking departure) => arrival with { AmountGbp = -departure.AmountGbp };

    static MoneyKind KindOf(Booking booking, bool isTransfer)
    {
        if (isTransfer)
            return MoneyKind.InternalTransfer;
        return booking.Amount < 0 ? MoneyKind.Spending : MoneyKind.Income;
    }
}
