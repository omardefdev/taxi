using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Taxi.Shared.Api;

/// <summary>The first part of every path of the interface.</summary>
public static class ApiRoutes
{
    public const string Prefix = "/api/v1";

    /// <summary>Paths that anyone may call, without a session and without the headers of an app.</summary>
    public const string Public = "/public";

    /// <summary>Paths that an outside provider calls.</summary>
    public const string Webhooks = "/webhooks";

    /// <summary>The group for the endpoints of a module. Their paths are written as in the specs, without the prefix.</summary>
    public static RouteGroupBuilder MapApi(this IEndpointRouteBuilder endpoints) => endpoints.MapGroup(Prefix);
}
