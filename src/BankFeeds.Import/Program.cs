using BankFeeds.Core.Reports;
using BankFeeds.Core.Setup;
using BankFeeds.Data;
using Npgsql;

if (args.Length != 1)
{
    Console.Error.WriteLine("Usage: BankFeeds.Import <statements folder>");
    return 1;
}

var connectionString = Environment.GetEnvironmentVariable("BANKFEEDS_DB");
if (string.IsNullOrWhiteSpace(connectionString))
{
    Console.Error.WriteLine("Set BANKFEEDS_DB to a Postgres connection string.");
    return 1;
}

await using var db = NpgsqlDataSource.Create(connectionString);
await Migrator.Run(db);
if (Environment.GetEnvironmentVariable("BANKFEEDS_READER_PASSWORD") is { Length: > 0 } readerPassword)
    await ReaderRole.Allow(db, readerPassword);
try
{
    foreach (var record in await FolderImporter.Import(db, args[0]))
        Console.WriteLine(record);
    Console.WriteLine();
    foreach (var line in CashFlowTable.Lines(await CashFlowReader.ByMonth(db)))
        Console.WriteLine(line);
}
catch (SetupException problem)
{
    Console.Error.WriteLine(problem.Message);
    return 1;
}
return 0;
