using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Taxi.Modules.Catalog.Application;
using Taxi.Modules.Catalog.Application.Search;
using Taxi.Shared.Api;
using Taxi.Shared.Errors;
using Taxi.Shared.Maps;
using Taxi.Shared.Primitives;
using Taxi.Shared.Requests;

namespace Taxi.Modules.Catalog.Api;

/// <summary>A route by car.</summary>
internal sealed class RouteFound
{
    public required int DistanceMetres { get; init; }

    /// <summary>The time without traffic.</summary>
    public required int DurationSeconds { get; init; }

    /// <summary>The whole way as an encoded polyline with six decimals.</summary>
    public required string Line { get; init; }
}

/// <summary>
/// What the apps ask about the map (F-03, F-04). The paths are open to riders and drivers with a
/// session. A query holds the text of a search and places of a person, so nothing of it is written
/// anywhere.
/// </summary>
internal static class MapEndpoints
{
    public static void MapMaps(this IEndpointRouteBuilder endpoints)
    {
        var maps = endpoints.MapApi().MapGroup("/maps");

        maps.MapGet("/search", async (
                [MaxLength(PlaceSearch.LongestText), Description("What the person typed. A text with too few letters gets no places.")] string q,
                [Range(-90, 90), Description("The position of the person, always together with lng. Places near it come sooner.")] double? lat,
                [Range(-180, 180)] double? lng,
                IRequestContext request,
                PlaceSearch search,
                CancellationToken cancellationToken) =>
            {
                var validation = new Validation()
                    .Require(lat is not null || lng is null, "lat", FieldError.Required)
                    .Require(lng is not null || lat is null, "lng", FieldError.Required);
                var near = PointOf(lat ?? 0, lng ?? 0, "lat", "lng", validation);
                validation.ThrowIfAny();
                return TypedResults.Ok(await search.FindAsync(q, lat is null ? null : near, request.Language, cancellationToken));
            })
            .WithName("SearchPlaces")
            .WithSummary("Finds places by a part of their name. The answer still has the places of the company when the search on the map is down.");

        maps.MapGet("/reverse", async (
                [Range(-90, 90)] double lat,
                [Range(-180, 180)] double lng,
                IRequestContext request,
                PlaceSearch search,
                CancellationToken cancellationToken) =>
            {
                var validation = new Validation();
                var point = PointOf(lat, lng, "lat", "lng", validation);
                validation.ThrowIfAny();
                return TypedResults.Ok(await search.NameAsync(point!, request.Language, cancellationToken));
            })
            .WithName("FindAddress")
            .WithSummary("Names a point. A point far from everything known has no name, and that is no error.");

        maps.MapGet("/route", async (
                [Range(-90, 90)] double fromLat,
                [Range(-180, 180)] double fromLng,
                [Range(-90, 90)] double toLat,
                [Range(-180, 180)] double toLng,
                IRoutes routes,
                CancellationToken cancellationToken) =>
            {
                var validation = new Validation();
                var from = PointOf(fromLat, fromLng, "fromLat", "fromLng", validation);
                var to = PointOf(toLat, toLng, "toLat", "toLng", validation);
                validation.ThrowIfAny();
                return TypedResults.Ok(Read(await routes.FindRouteAsync([from!, to!], cancellationToken)));
            })
            .WithName("FindRoute")
            .WithSummary("The route by car from one place to another.");
    }

    private static RouteFound Read(RouteAnswer answer) => answer switch
    {
        { Route: { } route } => new() { DistanceMetres = route.DistanceMetres, DurationSeconds = route.DurationSeconds, Line = route.Line },
        { Outcome: RouteOutcome.NoRoad } => throw new AppException(CatalogErrors.RouteNotFound),
        _ => throw new AppException(CommonErrors.TemporarilyUnavailable),
    };

    /// <summary>The place, or null after noting which number is outside the earth.</summary>
    private static GeoPoint? PointOf(double lat, double lng, string latField, string lngField, Validation validation)
    {
        validation
            .Require(GeoPoint.IsLatitude(lat), latField, FieldError.OutOfRange(-90, 90))
            .Require(GeoPoint.IsLongitude(lng), lngField, FieldError.OutOfRange(-180, 180));
        return GeoPoint.IsLatitude(lat) && GeoPoint.IsLongitude(lng) ? new(lat, lng) : null;
    }
}
