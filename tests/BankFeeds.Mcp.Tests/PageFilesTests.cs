namespace BankFeeds.Mcp.Tests;

public class PageFilesTests
{
    static readonly string Folder = Path.Combine(AppContext.BaseDirectory, "wwwroot");

    [Theory]
    [InlineData("innerHTML")]
    [InlineData("outerHTML")]
    [InlineData("insertAdjacentHTML")]
    [InlineData("document.write")]
    [InlineData("setHTML")]
    [InlineData("DOMParser")]
    [InlineData("createContextualFragment")]
    [InlineData("eval(")]
    public void Never_turns_statement_text_into_page_code(string unsafeCall)
    {
        var scripts = Directory.GetFiles(Folder, "*.js", SearchOption.AllDirectories);

        Assert.NotEmpty(scripts);
        Assert.All(scripts, script => Assert.DoesNotContain(unsafeCall, File.ReadAllText(script)));
    }

    [Fact]
    public void Says_the_data_is_fake_before_anything_else()
    {
        var page = File.ReadAllText(Path.Combine(Folder, "index.html"));

        Assert.InRange(page.IndexOf("All of this data is fake", StringComparison.Ordinal), 0, page.IndexOf("<h1", StringComparison.Ordinal));
    }

    [Fact]
    public void Runs_only_the_scripts_that_come_with_the_page()
    {
        var page = File.ReadAllText(Path.Combine(Folder, "index.html"));

        Assert.Contains("default-src 'none'; script-src 'self';", page);
        Assert.DoesNotContain("unsafe-inline", page);
    }
}
