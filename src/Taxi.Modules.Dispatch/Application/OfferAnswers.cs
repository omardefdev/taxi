using Taxi.Modules.Dispatch.Domain;
using Taxi.Shared.Catalog;
using Taxi.Shared.Dispatch;
using Taxi.Shared.Errors;
using Taxi.Shared.Identity;
using Taxi.Shared.Requests;
using Taxi.Shared.Trips;

namespace Taxi.Modules.Dispatch.Application;

/// <summary>What a driver sees of an offer: its row, and what the trip says now. It is no record, because it holds two places.</summary>
/// <param name="offer">The offer.</param>
/// <param name="trip">The trip.</param>
/// <param name="now">The clock of the server.</param>
internal sealed class OfferCard(TripOffer offer, TripSearch trip, DateTimeOffset now)
{
    public TripOffer Offer { get; } = offer;

    public TripSearch Trip { get; } = trip;

    /// <summary>The whole seconds that are left for an answer.</summary>
    public int SecondsLeft { get; } = (int)(offer.Deadline - now).TotalSeconds;
}

/// <summary>What a driver does with his offers (PLAN-18 sections 3.7 and 3.8). The trip decides who won it.</summary>
internal sealed class OfferAnswers(
    ISearchStore store,
    Offers offers,
    ITripTurns turns,
    ITripDispatch trips,
    IOpenTrips openTrips,
    IDriverVehicles owners,
    IVehicles vehicles,
    IKeptAnswers answers,
    TimeProvider clock)
{
    /// <summary>
    /// The open offer of a driver, or null. A trip that does not search any more shows nothing, also before its event came.
    /// </summary>
    public async Task<OfferCard?> FindCurrentAsync(Guid driverId, CancellationToken cancellationToken)
    {
        if (await store.ReadOpenOfAsync(driverId, cancellationToken) is not { } offer
            || await store.ReadAsync(offer.SearchId, cancellationToken) is not { } search
            || await trips.FindSearchAsync(offer.TripId, cancellationToken) is not { } trip
            || trip.Version != search.TripVersion)
        {
            return null;
        }

        var now = clock.GetUtcNow();
        return offer.TakesAnswer(now) ? new(offer, trip, now) : null;
    }

    /// <summary>The driver takes the trip. Two requests with one key make one change, and both get its answer.</summary>
    /// <param name="driverId">The driver.</param>
    /// <param name="offerId">The offer.</param>
    /// <param name="request">The request with its key.</param>
    /// <param name="answer">Makes the answer from the identifier of the trip.</param>
    /// <param name="cancellationToken">Ends the request.</param>
    public async Task<KeptAnswer> AcceptAsync(
        Guid driverId, Guid offerId, RepeatableRequest request, Func<Guid, KeptAnswer> answer, CancellationToken cancellationToken)
    {
        var offer = await FindAsync(driverId, offerId, cancellationToken);
        if (offer.TakesAnswer(clock.GetUtcNow()))
        {
            await TakeTripAsync(offer, cancellationToken);
        }
        else if (offer.Result != OfferResult.Accepted && !await HasWonAsync(offer, cancellationToken))
        {
            throw new AppException(DispatchErrors.OfferNoLongerOpen);
        }

        // The trip has its driver. When the server stops here, the event of the trip does the rest.
        return await answers.OnceAsync(
            request,
            async () =>
            {
                await offers.EndAsync(
                    await store.LockAsync(offer.SearchId, cancellationToken), SearchEnd.Accepted, driverId, cancellationToken);
                await store.SaveAsync(cancellationToken);
                return answer(offer.TripId);
            },
            cancellationToken);
    }

    /// <summary>The driver says no. An offer that ended leaves nothing to reject, so the answer is the same.</summary>
    public async Task RejectAsync(Guid driverId, Guid offerId, CancellationToken cancellationToken)
    {
        var read = await FindAsync(driverId, offerId, cancellationToken);
        if (read.Result == OfferResult.Accepted || await HasWonAsync(read, cancellationToken))
        {
            throw new AppException(DispatchErrors.OfferNoLongerOpen);
        }

        if (!read.TakesAnswer(clock.GetUtcNow()))
        {
            return;
        }

        await store.InTransactionAsync(
            async () =>
            {
                var search = await store.LockAsync(read.SearchId, cancellationToken);
                var offer = await store.LoadOfferAsync(read.Id, cancellationToken);
                if (offer.IsOpen)
                {
                    offer.Finish(OfferResult.Rejected, clock.GetUtcNow());
                    offers.FreeSlot(search);
                    await store.SaveAsync(cancellationToken);
                }

                return true;
            },
            cancellationToken);
    }

    private async Task<TripOffer> FindAsync(Guid driverId, Guid offerId, CancellationToken cancellationToken) =>
        await store.ReadOfferAsync(offerId, cancellationToken) is { } offer && offer.DriverId == driverId
            ? offer
            : throw new AppException(CommonErrors.NotFound);

    /// <summary>Asks the trip for the driver. When it says no, the offer ends.</summary>
    private async Task TakeTripAsync(TripOffer offer, CancellationToken cancellationToken)
    {
        var isTaken = await FitsAsync(offer, cancellationToken) && await turns.InTurnAsync(
            offer.TripId,
            async () => await trips.AcceptAsync(offer.TripId, offer.DriverId, offer.VehicleId, cancellationToken) == AcceptOutcome.Done,
            cancellationToken);
        // The same acceptance may have come before, and the server stopped or another request is a step ahead. Any refusal
        // can say so: of two at one moment the second one finds that its driver holds a trip, and it is this one.
        if (isTaken || await HasWonAsync(offer, cancellationToken))
        {
            return;
        }

        await store.InTransactionAsync(
            async () =>
            {
                await offers.WithdrawAsync(offer, cancellationToken);
                await store.SaveAsync(cancellationToken);
                return true;
            },
            cancellationToken);
        throw new AppException(DispatchErrors.OfferNoLongerOpen);
    }

    /// <summary>
    /// Whether the driver still has the vehicle of the offer, and it fits as it did when the offer was sent (Q-129). A trip
    /// that does not search needs none: it says itself who won.
    /// </summary>
    private async Task<bool> FitsAsync(TripOffer offer, CancellationToken cancellationToken)
    {
        if (await trips.FindSearchAsync(offer.TripId, cancellationToken) is not { } trip)
        {
            return true;
        }

        var owned = await owners.FindAsync([offer.DriverId], cancellationToken);
        return owned.GetValueOrDefault(offer.DriverId) == offer.VehicleId
            && await vehicles.FindAsync(offer.VehicleId, cancellationToken) is { IsActive: true } vehicle
            && (offer.StaffId is null ? vehicle.ServiceTypeId == trip.ServiceTypeId : vehicle.Seats >= trip.Capacity);
    }

    /// <summary>
    /// Whether the driver holds the trip by this offer, although the offer does not say so yet. A driver who gave a trip
    /// back never gets it again, so his last offer of it is the one.
    /// </summary>
    private async Task<bool> HasWonAsync(TripOffer offer, CancellationToken cancellationToken)
    {
        var held = await openTrips.FindHeldTripsAsync([offer.DriverId], cancellationToken);
        return held.GetValueOrDefault(offer.DriverId) == offer.TripId
            && await store.FindLastOfferAsync(offer.TripId, offer.DriverId, cancellationToken) == offer.Id;
    }
}
