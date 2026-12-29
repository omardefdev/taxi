using Taxi.Modules.Trips.Domain;
using Taxi.Shared.Api;
using Taxi.Shared.Errors;
using Taxi.Shared.Primitives;
using Taxi.Shared.Requests;
using Taxi.Shared.Trips;

namespace Taxi.Modules.Trips.Application;

/// <summary>How a trip ended for the person who reads the history.</summary>
internal enum TripResult
{
    Completed,
    Cancelled,

    /// <summary>For the rider alone. No driver took the trip.</summary>
    NoDriverFound,

    /// <summary>For the driver alone: he gave the trip back, and it went on without him.</summary>
    GivenBack,
}

/// <summary>A past trip as its party finds it in the history. It is no record, because it holds places of a person.</summary>
internal sealed class PastTrip
{
    public required Guid Id { get; init; }

    public required long Number { get; init; }

    public required TripResult Result { get; init; }

    public required DateTimeOffset RequestedAt { get; init; }

    /// <summary>When the trip ended for the reader.</summary>
    public required DateTimeOffset EndedAt { get; init; }

    public required string ServiceTypeArabic { get; init; }

    public required string? ServiceTypeEnglish { get; init; }

    /// <summary>Null for a trip that the reader gave back.</summary>
    public GeoPoint? Pickup { get; init; }

    public GeoPoint? Dropoff { get; init; }

    /// <summary>Of a completed trip.</summary>
    public Money? FinalFare { get; init; }

    /// <summary>For a rider: whether he can still rate the trip.</summary>
    public bool? CanBeRated { get; init; }
}

/// <summary>The trips of a person that have ended (F-10.1, PLAN-20 section 3.9). An open one is not among them.</summary>
internal sealed class TripHistory(ITripStore store, TimeProvider clock)
{
    /// <summary>A part of the history, the newest request first.</summary>
    public async Task<CursorPage<PastTrip>> ListAsync(TripActor reader, CursorRequest request, CancellationToken cancellationToken)
    {
        // One more than the part, from each of the two sources of a driver. A driver never takes a trip again that he gave
        // back, so no trip comes from both.
        var most = request.Limit + 1;
        IReadOnlyList<PastTrip> past = reader.Kind == TripActorKind.Rider
            ? await store.ListPastOfRiderAsync(reader.AccountId!.Value, request.After, most, clock.GetUtcNow(), cancellationToken)
            :
            [
                .. (await store.ListPastOfDriverAsync(reader.AccountId!.Value, request.After, most, cancellationToken))
                    .Concat(await store.ListGivenBackAsync(reader.AccountId!.Value, request.After, most, cancellationToken))
                    .OrderByDescending(trip => trip.Id)
                    .Take(most),
            ];
        return request.PageOf(past, trip => trip.Id);
    }

    /// <summary>A completed trip of a party, for its invoice. Every other trip has none.</summary>
    public async Task<Trip> GetInvoicedAsync(Guid tripId, TripActor reader, CancellationToken cancellationToken) =>
        await store.ReadAsync(tripId, cancellationToken) is { State: TripState.Completed, InvoiceNumber: not null } trip && trip.IsParty(reader)
            ? trip
            : throw new AppException(CommonErrors.NotFound);
}
