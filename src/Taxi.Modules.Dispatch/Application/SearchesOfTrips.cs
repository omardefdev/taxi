using Taxi.Modules.Dispatch.Domain;
using Taxi.Shared.Catalog;
using Taxi.Shared.Dispatch;
using Taxi.Shared.Events;
using Taxi.Shared.Settings;
using Taxi.Shared.Trips;

namespace Taxi.Modules.Dispatch.Application;

/// <summary>
/// Begins a search when a trip enters <c>Searching</c> (PLAN-18 section 3.1). The inbox lets each event through once, and
/// the version of the trip tells its searches apart.
/// </summary>
internal sealed class SearchesThatBegin(ISearchStore store, Offers offers, ITripDispatch trips, ISettings settings, IEventPublisher events, TimeProvider clock)
    : IHandles<TripSearchStarted>, IHandles<TripReturnedToSearch>
{
    public Task HandleAsync(EventEnvelope<TripSearchStarted> envelope, CancellationToken cancellationToken) =>
        BeginAsync(envelope.Data.TripId, envelope.Sequence, cancellationToken);

    public async Task HandleAsync(EventEnvelope<TripReturnedToSearch> envelope, CancellationToken cancellationToken)
    {
        var (trip, driver) = (envelope.Data.TripId, envelope.Data.DriverId);
        // This driver had won the search before, also when nobody noted it.
        if (await store.LockLastBeforeAsync(trip, envelope.Sequence, cancellationToken) is { } won)
        {
            await offers.EndAsync(won, SearchEnd.Accepted, driver, cancellationToken);
            await store.SaveAsync(cancellationToken);
        }

        await BeginAsync(trip, envelope.Sequence, cancellationToken);
    }

    private async Task BeginAsync(Guid tripId, long version, CancellationToken cancellationToken)
    {
        // A trip that was cancelled before its event came has nothing to look for, and its version is another one.
        if (await trips.FindSearchAsync(tripId, cancellationToken) is not { } trip || trip.Version != version
            || await store.HasSearchAsync(tripId, version, cancellationToken))
        {
            return;
        }

        store.Add(Search.Begin(trip, await DispatchSettings.ReadAsync(settings, cancellationToken), clock.GetUtcNow()));
        if (trip.Mode == DispatchMode.Manual)
        {
            events.Publish(new TripAssignmentNeeded(tripId), tripId.ToString(), version);
        }

        await store.SaveAsync(cancellationToken);
    }
}

/// <summary>
/// Ends a search by what its trip says (PLAN-18 section 3.9). Mostly the end is noted already. This does what a server
/// left undone that stopped between the trip and its search.
/// </summary>
internal sealed class SearchesThatEnd(ISearchStore store, Offers offers)
    : IHandles<TripAccepted>, IHandles<TripNoDriverFound>, IHandles<TripCancelled>
{
    public Task HandleAsync(EventEnvelope<TripAccepted> envelope, CancellationToken cancellationToken) =>
        EndAsync(envelope.Data.TripId, envelope.Sequence, SearchEnd.Accepted, envelope.Data.DriverId, cancellationToken);

    public Task HandleAsync(EventEnvelope<TripNoDriverFound> envelope, CancellationToken cancellationToken) =>
        EndAsync(envelope.Data.TripId, envelope.Sequence, SearchEnd.NoDriverFound, winner: null, cancellationToken);

    public Task HandleAsync(EventEnvelope<TripCancelled> envelope, CancellationToken cancellationToken) =>
        EndAsync(envelope.Data.TripId, envelope.Sequence, SearchEnd.Cancelled, winner: null, cancellationToken);

    private async Task EndAsync(Guid tripId, long version, SearchEnd outcome, Guid? winner, CancellationToken cancellationToken)
    {
        if (await store.LockLastBeforeAsync(tripId, version, cancellationToken) is { } search)
        {
            await offers.EndAsync(search, outcome, winner, cancellationToken);
            await store.SaveAsync(cancellationToken);
        }
    }
}
