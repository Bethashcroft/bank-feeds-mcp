using Microsoft.AspNetCore.HostFiltering;

namespace BankFeeds.Mcp;

static class LocalOnly
{
    public static void AllowOnlyLocalHosts(this IServiceCollection services) =>
        services.Configure<HostFilteringOptions>(options => options.AllowedHosts = ["localhost", "127.0.0.1", "[::1]"]);

    public static void RefuseOtherWebsites(this WebApplication app) =>
        app.Use((context, next) => CameFromAnotherWebsite(context.Request) ? Refuse(context.Response) : next(context));

    static bool CameFromAnotherWebsite(HttpRequest request) =>
        request.Headers.Origin.Any(origin => !(Uri.TryCreate(origin, UriKind.Absolute, out var site) && site.IsLoopback));

    static Task Refuse(HttpResponse response)
    {
        response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    }
}
