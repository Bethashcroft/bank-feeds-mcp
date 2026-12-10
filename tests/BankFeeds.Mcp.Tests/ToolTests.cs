using System.Text.Json;
using BankFeeds.Core.Definitions;

namespace BankFeeds.Mcp.Tests;

[Collection<OneServer>]
public class ToolTests(SeededServer server)
{
    [Fact]
    public async Task Offers_four_tools_that_only_read()
    {
        var tools = await server.Client.ListToolsAsync(cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(["get_cash_flow", "get_data_quality", "get_definitions", "list_accounts"], tools.Select(tool => tool.Name).Order());
        Assert.All(tools, tool => Assert.True(tool.ProtocolTool.Annotations?.ReadOnlyHint));
        Assert.All(tools, tool => Assert.NotNull(tool.ProtocolTool.OutputSchema));
    }

    [Fact]
    public void Tells_claude_to_pass_on_dates_and_warnings()
    {
        Assert.Contains("Always say which dates an answer covers, and pass on its warnings.", server.Client.ServerInstructions);
        Assert.Equal("bank-feeds", server.Client.ServerInfo?.Name);
    }

    [Fact]
    public async Task Shows_how_cash_moved_last_quarter()
    {
        var answer = await server.Ask("get_cash_flow", ("from", "2026-07"), ("to", "2026-09"));

        Assert.Equal("GBP 2026-07-01 2026-09-30", $"{answer.GetProperty("currency")} {answer.GetProperty("from")} {answer.GetProperty("to")}");
        Assert.Equal([37397.12m, 64217.81m, 59975.64m, 4242.17m, 41639.29m], Figures(answer.GetProperty("total")));
        Assert.Equal(["2026-07-31", "2026-08-31", "2026-09-30"], answer.GetProperty("months").EnumerateArray().Select(month => month.GetProperty("monthEnd").ToString()));
        Assert.Equal([38823.48m, 23568.41m, 17892.20m, 5676.21m, 44499.69m], Figures(answer.GetProperty("months")[1].GetProperty("figures")));
        Assert.Equal(
            [
                "31 Aug 2026: 1 row was held back from larkspur-current/2026-08.csv.",
                "30 Sep 2026: 1 row was held back from copperbeech-suppliers/2026-09.csv.",
                "From July 2026, cash also carries over anything missing from earlier months.",
            ],
            Texts(answer, "warnings"));
    }

    [Fact]
    public async Task Shows_the_whole_year_when_no_months_are_given()
    {
        var answer = await server.Ask("get_cash_flow");

        Assert.Equal("2025-12-01 2026-11-30", $"{answer.GetProperty("from")} {answer.GetProperty("to")}");
        Assert.Equal(12, answer.GetProperty("months").GetArrayLength());
        Assert.Equal((18000m, 22996.76m), (Figures(answer.GetProperty("total"))[0], Figures(answer.GetProperty("total"))[4]));
    }

    [Fact]
    public async Task Says_when_part_of_what_was_asked_for_is_not_loaded()
    {
        var answer = await server.Ask("get_cash_flow", ("from", "2026-11"), ("to", "2027-02"));

        Assert.Equal("2026-11-01 2026-11-30", $"{answer.GetProperty("from")} {answer.GetProperty("to")}");
        Assert.Contains("There are no figures after November 2026.", Texts(answer, "warnings"));
    }

    [Theory]
    [InlineData("July", "2026-09", "from should be a month such as 2026-07, not \"July\".")]
    [InlineData("2026-07", "2026-13", "to should be a month such as 2026-07, not \"2026-13\".")]
    [InlineData("2026-09", "2026-07", "from (2026-09) is after to (2026-07).")]
    [InlineData("2027-01", "2027-03", "There is no cash flow for those months. The figures run from December 2025 to November 2026.")]
    public async Task Explains_what_was_wrong_with_the_months(string from, string to, string problem)
    {
        Assert.Contains(problem, await server.AskBadly("get_cash_flow", ("from", from), ("to", to)));
    }

    [Theory]
    [InlineData("get_cash_flow")]
    [InlineData("list_accounts")]
    [InlineData("get_data_quality")]
    [InlineData("get_definitions")]
    public async Task Says_which_dates_this_month_and_last_quarter_mean(string tool)
    {
        var dates = (await server.Ask(tool)).GetProperty("dates");

        Assert.Equal("2026-11-30", dates.GetProperty("latestDate").ToString());
        Assert.Equal("2026-11-01 2026-11-30", $"{dates.GetProperty("thisMonth").GetProperty("from")} {dates.GetProperty("thisMonth").GetProperty("to")}");
        Assert.Equal("2026-07-01 2026-09-30", $"{dates.GetProperty("lastQuarter").GetProperty("from")} {dates.GetProperty("lastQuarter").GetProperty("to")}");
    }

    [Fact]
    public async Task Lists_each_account_with_balances_that_add_up_to_the_closing_cash()
    {
        var answer = await server.Ask("list_accounts");
        var accounts = answer.GetProperty("accounts").EnumerateArray().ToList();

        Assert.Equal(["copperbeech-suppliers", "harbourline-takings", "larkspur-current"], accounts.Select(account => account.GetProperty("id").ToString()));
        Assert.Equal([11330.56m, 1910.27m, 9755.93m], accounts.Select(account => account.GetProperty("balance").GetDecimal()));
        Assert.Equal(22996.76m, answer.GetProperty("totalBalance").GetDecimal());
        Assert.Equal(736, accounts.Sum(account => account.GetProperty("transactions").GetInt32()));
        Assert.Equal("2025-12-01 2026-11-30", $"{answer.GetProperty("from")} {answer.GetProperty("to")}");
        Assert.Equal(["Balances may be wrong. Rows held back: 11. Files that could not be read: 0. get_data_quality lists them."], Texts(answer, "warnings"));
    }

    [Fact]
    public async Task Accounts_for_every_row_and_says_why_some_were_held_back()
    {
        var answer = await server.Ask("get_data_quality");
        var statements = answer.GetProperty("statements");
        int Count(string name) => statements.GetProperty(name).GetInt32();

        Assert.Equal((36, 736, 11), (Count("filesLoaded"), Count("rowsLoaded"), Count("rowsHeldBack")));
        Assert.Equal(Count("rowsRead"), Count("rowsLoaded") + Count("rowsDuplicate") + Count("rowsHeldBack"));
        Assert.Equal(11, statements.GetProperty("heldBackRows").GetArrayLength());
        Assert.All(statements.GetProperty("heldBackRows").EnumerateArray(), row => Assert.NotEqual("", row.GetProperty("reason").ToString()));
        Assert.Equal("2025-12-01 2026-11-30", $"{answer.GetProperty("from")} {answer.GetProperty("to")}");
    }

    [Fact]
    public async Task Gives_the_definitions_the_code_uses()
    {
        var definitions = (await server.Ask("get_definitions")).GetProperty("definitions").EnumerateArray();

        Assert.Equal(Glossary.All, definitions.Select(definition => new Definition(definition.GetProperty("term").ToString(), definition.GetProperty("meaning").ToString())));
    }

    static decimal[] Figures(JsonElement figures) =>
        [.. new[] { "opening", "income", "spending", "net", "closing" }.Select(name => figures.GetProperty(name).GetDecimal())];

    static IEnumerable<string> Texts(JsonElement answer, string name) => answer.GetProperty(name).EnumerateArray().Select(text => text.ToString());
}
