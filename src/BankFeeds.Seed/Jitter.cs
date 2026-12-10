namespace BankFeeds.Seed;

static class Jitter
{
    public static decimal Pounds(DateOnly day, int range)
    {
        var steps = (uint)(range * 200 + 1);
        var pence = (int)(Mixed((uint)day.DayNumber) % steps) - range * 100;
        return pence / 100m;
    }

    static uint Mixed(uint value)
    {
        value ^= value >> 16;
        value *= 0x7FEB352D;
        value ^= value >> 15;
        value *= 0x846CA68B;
        return value ^ (value >> 16);
    }
}
