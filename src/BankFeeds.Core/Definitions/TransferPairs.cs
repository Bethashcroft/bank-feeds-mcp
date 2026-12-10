using System.Text.RegularExpressions;

namespace BankFeeds.Core.Definitions;

public sealed partial class TransferPairs
{
    const int MostDaysApart = 2;

    readonly IReadOnlyList<Booking> bookings;
    readonly List<int> arrivals;
    readonly Dictionary<int, int> departureOf = [];

    TransferPairs(IReadOnlyList<Booking> bookings)
    {
        this.bookings = bookings;
        arrivals = TransfersInDateOrder(amount => amount > 0);
        foreach (var departure in TransfersInDateOrder(amount => amount < 0))
            FindArrivalFor(departure, []);
    }

    public static IReadOnlySet<int> Positions(IReadOnlyList<Booking> bookings)
    {
        var pairs = new TransferPairs(bookings).departureOf;
        return new HashSet<int>([.. pairs.Keys, .. pairs.Values]);
    }

    public static bool LooksLikeOne(Booking booking) => TransferWord().IsMatch(booking.Description);

    List<int> TransfersInDateOrder(Func<decimal, bool> direction) =>
    [
        .. Enumerable.Range(0, bookings.Count)
            .Where(position => direction(bookings[position].Amount) && LooksLikeOne(bookings[position]))
            .OrderBy(position => bookings[position].BookedOn),
    ];

    bool FindArrivalFor(int departure, HashSet<int> alreadyTried)
    {
        foreach (var arrival in arrivals.Where(arrival => AreTwoSidesOfOne(bookings[departure], bookings[arrival])))
        {
            if (alreadyTried.Add(arrival) && IsFreeOrCanBeFreed(arrival, alreadyTried))
            {
                departureOf[arrival] = departure;
                return true;
            }
        }
        return false;
    }

    bool IsFreeOrCanBeFreed(int arrival, HashSet<int> alreadyTried) =>
        !departureOf.TryGetValue(arrival, out var earlierDeparture) || FindArrivalFor(earlierDeparture, alreadyTried);

    static bool AreTwoSidesOfOne(Booking left, Booking arrived) =>
        left.AccountId != arrived.AccountId
        && left.Currency == arrived.Currency
        && left.Amount == -arrived.Amount
        && Math.Abs(left.BookedOn.DayNumber - arrived.BookedOn.DayNumber) <= MostDaysApart;

    [GeneratedRegex(@"\bTRANSFER\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex TransferWord();
}
