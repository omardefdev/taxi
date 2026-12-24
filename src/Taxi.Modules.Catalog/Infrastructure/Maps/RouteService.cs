using System.Globalization;
using Taxi.Shared.Maps;
using Taxi.Shared.Primitives;

namespace Taxi.Modules.Catalog.Infrastructure.Maps;

/// <summary>Asks the route service, OSRM, for a route and for travel times.</summary>
internal sealed class RouteService(MapServices services) : IRoutes
{
    /// <summary>What the service says in the member <c>code</c> of its body.</summary>
    private const string Ok = "Ok";
    private const string NoRoute = "NoRoute";

    /// <summary>A place has no road within its radius.</summary>
    private const string NoSegment = "NoSegment";

    public async Task<RouteAnswer> FindRouteAsync(IReadOnlyList<GeoPoint> places, CancellationToken cancellationToken)
    {
        if (places.Count is < IRoutes.FewestPlaces or > IRoutes.MostPlaces)
        {
            throw new ArgumentException($"A route has {IRoutes.FewestPlaces} to {IRoutes.MostPlaces} places.", nameof(places));
        }

        var question = $"/route/v1/driving/{Text(places)}?overview=full&geometries=polyline6&skip_waypoints=true&radiuses="
            + string.Join(';', Enumerable.Repeat(Text(IRoutes.FarthestRoadMetres), places.Count));
        return await services.Routes.AskAsync<RouteBody, RouteAnswer>(question, Read, cancellationToken) ?? RouteAnswer.NotAvailable;
    }

    public async Task<TravelTimes> FindTravelTimesAsync(
        IReadOnlyList<GeoPoint> departures, GeoPoint arrival, CancellationToken cancellationToken)
    {
        if (departures.Count is < 1 or > IRoutes.MostDepartures)
        {
            throw new ArgumentException($"There are 1 to {IRoutes.MostDepartures} places of departure.", nameof(departures));
        }

        // The arrival comes last. Only it has a radius: a vehicle starts from its nearest road.
        var question = $"/table/v1/driving/{Text([.. departures, arrival])}"
            + $"?sources={string.Join(';', Enumerable.Range(0, departures.Count).Select(Text))}&destinations={Text(departures.Count)}"
            + $"&annotations=duration,distance&skip_waypoints=true&radiuses={new string(';', departures.Count)}{Text(IRoutes.FarthestRoadMetres)}";
        return await services.Routes.AskAsync<TableBody, TravelTimes>(question, body => Read(body, departures.Count), cancellationToken)
            ?? TravelTimes.NotAvailable;
    }

    private static RouteAnswer? Read(RouteBody body) => body switch
    {
        { Code: NoRoute or NoSegment } => RouteAnswer.NoRoad,
        { Code: Ok, Routes: [{ Geometry.Length: > 0 } way, ..] } when IsMeasure(way.Distance) && IsMeasure(way.Duration) =>
            RouteAnswer.Found(new()
            {
                DistanceMetres = RoundUp(way.Distance),
                DurationSeconds = RoundUp(way.Duration),
                Line = way.Geometry,
            }),
        _ => null,
    };

    private static TravelTimes? Read(TableBody body, int departures)
    {
        if (body.Code == NoSegment)
        {
            return TravelTimes.Of(new TravelTime?[departures]);
        }

        if (body is not { Code: Ok, Durations: { } durations, Distances: { } distances }
            || durations.Count != departures || distances.Count != departures)
        {
            return null;
        }

        var times = new TravelTime?[departures];
        for (var index = 0; index < departures; index++)
        {
            if (durations[index] is not [var duration] || distances[index] is not [var distance])
            {
                return null;
            }

            if (duration is null && distance is null)
            {
                // No road connects this one place with the arrival.
                continue;
            }

            if (duration is not { } seconds || distance is not { } metres || !IsMeasure(seconds) || !IsMeasure(metres))
            {
                return null;
            }

            times[index] = new(RoundUp(seconds), RoundUp(metres));
        }

        return TravelTimes.Of(times);
    }

    private static bool IsMeasure(double value) => value is >= 0 and <= int.MaxValue;

    private static int RoundUp(double value) => (int)Math.Ceiling(value);

    private static string Text(IReadOnlyList<GeoPoint> places) => string.Join(
        ';', places.Select(place => $"{MapNumbers.Text(place.Lng)},{MapNumbers.Text(place.Lat)}"));

    private static string Text(int number) => number.ToString(CultureInfo.InvariantCulture);

    private sealed class RouteBody
    {
        public required string Code { get; init; }

        public IReadOnlyList<WayBody>? Routes { get; init; }
    }

    private sealed class WayBody
    {
        public required double Distance { get; init; }

        public required double Duration { get; init; }

        public required string Geometry { get; init; }
    }

    /// <summary>One row for each place of departure, with one cell for the arrival. Null in a cell means no road.</summary>
    private sealed class TableBody
    {
        public required string Code { get; init; }

        public IReadOnlyList<IReadOnlyList<double?>>? Durations { get; init; }

        public IReadOnlyList<IReadOnlyList<double?>>? Distances { get; init; }
    }
}

/// <summary>A number in the address of a call: a point, Western digits and six decimals under every culture.</summary>
internal static class MapNumbers
{
    public static string Text(double degrees) => degrees.ToString("F6", CultureInfo.InvariantCulture);
}
