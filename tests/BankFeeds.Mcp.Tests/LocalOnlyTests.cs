using System.Net;
using System.Net.Http.Json;

namespace BankFeeds.Mcp.Tests;

[Collection<OneServer>]
public class LocalOnlyTests(SeededServer server)
{
    [Theory]
    [InlineData("127.0.0.1", null, HttpStatusCode.OK)]
    [InlineData("localhost", "http://localhost:6274", HttpStatusCode.OK)]
    [InlineData("bank-feeds.example", null, HttpStatusCode.BadRequest)]
    [InlineData("127.0.0.1", "https://bank-feeds.example", HttpStatusCode.Forbidden)]
    [InlineData("127.0.0.1", "null", HttpStatusCode.Forbidden)]
    public async Task Answers_only_this_computer(string host, string? origin, HttpStatusCode expected)
    {
        using var http = new HttpClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(server.Address, McpApp.Endpoint))
        {
            Content = JsonContent.Create(new { jsonrpc = "2.0", id = 1, method = "tools/list" }),
        };
        request.Headers.Host = host;
        request.Headers.Add("Accept", "application/json, text/event-stream");
        if (origin is not null)
            request.Headers.Add("Origin", origin);

        using var response = await http.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public async Task Keeps_database_details_out_of_its_errors()
    {
        await using var app = await SeededServer.Start("Host=127.0.0.1;Port=1;Username=secret-user;Password=secret-password;Database=secret-db");
        await using var client = await SeededServer.Connect(new Uri(app.Urls.Single()));

        var result = await SeededServer.Call(client, "list_accounts");

        Assert.True(result.IsError);
        Assert.DoesNotContain("secret", SeededServer.Text(result));
        Assert.DoesNotContain("127.0.0.1", SeededServer.Text(result));
    }
}
