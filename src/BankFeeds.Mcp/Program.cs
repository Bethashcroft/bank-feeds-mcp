using BankFeeds.Mcp;

var connectionString = Environment.GetEnvironmentVariable("BANKFEEDS_DB");
if (string.IsNullOrWhiteSpace(connectionString))
{
    Console.Error.WriteLine("Set BANKFEEDS_DB to a Postgres connection string.");
    return 1;
}

await McpApp.Create(connectionString, args).RunAsync();
return 0;
