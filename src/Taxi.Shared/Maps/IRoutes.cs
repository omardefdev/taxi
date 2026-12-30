using Taxi.Shared.Primitives;

namespace Taxi.Shared.Maps;

/// <summary>
/// The routes, the travel times and the driven way of a car on the roads. The module Catalog answers, and nobody else
/// calls the service behind it. When that service is down, the answer says so and nothing is thrown,
/// because each caller goes on in its own way.
/// </summary>
public interface IRoutes
{
    /// <summary>The fewest places of a route: its two ends.</summary>
    const int FewestPlaces = 2;

    /// <summary>The most places of a route.</summary>
    const int MostPlaces = 5;

    /// <summary>The most places of departure in one question.</summary>
    const int MostDepartures = 100;

    /// <summary>A place of a route that is farther from every road has no road.</summary>
    const int FarthestRoadMetres = 1000;

    /// <summary>The route through 2 to 5 places, in their order. Another number of places is a mistake in the code.</summary>
    Task<RouteAnswer> FindRouteAsync(IReadOnlyList<GeoPoint> places, CancellationToken cancellationToken);

    /// <summary>
    /// The travel times from 1 to 100 places to one place, in one question to the service. Another
    /// number of places is a mistake in the code.
    /// </summary>
    /// <param name="departures">Where the vehicles are. Each one starts from its nearest road, at any distance.</param>
    /// <param name="arrival">Where they go. When it is too far from every road, no departure has a road.</param>
    /// <param name="cancellationToken">Ends the waiting.</param>
    Task<TravelTimes> FindTravelTimesAsync(
        IReadOnlyList<GeoPoint> departures, GeoPoint arrival, CancellationToken cancellationToken);

    /// <summary>
    /// Matches the places of a vehicle to the roads that it drove. A trace of any length gets one answer: a long one goes to
    /// the service in parts that are asked side by side, and all of them have the time of one question. Fewer than 2 places
    /// are a mistake in the code.
    /// </summary>
    /// <param name="trace">The places in the order of their moments. Two places of one second cannot both be matched.</param>
    /// <param name="cancellationToken">Ends the waiting.</param>
    Task<MatchAnswer> MatchAsync(IReadOnlyList<TracePlace> trace, CancellationToken cancellationToken);
}

/// <summary>What came of the question for a route.</summary>
public enum RouteOutcome
{
    /// <summary>There is a route.</summary>
    Found,

    /// <summary>No road connects the places, or one of them is too far from every road.</summary>
    NoRoad,

    /// <summary>The service did not answer. The same question may work in a moment.</summary>
    NotAvailable,
}

/// <summary>The answer to the question for a route.</summary>
public sealed class RouteAnswer
{
    private RouteAnswer(RouteOutcome outcome, Route? route) => (Outcome, Route) = (outcome, route);

    public static RouteAnswer NoRoad { get; } = new(RouteOutcome.NoRoad, null);

    public static RouteAnswer NotAvailable { get; } = new(RouteOutcome.NotAvailable, null);

    public RouteOutcome Outcome { get; }

    /// <summary>The route, exactly when there is one.</summary>
    public Route? Route { get; }

    public static RouteAnswer Found(Route route) => new(RouteOutcome.Found, route);
}

/// <summary>A route by car. It is no record, because a record would write its line into every log line that names it.</summary>
public sealed class Route
{
    /// <summary>The length of the whole way.</summary>
    public required int DistanceMetres { get; init; }

    /// <summary>The time of the whole way without traffic.</summary>
    public required int DurationSeconds { get; init; }

    /// <summary>The whole way as an encoded polyline with six decimals. <see cref="RouteLine"/> reads it.</summary>
    public required string Line { get; init; }
}

/// <summary>The answer to the question for travel times.</summary>
public sealed class TravelTimes
{
    private TravelTimes(bool isAvailable, IReadOnlyList<TravelTime?> fromEach) => (IsAvailable, FromEach) = (isAvailable, fromEach);

    public static TravelTimes NotAvailable { get; } = new(false, []);

    /// <summary>False when the service did not answer. The same question may work in a moment.</summary>
    public bool IsAvailable { get; }

    /// <summary>One entry for each place of departure, in the order of the question. Null means that it has no road.</summary>
    public IReadOnlyList<TravelTime?> FromEach { get; }

    public static TravelTimes Of(IReadOnlyList<TravelTime?> fromEach) => new(true, fromEach);
}

/// <summary>The way of one vehicle to the place of arrival.</summary>
/// <param name="DurationSeconds">The time without traffic.</param>
/// <param name="DistanceMetres">The length of the way.</param>
public sealed record TravelTime(int DurationSeconds, int DistanceMetres);
