using System.Globalization;
using System.Text.Json.Serialization;
using Taxi.Shared.Maps;
using Taxi.Shared.Primitives;

namespace Taxi.Modules.Catalog.Infrastructure.Maps;

/// <summary>Asks the route service, OSRM, for a route, for travel times and for the match of a trace.</summary>
internal sealed class RouteService(MapServices services) : IRoutes
{
    /// <summary>What the service says in the member <c>code</c> of its body.</summary>
    private const string Ok = "Ok";
    private const string NoRoute = "NoRoute";

    /// <summary>A place has no road within its radius.</summary>
    private const string NoSegment = "NoSegment";

    /// <summary>The places fit to no way on the roads.</summary>
    private const string NoMatch = "NoMatch";

    /// <summary>
    /// The most places of one question for a match. The option <c>--max-matching-size</c> of the service says the same in
    /// <c>maps/compose.yaml</c> and in <c>deploy/compose.yaml</c>.
    /// </summary>
    internal const int MostMatchedPlaces = 500;

    /// <summary>
    /// The service looks for the road within this distance of a place, by the accuracy of the place. Below it a road at the
    /// other side of the street is lost, and above it one question can take longer than anybody waits.
    /// </summary>
    private const int LeastMatchRadius = 5;
    private const int MostMatchRadius = 30;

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

    public async Task<MatchAnswer> MatchAsync(IReadOnlyList<TracePlace> trace, CancellationToken cancellationToken)
    {
        if (trace.Count < IRoutes.FewestPlaces)
        {
            throw new ArgumentException($"A trace has {IRoutes.FewestPlaces} places or more.", nameof(trace));
        }

        var stretches = StretchesOf(trace);
        var parts = stretches.SelectMany(PartsOf).ToList();
        var answers = parts.Count == 0
            ? []
            : await services.Routes.AskAllAsync<MatchBody, PartAnswer>(
                [.. parts.Select(part => Question(trace, part))], (body, number) => Read(body, parts[number]), cancellationToken);
        if (answers is null)
        {
            return MatchAnswer.NotAvailable;
        }

        return answers.Any(answer => answer.Pieces.Count == 0)
            ? MatchAnswer.NoRoad
            : MatchAnswer.Matched(
            [
                .. answers.SelectMany(answer => answer.Pieces)
                    // One place alone needs no question. It stays, because the ways to it and from it are two.
                    .Concat(stretches.Where(stretch => stretch.First == stretch.Last)
                        .Select(stretch => new MatchedPiece(stretch.First, stretch.Last, 0, 1)))
                    .OrderBy(piece => piece.First).ThenBy(piece => piece.Last),
            ]);
    }

    /// <summary>The places between two gaps.</summary>
    private static List<Part> StretchesOf(IReadOnlyList<TracePlace> trace)
    {
        var (stretches, first) = (new List<Part>(), 0);
        for (var next = 1; next <= trace.Count; next++)
        {
            if (next == trace.Count || trace[next].AfterGap)
            {
                stretches.Add(new(first, next - 1));
                first = next;
            }
        }

        return stretches;
    }

    /// <summary>
    /// The questions for a stretch: even parts, so that none is short, because the service trusts a short one less. Two parts
    /// share the place at their border, so no way between them is lost.
    /// </summary>
    private static IEnumerable<Part> PartsOf(Part stretch)
    {
        var steps = stretch.Last - stretch.First;
        var count = (steps + MostMatchedPlaces - 2) / (MostMatchedPlaces - 1);
        return Enumerable.Range(0, count).Select(number => new Part(
            stretch.First + (int)((long)steps * number / count), stretch.First + (int)((long)steps * (number + 1) / count)));
    }

    /// <summary>
    /// The service does not cut a trace at a time without a place, because the gaps are cut already. It leaves out the line
    /// and its hints, which nobody reads.
    /// </summary>
    private static string Question(IReadOnlyList<TracePlace> trace, Part part)
    {
        var places = Enumerable.Range(part.First, part.Last - part.First + 1).Select(index => trace[index]).ToList();
        return $"/match/v1/driving/{Text([.. places.Select(place => place.Place)])}"
            + $"?timestamps={string.Join(';', places.Select(place => place.Moment.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture)))}"
            + $"&radiuses={string.Join(';', places.Select(place => Text(Math.Clamp(place.AccuracyMetres, LeastMatchRadius, MostMatchRadius))))}"
            + "&gaps=ignore&overview=false&generate_hints=false";
    }

    private static PartAnswer? Read(MatchBody body, Part part)
    {
        if (body.Code is NoMatch or NoSegment)
        {
            return new([]);
        }

        var count = part.Last - part.First + 1;
        if (body is not { Code: Ok, Matchings: { Count: > 0 } matchings, Tracepoints: { } places } || places.Count != count)
        {
            return null;
        }

        // The places of each piece. The service leaves a place out with null.
        var ends = new (int First, int Last)?[matchings.Count];
        for (var index = 0; index < count; index++)
        {
            if (places[index]?.MatchingsIndex is not { } number)
            {
                continue;
            }

            if (number < 0 || number >= ends.Length)
            {
                return null;
            }

            ends[number] = (ends[number]?.First ?? index, index);
        }

        var pieces = new List<MatchedPiece>();
        for (var number = 0; number < ends.Length; number++)
        {
            var piece = matchings[number];
            if (ends[number] is not { } own || !IsMeasure(piece.Distance) || piece.Confidence is not (>= 0 and <= 1)
                || (number > 0 && own.First <= ends[number - 1]!.Value.Last))
            {
                return null;
            }

            pieces.Add(new(part.First + own.First, part.First + own.Last, piece.Distance, piece.Confidence));
        }

        return new(pieces);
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

    /// <summary>Some places of a trace, both ends included.</summary>
    private readonly record struct Part(int First, int Last);

    /// <summary>The pieces of one part. None means that it fits to no road.</summary>
    private sealed record PartAnswer(IReadOnlyList<MatchedPiece> Pieces);

    private sealed class MatchBody
    {
        public required string Code { get; init; }

        public IReadOnlyList<PieceBody>? Matchings { get; init; }

        /// <summary>One entry for each place of the question. Null means that the service left it out.</summary>
        public IReadOnlyList<PlaceBody?>? Tracepoints { get; init; }
    }

    private sealed class PieceBody
    {
        public required double Distance { get; init; }

        public required double Confidence { get; init; }
    }

    private sealed class PlaceBody
    {
        [JsonPropertyName("matchings_index")]
        public required int MatchingsIndex { get; init; }
    }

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
