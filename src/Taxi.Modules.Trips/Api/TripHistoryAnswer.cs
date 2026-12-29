using Taxi.Modules.Trips.Application;
using Taxi.Shared.Api;
using Taxi.Shared.Catalog;
using Taxi.Shared.Primitives;
using Taxi.Shared.Requests;

namespace Taxi.Modules.Trips.Api;

/// <summary>A past trip in the history of the caller. It is no record, because it holds places of a person.</summary>
internal sealed class PastTripAnswer
{
    public required Guid Id { get; init; }

    /// <summary>The trip number, which people can read to each other.</summary>
    public required long Number { get; init; }

    /// <summary>How the trip ended for the caller.</summary>
    public required TripResult Result { get; init; }

    public required DateTimeOffset RequestedAt { get; init; }

    /// <summary>When the trip ended for the caller.</summary>
    public required DateTimeOffset EndedAt { get; init; }

    /// <summary>In the language of the request, as it was when the trip was requested.</summary>
    public required string ServiceTypeName { get; init; }

    /// <summary>Null for a trip that the driver gave back.</summary>
    public required GeoPoint? Pickup { get; init; }

    /// <summary>Null for a trip that the driver gave back.</summary>
    public required GeoPoint? Dropoff { get; init; }

    /// <summary>Only of a completed trip.</summary>
    public required Money? FinalFare { get; init; }

    /// <summary>Whether the rider can still rate the trip. Null for a driver.</summary>
    public required bool? CanBeRated { get; init; }

    public static PastTripAnswer Of(PastTrip trip, Language language) => new()
    {
        Id = trip.Id,
        Number = trip.Number,
        Result = trip.Result,
        RequestedAt = trip.RequestedAt,
        EndedAt = trip.EndedAt,
        ServiceTypeName = new RecordNames(trip.ServiceTypeArabic, trip.ServiceTypeEnglish).In(language),
        Pickup = trip.Pickup,
        Dropoff = trip.Dropoff,
        FinalFare = trip.FinalFare,
        CanBeRated = trip.CanBeRated,
    };
}

/// <summary>A part of the trip history, the newest request first.</summary>
internal sealed class TripHistoryAnswer
{
    public required IReadOnlyList<PastTripAnswer> Items { get; init; }

    /// <summary>Brings the next part. Null at the end of the history.</summary>
    public required string? NextCursor { get; init; }

    public static TripHistoryAnswer Of(CursorPage<PastTrip> page, Language language) => new()
    {
        Items = [.. page.Items.Select(trip => PastTripAnswer.Of(trip, language))],
        NextCursor = page.NextCursor,
    };
}
