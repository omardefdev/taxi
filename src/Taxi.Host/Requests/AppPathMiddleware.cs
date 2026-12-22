using Taxi.Host.Errors;
using Taxi.Shared.Api;
using Taxi.Shared.Errors;
using Taxi.Shared.Settings;

namespace Taxi.Host.Requests;

/// <summary>
/// Refuses a request to a path of the apps that does not name its app, or whose app is below the
/// minimum version. Every path under <c>/api/v1</c> is a path of the apps, except the groups for the
/// public and for outside providers, so a new endpoint cannot forget the rules. A path that does
/// not exist is answered with 404 as before.
/// </summary>
internal sealed class AppPathMiddleware(RequestDelegate next, ISettings settings, ProblemWriter problems)
{
    private static readonly PathString[] Open = [ApiRoutes.Prefix + ApiRoutes.Public, ApiRoutes.Prefix + ApiRoutes.Webhooks];

    public async Task InvokeAsync(HttpContext context, RequestContext request)
    {
        if (context.GetEndpoint()?.Metadata.GetMetadata<RequiredAppHeaders>() is not null)
        {
            request.RequireApp();
        }

        if (context.GetEndpoint() is RouteEndpoint && IsAppPath(context.Request.Path))
        {
            var update = await settings.GetAppUpdateAsync(request.RequireApp(), context.RequestAborted);
            if (update.Required)
            {
                await problems.WriteAsync(context, ProblemWriter.Describe(context, CommonErrors.AppUpdateRequired) with
                {
                    MinimumVersion = update.MinimumVersion.ToString(),
                    DownloadUrl = update.DownloadUrl,
                });
                return;
            }
        }

        await next(context);
    }

    /// <summary>Whether a path belongs to the apps.</summary>
    public static bool IsAppPath(PathString path) =>
        path.StartsWithSegments(ApiRoutes.Prefix, StringComparison.OrdinalIgnoreCase)
        && !Array.Exists(Open, open => path.StartsWithSegments(open, StringComparison.OrdinalIgnoreCase));
}
