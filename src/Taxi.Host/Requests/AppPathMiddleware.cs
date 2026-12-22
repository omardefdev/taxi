using Taxi.Shared.Api;

namespace Taxi.Host.Requests;

/// <summary>
/// Refuses a request to a path of the apps that does not name its app. Every path under
/// <c>/api/v1</c> is one, except the groups for the public and for outside providers, so a new
/// endpoint cannot forget the rule. A path that does not exist is answered with 404 as before.
/// </summary>
internal sealed class AppPathMiddleware(RequestDelegate next)
{
    private static readonly PathString[] Open = [ApiRoutes.Prefix + ApiRoutes.Public, ApiRoutes.Prefix + ApiRoutes.Webhooks];

    public Task InvokeAsync(HttpContext context, RequestContext request)
    {
        if (IsAppPath(context))
        {
            request.RequireApp();
        }

        return next(context);
    }

    private static bool IsAppPath(HttpContext context) =>
        context.GetEndpoint() is RouteEndpoint
        && context.Request.Path.StartsWithSegments(ApiRoutes.Prefix, StringComparison.OrdinalIgnoreCase)
        && !Array.Exists(Open, open => context.Request.Path.StartsWithSegments(open, StringComparison.OrdinalIgnoreCase));
}
