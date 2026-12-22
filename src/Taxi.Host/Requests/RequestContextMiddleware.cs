using System.Diagnostics;

namespace Taxi.Host.Requests;

/// <summary>
/// The first step of every request: it has a trace, and its language and its app are known. An
/// error of any later step is then written in the right language.
/// </summary>
internal sealed class RequestContextMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, RequestContext request)
    {
        // The server starts a trace only when somebody listens to its log.
        using var trace = Activity.Current is null ? new Activity("request").Start() : null;
        request.Read(context.Request);
        await next(context);
    }
}
