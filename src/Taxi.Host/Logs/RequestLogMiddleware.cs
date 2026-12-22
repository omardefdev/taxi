using Taxi.Host.Requests;
using Taxi.Shared.Requests;

namespace Taxi.Host.Logs;

/// <summary>
/// Writes one line per request. It names the template of the route and never the address, because
/// the address and its query string can hold personal data.
/// </summary>
internal sealed partial class RequestLogMiddleware(RequestDelegate next, TimeProvider clock, ILogger<RequestLogMiddleware> logger)
{
    private const string Nothing = "none";

    private static readonly string[] KnownMethods =
        [HttpMethods.Get, HttpMethods.Head, HttpMethods.Post, HttpMethods.Put, HttpMethods.Patch, HttpMethods.Delete, HttpMethods.Options];

    public async Task InvokeAsync(HttpContext context, RequestContext request)
    {
        var start = clock.GetTimestamp();
        // Routing has run, and a later step may change the endpoint.
        var route = (context.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText ?? Nothing;
        var status = StatusCodes.Status500InternalServerError;
        try
        {
            await next(context);
            status = context.Response.StatusCode;
        }
        finally
        {
            Write(context, request, route, status, clock.GetElapsedTime(start));
        }
    }

    private void Write(HttpContext context, RequestContext request, string route, int status, TimeSpan duration)
    {
        var method = Array.Find(KnownMethods, known => HttpMethods.Equals(known, context.Request.Method)) ?? "other";
        var app = request.App is { } sender ? AppHeaders.NameOf(sender.App) : Nothing;
        var version = request.App?.Version.ToString() ?? Nothing;
        var platform = request.App is { } client ? AppHeaders.NameOf(client.Platform) : Nothing;
        var language = request.Language == Language.English ? "en" : "ar";
        LogRequest(logger, method, route, status, (long)duration.TotalMilliseconds, app, version, platform, language);
    }

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "{Method} {Route} {Status} in {DurationMs} ms, app {App} {AppVersion} {Platform}, language {Language}")]
    private static partial void LogRequest(
        ILogger logger,
        string method,
        string route,
        int status,
        long durationMs,
        string app,
        string appVersion,
        string platform,
        string language);
}
