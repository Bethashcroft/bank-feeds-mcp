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
        var transfers = TransferPairs.Positions(bookings);
        return [.. bookings.Select((booking, position) => new KnownBooking(booking, KindOf(booking, transfers.Contains(position))))];
    }

    static MoneyKind KindOf(Booking booking, bool isTransfer)
    {
        if (isTransfer)
            return MoneyKind.InternalTransfer;
        return booking.Amount < 0 ? MoneyKind.Spending : MoneyKind.Income;
    }
}
