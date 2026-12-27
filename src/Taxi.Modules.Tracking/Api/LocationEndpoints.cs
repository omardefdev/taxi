using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Taxi.Modules.Tracking.Application;
using Taxi.Modules.Tracking.Domain;
using Taxi.Shared.Api;
using Taxi.Shared.Errors;
using Taxi.Shared.Primitives;
using Taxi.Shared.Requests;

namespace Taxi.Modules.Tracking.Api;

// The bodies are no records: a record would write a place into every log line that names it.

/// <summary>1 to 500 points. Their order does not matter.</summary>
internal sealed class LocationBatchBody
{
    /// <summary>When the phone sends the batch.</summary>
    [Required]
    public DateTimeOffset SentAt { get; init; }

    [Required]
    [MinLength(1)]
    [MaxLength(TrackingSettings.MostPoints)]
    public IReadOnlyList<LocationPointBody> Points { get; init; } = [];
}

/// <summary>What the phone measured. It leaves out what it does not know.</summary>
internal sealed class LocationPointBody
{
    /// <summary>When the phone measured the place. The server stores one point of a driver for one time.</summary>
    public required DateTimeOffset MeasuredAt { get; init; }

    public required GeoPoint Place { get; init; }

    /// <summary>The phone is within this distance of the place.</summary>
    [Range(0, int.MaxValue)]
    public int? AccuracyMetres { get; init; }

    [Range(0, double.MaxValue)]
    public double? SpeedMetresPerSecond { get; init; }

    /// <summary>The direction of the movement, clockwise from north.</summary>
    [Range(0, 360)]
    public double? DirectionDegrees { get; init; }

    /// <summary>Whether the phone calls it a mock location, which another app made up.</summary>
    public required bool IsMock { get; init; }
}

/// <summary>Where the locations of the drivers arrive (F-07 section 7).</summary>
internal static class LocationEndpoints
{
    /// <summary>More than twice what 500 points need with every fact in its longest form.</summary>
    internal const int LargestBody = 256 * 1024;

    public static void MapLocations(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapApi().MapGroup(ApiRoutes.Driver).MapPost("/locations", async (
                LocationBatchBody body,
                IRequestContext request,
                LocationBatches batches,
                TimeProvider clock) =>
            {
                Check(body);
                var driver = request.RequireCaller().AccountId;
                var now = clock.GetUtcNow();
                return TypedResults.Ok(await batches.ReceiveAsync(
                    [.. body.Points.Select(point => PingOf(point, driver, body.SentAt, now))]));
            })
            .WithMetadata(new RequestSizeLimitAttribute(LargestBody))
            .WithName("SendLocations")
            .WithSummary("Takes the locations that the phone of the driver measured. A point with a time that is known already is not stored again, so the same batch may be sent twice.");

    /// <summary>The form and nothing else: no point is refused for its accuracy, its speed, its age or its mark.</summary>
    private static void Check(LocationBatchBody body)
    {
        var validation = new Validation()
            .Require(body.SentAt != default, "sentAt", FieldError.Required);
        // A body can say null in place of the list or of a point.
        if (body.Points is not { Count: >= 1 and <= TrackingSettings.MostPoints } points)
        {
            throw Validation.Failure("points", FieldError.OutOfRange(1, TrackingSettings.MostPoints));
        }

        for (var index = 0; index < points.Count; index++)
        {
            var field = string.Create(CultureInfo.InvariantCulture, $"points[{index}]");
            if (points[index] is not { Place: not null } point)
            {
                validation.Add(points[index] is null ? field : field + ".place", FieldError.Required);
                continue;
            }

            validation
                .Require(point.AccuracyMetres is null or >= 0, field + ".accuracyMetres", FieldError.OutOfRange(0, int.MaxValue))
                .Require(
                    point.SpeedMetresPerSecond is null or (>= 0 and <= double.MaxValue),
                    field + ".speedMetresPerSecond",
                    FieldError.Malformed)
                .Require(point.DirectionDegrees is null or (>= 0 and <= 360), field + ".directionDegrees", FieldError.OutOfRange(0, 360));
        }

        validation.ThrowIfAny();
    }

    /// <summary>The database keeps no smaller part of a second, and the time is half of the key of a point.</summary>
    private static DateTimeOffset InMicroseconds(DateTimeOffset time) =>
        new(time.UtcTicks - (time.UtcTicks % TimeSpan.TicksPerMicrosecond), TimeSpan.Zero);

    private static LocationPing PingOf(LocationPointBody point, Guid driver, DateTimeOffset sentAt, DateTimeOffset now) => new()
    {
        DriverId = driver,
        MeasuredAt = InMicroseconds(point.MeasuredAt),
        Place = point.Place,
        AccuracyMetres = point.AccuracyMetres,
        SpeedMetresPerSecond = point.SpeedMetresPerSecond,
        DirectionDegrees = point.DirectionDegrees,
        IsMock = point.IsMock,
        SentAt = sentAt,
        ReceivedAt = now,
        CountsAt = PhoneClock.MomentOf(point.MeasuredAt, sentAt, now),
    };
}
