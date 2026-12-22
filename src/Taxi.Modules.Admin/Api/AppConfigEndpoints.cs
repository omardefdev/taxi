using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Taxi.Modules.Admin.Application;
using Taxi.Shared.Api;
using Taxi.Shared.Requests;

namespace Taxi.Modules.Admin.Api;

/// <summary>The settings for the apps (C-12 section 7).</summary>
internal static class AppConfigEndpoints
{
    public static void MapAppConfig(this IEndpointRouteBuilder endpoints) => endpoints.MapApi()
        .MapGet(ApiRoutes.Public + "/app-config", async (IRequestContext request, AppConfigQuery query, CancellationToken cancellationToken) =>
            TypedResults.Ok(await query.GetAsync(request.RequireApp(), cancellationToken)))
        .RequireAppHeaders()
        .WithName("GetAppConfig")
        .WithSummary("The settings, the feature flags and the minimum version for the app that asks. An old app is never refused here.");
}
