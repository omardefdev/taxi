using Taxi.Modules.Trips.Domain;
using Taxi.Shared.Catalog;
using Taxi.Shared.Errors;
using Taxi.Shared.Settings;
using Taxi.Shared.Trips;

namespace Taxi.Modules.Trips.Application;

/// <summary>
/// Makes a trip of an estimate (F-05, PLAN-16 section 3.5). The other modules are asked before the transaction,
/// and their refusals wait for their place in the order of the checks.
/// </summary>
internal sealed class TripRequests(
    ITripStore store, TripSteps steps, IEstimates estimates, IServiceTypes serviceTypes, IServiceArea area, ISettings settings, TimeProvider clock)
{
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(60);

    /// <summary>Asks what a trip of this estimate needs. It refuses nothing yet.</summary>
    public async Task<TripWish> PrepareAsync(Guid riderId, Guid estimateId, CancellationToken cancellationToken)
    {
        var limits = (
            await settings.GetAsync(TripSettings.MostOpen, cancellationToken),
            await settings.GetAsync(TripSettings.MostInAnHour, cancellationToken));
        var terms = new TripTerms(
            await settings.GetAsync(TripSettings.ArrivalRadiusMetres, cancellationToken),
            await settings.GetAsync(TripSettings.NoShowWaitMinutes, cancellationToken),
            await settings.GetAsync(TripSettings.PaymentAttentionMinutes, cancellationToken),
            await settings.GetAsync(TripSettings.SignalAttentionMinutes, cancellationToken),
            await settings.GetAsync(TripSettings.CodeLength, cancellationToken),
            await settings.GetAsync(TripSettings.CodeMostAttempts, cancellationToken),
            await settings.GetAsync(TripSettings.RatingWindowHours, cancellationToken));
        var wish = new TripWish { RiderId = riderId, EstimateId = estimateId, Limits = limits, Terms = terms };
        try
        {
            wish.Estimate = await estimates.GetAsync(riderId, estimateId, cancellationToken);
            wish.ServiceType = await serviceTypes.FindAsync(wish.Estimate.ServiceTypeId, cancellationToken)
                ?? throw new AppException(CommonErrors.NotFound);
        }
        catch (AppException refusal)
        {
            wish.EstimateRefusal = refusal;
            return wish;
        }

        try
        {
            await area.RequireServedAsync(wish.Estimate.Pickup, cancellationToken);
        }
        catch (AppException refusal)
        {
            wish.PickupRefusal = refusal;
        }

        return wish;
    }

    /// <summary>
    /// The checks from the fourth one on, then the trip with the start of its search. It runs in the transaction
    /// of the kept answer, which has asked for the key again.
    /// </summary>
    public async Task<Trip> CreateAsync(TripWish wish, CancellationToken cancellationToken)
    {
        await store.WaitForTurnAsync(wish.RiderId, cancellationToken);
        // After the wait, so that the trips of a rider have their moments in the order in which they were made.
        var now = clock.GetUtcNow();
        if (await store.CountOpenAsync(wish.RiderId, cancellationToken) >= wish.Limits.MostOpen)
        {
            throw new AppException(TripErrors.ActiveTripExists);
        }

        var newestFirst = await store.ListRequestsAsync(wish.RiderId, now - Window, wish.Limits.MostInAnHour, cancellationToken);
        if (newestFirst.Count == wish.Limits.MostInAnHour)
        {
            throw new AppException(CommonErrors.RateLimited) { RetryAfter = newestFirst[^1] + Window - now };
        }

        if (wish.EstimateRefusal is { } refusedEstimate)
        {
            throw refusedEstimate;
        }

        if (await store.IsEstimateUsedAsync(wish.EstimateId, cancellationToken))
        {
            throw new AppException(TripErrors.EstimateUsed);
        }

        if (wish.PickupRefusal is { } refusedPickup)
        {
            throw refusedPickup;
        }

        var trip = Trip.Request(wish.RiderId, wish.Estimate!, wish.ServiceType!, wish.Terms, now);
        store.Add(trip);
        store.Add(trip.Creation());
        await store.TrySaveAsync(cancellationToken);
        return await steps.TakeAsync(trip.Id, new StartSearchAct { Actor = TripActor.Rider(wish.RiderId), At = now }, cancellationToken);
    }
}

/// <summary>What a rider asked for, with what the other modules say of it. It is no record, because the estimate holds two places.</summary>
internal sealed class TripWish
{
    public required Guid RiderId { get; init; }

    public required Guid EstimateId { get; init; }

    public required (int MostOpen, int MostInAnHour) Limits { get; init; }

    public required TripTerms Terms { get; init; }

    public Estimate? Estimate { get; set; }

    public ServiceTypeInfo? ServiceType { get; set; }

    /// <summary>Why there is no estimate for a trip.</summary>
    public AppException? EstimateRefusal { get; set; }

    /// <summary>Why no trip may start at the pickup point.</summary>
    public AppException? PickupRefusal { get; set; }
}
