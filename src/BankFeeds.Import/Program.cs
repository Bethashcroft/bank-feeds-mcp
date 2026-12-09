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
foreach (var record in await FolderImporter.Import(db, args[0]))
    Console.WriteLine(record);
return 0;
