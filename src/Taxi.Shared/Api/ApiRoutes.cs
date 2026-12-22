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

    /// <summary>Paths with which a session begins and is renewed. An endpoint there says so when it needs a session.</summary>
    public const string Auth = "/auth";

    /// <summary>Paths of the signed-in rider.</summary>
    public const string Rider = "/rider";

    /// <summary>Paths of the signed-in driver.</summary>
    public const string Driver = "/driver";

    /// <summary>The group for the endpoints of a module. Their paths are written as in the specs, without the prefix.</summary>
    public static RouteGroupBuilder MapApi(this IEndpointRouteBuilder endpoints) => endpoints.MapGroup(Prefix);

    /// <summary>
    /// Asks for the headers of the app on a path outside the paths of the apps. The version is not
    /// compared with the minimum there.
    /// </summary>
    public static TBuilder RequireAppHeaders<TBuilder>(this TBuilder endpoints)
        where TBuilder : IEndpointConventionBuilder => endpoints.WithMetadata(new RequiredAppHeaders());
}

/// <summary>The mark of an endpoint that needs the headers of the app, although its group does not.</summary>
public sealed record RequiredAppHeaders;
