using System.Text.Json;
using BankFeeds.Data;
using BankFeeds.Data.Tests;
using Microsoft.AspNetCore.Builder;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Npgsql;

namespace BankFeeds.Mcp.Tests;

public sealed class SeededServer(PostgresServer postgres) : IAsyncLifetime
{
    const string Password = "reader";

    WebApplication? app;
    McpClient? client;

    public McpClient Client => client!;

    public Uri Address => new(app!.Urls.Single());

    public async ValueTask InitializeAsync()
    {
        await using var db = await postgres.NewDatabase();
        using var seed = new SeedFolder();
        await FolderImporter.Import(db, seed.Path);
        await ReaderRole.Allow(db, Password);
        var reader = new NpgsqlConnectionStringBuilder(db.ConnectionString) { Username = ReaderRole.Name, Password = Password };
        app = await Start(reader.ConnectionString);
        client = await Connect(Address);
    }

    public async ValueTask DisposeAsync()
    {
        if (client is not null)
            await client.DisposeAsync();
        if (app is not null)
            await app.DisposeAsync();
    }

    public async Task<JsonElement> Ask(string tool, params (string Name, string Value)[] arguments)
    {
        var result = await Call(Client, tool, arguments);
        Assert.False(result.IsError ?? false, Text(result));
        return result.StructuredContent!.Value;
    }

    public async Task<string> AskBadly(string tool, params (string Name, string Value)[] arguments)
    {
        var result = await Call(Client, tool, arguments);
        Assert.True(result.IsError);
        return Text(result);
    }

    public static async Task<WebApplication> Start(string connectionString)
    {
        var app = McpApp.Create(connectionString, "--urls", "http://127.0.0.1:0");
        await app.StartAsync();
        return app;
    }

    public static Task<McpClient> Connect(Uri address) =>
        McpClient.CreateAsync(new HttpClientTransport(new HttpClientTransportOptions { Endpoint = new Uri(address, McpApp.Endpoint) }));

    public static async Task<CallToolResult> Call(McpClient client, string tool, params (string Name, string Value)[] arguments) =>
        await client.CallToolAsync(tool, arguments.ToDictionary(argument => argument.Name, argument => (object?)argument.Value));

    public static string Text(CallToolResult result) => result.Content.OfType<TextContentBlock>().Single().Text;
}
