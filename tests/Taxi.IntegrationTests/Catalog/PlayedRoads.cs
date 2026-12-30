using System.Globalization;
using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Taxi.Shared.Primitives;

namespace Taxi.IntegrationTests.Catalog;

/// <summary>
/// Plays roads for traces of any length. A matched way is as long as the straight lines between its places, and a route is
/// so many times longer than its own straight line. So a test can calculate every number.
/// </summary>
internal sealed class PlayedRoads
{
    /// <summary>What it says of every piece, from 0 to 1.</summary>
    public double Confidence { get; set; } = 0.9;

    /// <summary>The length of a matched way. Without it the straight lines count.</summary>
    public double? MatchedMetres { get; set; }

    /// <summary>How many times longer a route is than its straight line.</summary>
    public double RouteFactor { get; set; } = 1.5;

    /// <summary>Whether the match leaves out a place.</summary>
    public Func<GeoPoint, bool> LeavesOut { get; set; } = _ => false;

    /// <summary>Whether the match begins a new piece at a place.</summary>
    public Func<GeoPoint, bool> BreaksAt { get; set; } = _ => false;

    /// <summary>What a question for a route gets in place of the route.</summary>
    public RequestDelegate? RouteReply { get; set; }

    public Task ReplyAsync(HttpContext context)
    {
        var question = context.Features.GetRequiredFeature<IHttpRequestFeature>().RawTarget;
        var places = PlacesOf(question);
        if (question.StartsWith("/match/", StringComparison.Ordinal))
        {
            return PlayedMapService.Body(HttpStatusCode.OK, Match(places))(context);
        }

        var metres = LengthOf(places) * RouteFactor;
        return (RouteReply ?? PlayedMapService.Body(HttpStatusCode.OK, JsonSerializer.Serialize(new
        {
            code = "Ok",
            routes = new[] { new { distance = metres, duration = metres / 10, geometry = "_c`|_A" } },
        })))(context);
    }

    /// <summary>The places in the address of a question.</summary>
    public static IReadOnlyList<GeoPoint> PlacesOf(string question) =>
        [.. question.Split('/')[4].Split('?')[0].Split(';').Select(text => text.Split(',') is [var lng, var lat]
            ? new GeoPoint(double.Parse(lat, CultureInfo.InvariantCulture), double.Parse(lng, CultureInfo.InvariantCulture))
            : throw new InvalidOperationException("The question names no places."))];

    public static double LengthOf(IReadOnlyList<GeoPoint> places) => places.Zip(places.Skip(1), (one, next) => one.MetresTo(next)).Sum();

    private string Match(IReadOnlyList<GeoPoint> places)
    {
        var pieces = new List<List<GeoPoint>>();
        var points = new List<object?>();
        foreach (var place in places)
        {
            if (LeavesOut(place))
            {
                points.Add(null);
                continue;
            }

            if (pieces.Count == 0 || BreaksAt(place))
            {
                pieces.Add([]);
            }

            pieces[^1].Add(place);
            points.Add(new { matchings_index = pieces.Count - 1, waypoint_index = pieces[^1].Count - 1 });
        }

        return JsonSerializer.Serialize(new
        {
            code = "Ok",
            matchings = pieces.Select(piece => new { distance = MatchedMetres ?? LengthOf(piece), confidence = Confidence, legs = Array.Empty<int>() }),
            tracepoints = points,
        });
    }
}
