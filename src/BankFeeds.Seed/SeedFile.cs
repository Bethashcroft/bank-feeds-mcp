namespace BankFeeds.Seed;

sealed record SeedFile(string Path, string Text);

sealed record DatedLine(DateOnly Date, string Text);

sealed record StatementPeriod(string FileName, DateOnly From, DateOnly To)
{
    public bool Holds(DateOnly day) => day >= From && day <= To;
}
