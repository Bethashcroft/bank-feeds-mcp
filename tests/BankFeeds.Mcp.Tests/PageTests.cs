using System.Net;
using System.Text.Json;

namespace BankFeeds.Mcp.Tests;

[Collection<OneServer>]
public class PageTests(SeededServer server)
{
    [Fact]
    public async Task Opens_a_page_that_says_the_data_is_fake()
    {
        var page = await Get("/");

        Assert.Contains("All of this data is fake", page);
    }

    [Fact]
    public async Task Shows_the_same_figures_claude_is_given()
    {
        var page = await Figures();

        var months = page.GetProperty("months").EnumerateArray().ToList();
        Assert.Equal(12, months.Count);
        foreach (var month in months)
        {
            var name = month.GetProperty("month").GetString()![..7];
            Same(await server.Ask("get_cash_flow", ("from", name), ("to", name)), month.GetProperty("cash"));
            Same(await server.Ask("get_signals", ("month", name)), month.GetProperty("signals"));
            Same(await server.Ask("get_transactions", ("from", name), ("to", name)), month.GetProperty("transactions"));
        }
        Same(await server.Ask("get_data_quality"), page.GetProperty("dataQuality"));
        Same(await server.Ask("get_definitions"), page.GetProperty("definitions"));
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/figures.json")]
    public async Task Refuses_other_websites(string path)
    {
        using var http = new HttpClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(server.Address, path));
        request.Headers.Add("Origin", "https://bank-feeds.example");

        using var response = await http.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    static void Same(JsonElement expected, JsonElement actual) =>
        Assert.True(JsonElement.DeepEquals(expected, actual), $"Expected {expected}{Environment.NewLine}but the page has {actual}");

    async Task<JsonElement> Figures()
    {
        using var figures = JsonDocument.Parse(await Get("/figures.json"));
        return figures.RootElement.Clone();
    }

    async Task<string> Get(string path)
    {
        using var http = new HttpClient();
        return await http.GetStringAsync(new Uri(server.Address, path), TestContext.Current.CancellationToken);
    }
}
