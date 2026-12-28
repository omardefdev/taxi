using Taxi.Modules.Trips.Domain;
using Taxi.Shared.Tracking;

namespace Taxi.Modules.Trips.Application;

/// <summary>
/// One round that looks for trips whose driver fell silent (PLAN-17 section 3.13). It notes the moment on each trip and
/// tells the other modules, and it takes the note away when a place came again. The state stays.
/// </summary>
internal sealed class LostSignals(ITripStore store, IDriverPresence presence, TripNews news, TimeProvider clock)
{
    /// <returns>How many silences this round told.</returns>
    public async Task<int> RunAsync(CancellationToken cancellationToken)
    {
        var trips = await store.ListFollowedAsync(cancellationToken);
        if (trips.Count == 0)
        {
            return 0;
        }

        var told = 0;
        var places = await presence.FindAsync([.. trips.Select(trip => trip.DriverId)], cancellationToken);
        foreach (var trip in trips)
        {
            var newest = places.GetValueOrDefault(trip.DriverId)?.NewestAt;
            if (Trip.IsSilent(newest, trip.AcceptedAt, trip.Minutes, clock.GetUtcNow()) != trip.IsNoted
                && await NoteAsync(trip, newest, cancellationToken) == SignalNews.Lost)
            {
                told++;
            }
        }

        return told;
    }

    /// <summary>
    /// The trip is read again, so a step in between counts. Who loses the race writes nothing: another round has the
    /// note then, or the next one finds the trip again.
    /// </summary>
    private Task<SignalNews> NoteAsync(FollowedTrip followed, DateTimeOffset? newest, CancellationToken cancellationToken) =>
        store.InTransactionAsync(
            async () =>
            {
                if (await store.LoadAsync(followed.Id, cancellationToken) is not { } trip
                    || trip.NoteSignal(followed.DriverId, newest, clock.GetUtcNow()) is var learned && learned == SignalNews.None)
                {
                    return SignalNews.None;
                }

                if (learned == SignalNews.Lost)
                {
                    news.TellLostSignal(trip);
                }

                return await store.TrySaveAsync(cancellationToken) ? learned : SignalNews.None;
            },
            cancellationToken);
}
