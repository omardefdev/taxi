using Taxi.Modules.Dispatch.Domain;
using Taxi.Shared.Catalog;
using Taxi.Shared.Dispatch;
using Taxi.Shared.Errors;
using Taxi.Shared.Events;
using Taxi.Shared.Realtime;

namespace Taxi.Modules.Dispatch.Application;

/// <summary>
/// What happens to the offers of a search: one is sent, one ends without an answer, and all of them end with the search
/// (PLAN-18 sections 3.4 and 3.9). Each call belongs to a transaction that holds the search, and the next save stores it
/// with what its driver and the other modules hear.
/// </summary>
internal sealed class Offers(ISearchStore store, IRealtimeSender channel, IEventPublisher events, TimeProvider clock)
{
    public void Send(TripOffer offer)
    {
        store.Add(offer);
        channel.SendWithChange(RealtimeReceiver.Driver(offer.DriverId), SubjectOf(offer), new OfferCreated(offer.Id, offer.Deadline));
        events.PublishChange(
            new OfferSent(offer.Id, offer.TripId, offer.DriverId, offer.ArrivalSeconds, offer.Deadline), offer.Id.ToString(), offer);
    }

    /// <summary>
    /// Ends the open offers of a search without an answer of their drivers. The time ended the one whose deadline has
    /// passed, also when nobody noted it before, and the system ends every other one.
    /// </summary>
    /// <param name="search">The search, held by this transaction.</param>
    /// <param name="onlyOverdue">Whether an offer that its driver may still answer stays open.</param>
    /// <param name="cancellationToken">Ends the change.</param>
    public async Task WithdrawAsync(Search search, bool onlyOverdue, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        foreach (var offer in await store.LoadOpenAsync(search.Id, cancellationToken))
        {
            // The one that was just accepted is not saved yet.
            if (offer.IsOpen && !(onlyOverdue && offer.TakesAnswer(now)))
            {
                Withdraw(offer, now);
            }
        }

        store.Touch(search);
    }

    /// <summary>
    /// Ends one offer without an answer of its driver, and gives its slot free. It waits for the search. Nothing happens
    /// when the offer has ended already.
    /// </summary>
    public async Task WithdrawAsync(TripOffer read, CancellationToken cancellationToken)
    {
        var search = await store.LockAsync(read.SearchId, cancellationToken);
        var offer = await store.LoadOfferAsync(read.Id, cancellationToken);
        if (offer.IsOpen)
        {
            Withdraw(offer, clock.GetUtcNow());
            FreeSlot(search);
        }
    }

    /// <summary>Ends the open offer of a driver who leaves, in his turn (PLAN-18 section 3.13).</summary>
    public async Task WithdrawOfAsync(Guid driverId, CancellationToken cancellationToken)
    {
        if (await store.ReadOpenOfAsync(driverId, cancellationToken) is { } offer)
        {
            await WithdrawAsync(offer, cancellationToken);
        }
    }

    /// <summary>
    /// Ends a search as its trip says, with every offer that is still open. When a driver won the trip, his last offer of
    /// the search is the accepted one, whatever somebody noted of it a moment before. A search that ended stays as it is.
    /// </summary>
    public async Task EndAsync(Search search, SearchEnd outcome, Guid? winner, CancellationToken cancellationToken)
    {
        if (!search.IsRunning)
        {
            return;
        }

        var now = clock.GetUtcNow();
        if (winner is { } driver && await store.LoadLastAsync(search.Id, driver, cancellationToken) is { } won)
        {
            won.Finish(OfferResult.Accepted, now);
        }

        await WithdrawAsync(search, onlyOverdue: false, cancellationToken);
        search.Finish(outcome, now);
    }

    /// <summary>The next round has something to do for the search, and it comes at once.</summary>
    public void FreeSlot(Search search)
    {
        search.WaitUntil(clock.GetUtcNow());
        store.Touch(search);
    }

    private void Withdraw(TripOffer offer, DateTimeOffset now)
    {
        var result = offer.TakesAnswer(now) ? OfferResult.Withdrawn : OfferResult.Expired;
        offer.Finish(result, now);
        channel.SendWithChange(RealtimeReceiver.Driver(offer.DriverId), SubjectOf(offer), new OfferWithdrawn(offer.Id, result));
    }

    private static RealtimeSubject SubjectOf(TripOffer offer) => RealtimeSubject.Record("offer", offer.Id, offer.RowVersion + 1);
}

/// <summary>Keeps a vehicle in the catalog that an offer names, because no offer is ever deleted.</summary>
internal sealed class OfferUse(ISearchStore store) : ICatalogUse
{
    public LocalizedText Reason { get; } = new("يذكرها عرض رحلة.", "An offer of a trip names it.");

    public Task<bool> IsUsedAsync(CatalogRecordKind kind, Guid id, CancellationToken cancellationToken) =>
        kind == CatalogRecordKind.Vehicle ? store.NamesVehicleAsync(id, cancellationToken) : Task.FromResult(false);
}
