namespace Taxi.Modules.Trips.Application;

/// <summary>
/// One round that looks for trips whose payment nobody confirmed in their minutes (PLAN-16 section 3.14). It
/// notes the moment on each trip and tells the other modules. The state stays, so no trip event is written.
/// </summary>
internal sealed class LatePayments(ITripStore store, TripNews news, TimeProvider clock)
{
    /// <summary>So many trips in one round. The next round takes the others.</summary>
    private const int Most = 100;

    /// <returns>How many trips this round noted.</returns>
    public async Task<int> RunAsync(CancellationToken cancellationToken)
    {
        var noted = 0;
        foreach (var id in await store.ListLatePaymentsAsync(clock.GetUtcNow(), Most, cancellationToken))
        {
            // The trip is read again, so what another server or the driver did in between counts. Who loses the
            // race writes nothing: the trip has its note then, or the next round finds it again.
            noted += await store.InTransactionAsync(
                async () =>
                {
                    if (await store.LoadAsync(id, cancellationToken) is not { } trip || !trip.NoteLatePayment(clock.GetUtcNow()))
                    {
                        return 0;
                    }

                    news.TellLatePayment(trip);
                    return await store.TrySaveAsync(cancellationToken) ? 1 : 0;
                },
                cancellationToken);
        }

        return noted;
    }
}
