using System.Globalization;
using System.Text.Json.Serialization;

namespace BankFeeds.Core.Definitions;

[JsonConverter(typeof(JsonStringEnumConverter<MoneyKind>))]
public enum MoneyKind
{
    [JsonStringEnumMemberName("income")]
    Income,

    [JsonStringEnumMemberName("spending")]
    Spending,

    [JsonStringEnumMemberName("internal transfer")]
    InternalTransfer,
}

public sealed record KnownBooking(Booking Booking, MoneyKind Kind)
{
    public bool IsOneSidedTransfer => Kind != MoneyKind.InternalTransfer && TransferPairs.LooksLikeOne(Booking);

    public string OneSidedWarning => string.Create(CultureInfo.InvariantCulture,
        $"\"{Booking.Description}\" on {Booking.BookedOn:yyyy-MM-dd} looks like a transfer, but its other side was not found, so it counts as {(Kind == MoneyKind.Income ? "income" : "spending")}.");

    public static IReadOnlyList<KnownBooking> Each(IReadOnlyList<Booking> bookings)
    {
        var departureOf = TransferPairs.DepartureOfEachArrival(bookings);
        var departures = departureOf.Values.ToHashSet();
        return [.. bookings.Select((booking, position) => departureOf.TryGetValue(position, out var departure)
            ? new KnownBooking(WithValueItLeftWith(booking, bookings[departure]), MoneyKind.InternalTransfer)
            : new KnownBooking(booking, KindOf(booking, departures.Contains(position))))];
    }

    public static decimal Total(IEnumerable<KnownBooking> rows, MoneyKind kind) =>
        rows.Where(row => row.Kind == kind).Sum(row => row.Booking.AmountGbp);

    static Booking WithValueItLeftWith(Booking arrival, Booking departure) => arrival with { AmountGbp = -departure.AmountGbp };

    static MoneyKind KindOf(Booking booking, bool isTransfer)
    {
        if (isTransfer)
            return MoneyKind.InternalTransfer;
        return booking.Amount < 0 ? MoneyKind.Spending : MoneyKind.Income;
    }
}
