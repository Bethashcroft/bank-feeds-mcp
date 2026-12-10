using BankFeeds.Seed;

if (args.Length != 1)
{
    Console.Error.WriteLine("Usage: BankFeeds.Seed <statements folder>");
    return 1;
}

Seeder.Write(args[0]);
Console.WriteLine($"Wrote a year of fake Hollowmere Bakery statements to {args[0]}.");
return 0;
