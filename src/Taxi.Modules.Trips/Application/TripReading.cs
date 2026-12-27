using Taxi.Modules.Trips.Domain;
using Taxi.Shared.Errors;
using Taxi.Shared.Tracking;
using Taxi.Shared.Trips;

namespace Taxi.Modules.Trips.Application;

/// <summary>A trip as a party reads it. It is no record, because it holds places of persons.</summary>
internal sealed class SeenTrip
{
    public required Trip Trip { get; init; }

    /// <summary>Where the driver is, however old the place is. For the rider alone, while he may see the driver.</summary>
    public DriverPlace? Driver { get; init; }
}

/// <summary>Shows a trip to its parties (PLAN-16 section 3.7). For everybody else it does not exist.</summary>
internal sealed class TripReading(ITripStore store, IDriverPlaces places)
{
    public async Task<SeenTrip> GetAsync(Guid tripId, TripActor reader, CancellationToken cancellationToken) =>
        await store.ReadAsync(tripId, cancellationToken) is { } trip && trip.IsParty(reader)
            ? await SeeAsync(trip, reader, cancellationToken)
            : throw new AppException(CommonErrors.NotFound);

    /// <summary>The open trips of a rider, or the trip that a driver holds, the newest first.</summary>
    public async Task<IReadOnlyList<SeenTrip>> ListCurrentAsync(TripActor reader, CancellationToken cancellationToken)
    {
        var seen = new List<SeenTrip>();
        foreach (var trip in await store.ListCurrentAsync(reader, cancellationToken))
        {
            seen.Add(await SeeAsync(trip, reader, cancellationToken));
        }

        return seen;
    }

    private async Task<SeenTrip> SeeAsync(Trip trip, TripActor reader, CancellationToken cancellationToken) => new()
    {
        Trip = trip,
        Driver = reader.Kind == TripActorKind.Rider && trip.State.IsFollowed()
            ? await places.FindLastAsync(trip.DriverId!.Value, cancellationToken)
            : null,
    };
}
