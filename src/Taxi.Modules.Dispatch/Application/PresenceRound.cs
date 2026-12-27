using Taxi.Modules.Dispatch.Domain;
using Taxi.Shared.Tracking;

namespace Taxi.Modules.Dispatch.Application;

/// <summary>
/// One round that looks at everybody who is online (PLAN-17 section 3.11). It asks for all of them at once, and only
/// the few whose presence began or ended get a turn of their own.
/// </summary>
internal sealed class PresenceRound(IDriverStates store, IDriverPresence presence, DriverWork work, TimeProvider clock)
{
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var online = await store.ListOnlineAsync(cancellationToken);
        if (online.Count == 0)
        {
            return;
        }

        var seen = await presence.FindAsync([.. online.Select(state => state.DriverId)], cancellationToken);
        foreach (var state in online)
        {
            if (state.See(seen.GetValueOrDefault(state.DriverId), clock.GetUtcNow()) != PresenceNews.None)
            {
                await work.SeeAsync(state.DriverId, cancellationToken);
            }
        }
    }
}
