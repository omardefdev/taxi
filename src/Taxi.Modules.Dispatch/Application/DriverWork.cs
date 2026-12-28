using Taxi.Modules.Dispatch.Domain;
using Taxi.Shared.Dispatch;
using Taxi.Shared.Events;
using Taxi.Shared.Realtime;
using Taxi.Shared.Requests;
using Taxi.Shared.Tracking;
using Taxi.Shared.Trips;

namespace Taxi.Modules.Dispatch.Application;

/// <summary>What a driver sees of himself.</summary>
/// <param name="News">The state, as a message of the channel says it too.</param>
/// <param name="Sequence">It grows with every change, and it is 0 for a driver who was never online.</param>
internal sealed record DriverStateNow(DriverStateChanged News, long Sequence);

/// <summary>Why a driver gets no offer now.</summary>
internal enum DriverObstacle
{
    Offline,
    Silent,
    InTrip,
}

/// <summary>
/// The wish of a driver to get offers (PLAN-17 section 3.10). Every change goes to the driver, with the row that
/// keeps it.
/// </summary>
internal sealed class DriverWork(
    IDriverStates store,
    IOpenTrips trips,
    IDriverPresence presence,
    Offers offers,
    IRealtimeSender channel,
    IEventPublisher events,
    TimeProvider clock)
{
    /// <summary>Those of these drivers who may get an offer now, by the rule of <see cref="ObstacleOf"/>. Every module is asked once.</summary>
    public async Task<IReadOnlySet<Guid>> FindAvailableAsync(IReadOnlyCollection<Guid> drivers, CancellationToken cancellationToken)
    {
        var online = await store.ListOnlineAsync(drivers, cancellationToken);
        if (online.Count == 0)
        {
            return new HashSet<Guid>();
        }

        var asked = online.Select(state => state.DriverId).ToList();
        var held = await trips.FindHeldTripsAsync(asked, cancellationToken);
        var seen = await presence.FindAsync(asked, cancellationToken);
        return online
            .Where(state => ObstacleOf(Show(state, new(held.ContainsKey(state.DriverId), seen.GetValueOrDefault(state.DriverId)))) is null)
            .Select(state => state.DriverId).ToHashSet();
    }

    /// <summary>What keeps one driver from an offer now, or null.</summary>
    public async Task<DriverObstacle?> FindObstacleAsync(Guid driverId, CancellationToken cancellationToken) =>
        ObstacleOf(await ReadAsync(driverId, cancellationToken));

    public async Task<DriverStateNow> ReadAsync(Guid driverId, CancellationToken cancellationToken) =>
        Show(await store.ReadAsync(driverId, cancellationToken) ?? new() { DriverId = driverId }, await AskAsync(driverId, cancellationToken));

    public async Task<DriverStateNow> GoOnlineAsync(Caller driver, CancellationToken cancellationToken)
    {
        // The other modules are asked before the transaction, so a request never holds two connections.
        var facts = await AskAsync(driver.AccountId, cancellationToken);
        return await ChangeAsync(driver.AccountId, facts, state => state.GoOnline(driver.SessionId, clock.GetUtcNow()), cancellationToken);
    }

    public async Task<DriverStateNow> GoOfflineAsync(Caller driver, CancellationToken cancellationToken)
    {
        var facts = await AskAsync(driver.AccountId, cancellationToken);
        var state = await ChangeAsync(
            driver.AccountId, facts, state => state.GoOffline(WishReason.DriverAsked, facts.HoldsTrip, clock.GetUtcNow()), cancellationToken);

        // The trip may have ended after the question and before the wait was stored. Its event found no wait then.
        return state.News.OfflineAfterTrip && !await HoldsTripAsync(driver.AccountId, cancellationToken)
            ? await ChangeAsync(
                driver.AccountId, facts with { HoldsTrip = false }, waiting => waiting.LeaveTrip(clock.GetUtcNow()), cancellationToken)
            : state;
    }

    /// <summary>A session ended. Only the one that set the wish ends it.</summary>
    public Task EndSessionAsync(Guid driverId, Guid sessionId, WishReason reason, CancellationToken cancellationToken) =>
        ChangeAsync(
            driverId,
            // In the turn of the driver: a trip that ends after this question tells of its end after this change.
            facts: null,
            (state, facts) => state.SessionId == sessionId ? state.GoOffline(reason, facts.HoldsTrip, clock.GetUtcNow()) : null,
            cancellationToken);

    /// <summary>A trip left the driver. When he holds another one already, the offline waits for that.</summary>
    public Task LeaveTripAsync(Guid driverId, CancellationToken cancellationToken) =>
        ChangeAsync(
            driverId, facts: null, (state, facts) => facts.HoldsTrip ? null : state.LeaveTrip(clock.GetUtcNow()), cancellationToken);

    /// <summary>
    /// Asks for the presence of a driver again, in his turn, and tells of it when it began or ended. Two rounds at the
    /// same moment tell of it once.
    /// </summary>
    public Task SeeAsync(Guid driverId, CancellationToken cancellationToken) => store.InTurnAsync(
        driverId,
        async () =>
        {
            var facts = await AskAsync(driverId, cancellationToken);
            if (await store.LoadAsync(driverId, cancellationToken) is not { } state
                || state.See(facts.Presence, clock.GetUtcNow()) is var news && news == PresenceNews.None)
            {
                return false;
            }

            if (news == PresenceNews.Ended)
            {
                events.PublishChange(new DriverPresenceEnded(driverId), driverId.ToString(), state);
            }

            Tell(state, facts);
            await store.SaveAsync(cancellationToken);
            return true;
        },
        cancellationToken);

    private Task<DriverStateNow> ChangeAsync(
        Guid driverId, Facts facts, Func<DriverState, WishChange?> change, CancellationToken cancellationToken) =>
        ChangeAsync(driverId, facts, (state, _) => change(state), cancellationToken);

    /// <summary>Changes the state of a driver, and tells him when he can see a difference.</summary>
    private Task<DriverStateNow> ChangeAsync(
        Guid driverId, Facts? facts, Func<DriverState, Facts, WishChange?> change, CancellationToken cancellationToken) =>
        store.InTurnAsync(
            driverId,
            async () =>
            {
                facts ??= await AskAsync(driverId, cancellationToken);
                var known = await store.LoadAsync(driverId, cancellationToken);
                var state = known ?? new() { DriverId = driverId };
                var before = (state.Wish, state.OfflineAfterTrip);
                if (change(state, facts) is { } written)
                {
                    if (state.Wish == DriverWish.Offline)
                    {
                        // Nobody sends him another one: whoever sends an offer waits for this turn first.
                        await offers.WithdrawOfAsync(driverId, cancellationToken);
                    }

                    store.Add(written);
                    if (known is null)
                    {
                        store.Add(state);
                    }
                }

                if (before != (state.Wish, state.OfflineAfterTrip))
                {
                    Tell(state, facts);
                }

                await store.SaveAsync(cancellationToken);
                return Show(state, facts);
            },
            cancellationToken);

    /// <summary>Goes with the next save to the driver alone.</summary>
    private void Tell(DriverState state, Facts facts) => channel.SendWithChange(
        RealtimeReceiver.Driver(state.DriverId),
        RealtimeSubject.Record("driver", state.DriverId, state.RowVersion + 1),
        Show(state, facts).News);

    /// <summary>
    /// The state for its driver. An offline that waited for a trip holds from the end of the trip on, also in the moment
    /// before the event of that end comes.
    /// </summary>
    private static DriverStateNow Show(DriverState state, Facts facts)
    {
        var waits = state.OfflineAfterTrip is not null;
        return new(
            new(waits && !facts.HoldsTrip ? DriverWish.Offline : state.Wish, waits && facts.HoldsTrip, state.IsPresent(facts.Presence), facts.HoldsTrip),
            state.RowVersion);
    }

    /// <summary>The one place of the rule who may get an offer (F-06 BR-5): he is online, is present, and holds no trip.</summary>
    private static DriverObstacle? ObstacleOf(DriverStateNow now) => now.News switch
    {
        { HoldsTrip: true } => DriverObstacle.InTrip,
        { Wish: DriverWish.Offline } => DriverObstacle.Offline,
        { IsPresent: false } => DriverObstacle.Silent,
        _ => null,
    };

    private async Task<Facts> AskAsync(Guid driverId, CancellationToken cancellationToken) => new(
        await HoldsTripAsync(driverId, cancellationToken),
        (await presence.FindAsync([driverId], cancellationToken)).GetValueOrDefault(driverId));

    private Task<bool> HoldsTripAsync(Guid driverId, CancellationToken cancellationToken) =>
        trips.HasOpenTripAsync(AccountKind.Driver, driverId, cancellationToken);

    /// <summary>What the other modules say of a driver.</summary>
    private sealed record Facts(bool HoldsTrip, DriverPresence? Presence);
}
