using BankFeeds.Data;
using ModelContextProtocol;
using Npgsql;

namespace BankFeeds.Mcp.Page;

static class BankFeedPage
{
    const string FiguresFile = "/figures.json";

    public static void ServePage(this WebApplication app)
    {
        app.UseDefaultFiles();
        app.UseStaticFiles();
        app.MapGet(FiguresFile, async (NpgsqlDataSource db) => Results.Json(await ReadFigures(db), McpJsonUtilities.DefaultOptions));
    }

    static async Task<PageFigures> ReadFigures(NpgsqlDataSource db) =>
        PageFigures.For(await LedgerReader.Read(db), await DataQualityReader.Read(db));
}
