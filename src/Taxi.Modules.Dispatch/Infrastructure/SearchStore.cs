using Microsoft.EntityFrameworkCore;
using Taxi.Modules.Dispatch.Application;
using Taxi.Modules.Dispatch.Domain;
using Taxi.Shared.Dispatch;

namespace Taxi.Modules.Dispatch.Infrastructure;

/// <summary>Keeps the searches in <c>dispatch.searches</c> and their offers in <c>dispatch.trip_offers</c>.</summary>
internal sealed class SearchStore(DispatchDbContext context) : ISearchStore
{
    public async Task<T> InTransactionAsync<T>(Func<Task<T>> work, CancellationToken cancellationToken)
    {
        if (context.Database.CurrentTransaction is not null)
        {
            return await work();
        }

        // A scope may take several steps, and each one reads its search as it is now.
        context.ChangeTracker.Clear();
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var result = await work();
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    public Task WaitForTurnsAsync(IReadOnlyCollection<Guid> drivers, CancellationToken cancellationToken) =>
        DriverTurns.WaitAsync(context, drivers, cancellationToken);

    public async Task<IReadOnlyList<Guid>> ListDueAsync(DateTimeOffset now, CancellationToken cancellationToken) =>
        await context.Searches.Where(search => search.EndedAt == null && search.DueAt <= now)
            .OrderBy(search => search.DueAt).Select(search => search.Id).ToListAsync(cancellationToken);

    public Task<Search?> ReadAsync(Guid id, CancellationToken cancellationToken) =>
        context.Searches.AsNoTracking().SingleOrDefaultAsync(search => search.Id == id, cancellationToken);

    public Task<Search?> ReadRunningAsync(Guid tripId, CancellationToken cancellationToken) =>
        context.Searches.AsNoTracking().SingleOrDefaultAsync(search => search.TripId == tripId && search.EndedAt == null, cancellationToken);

    public Task<bool> HasSearchAsync(Guid tripId, long tripVersion, CancellationToken cancellationToken) =>
        context.Searches.AnyAsync(search => search.TripId == tripId && search.TripVersion == tripVersion, cancellationToken);

    public async Task<Search> LockAsync(Guid id, CancellationToken cancellationToken) =>
        (await context.Searches.FromSql($"SELECT * FROM dispatch.searches WHERE id = {id} FOR UPDATE").ToListAsync(cancellationToken)).Single();

    public async Task<Search?> LockLastBeforeAsync(Guid tripId, long tripVersion, CancellationToken cancellationToken) =>
        (await context.Searches.FromSql(
            $"""
            SELECT * FROM dispatch.searches WHERE trip_id = {tripId} AND trip_version < {tripVersion}
            ORDER BY trip_version DESC LIMIT 1 FOR UPDATE
            """).ToListAsync(cancellationToken)).SingleOrDefault();

    public void Touch(Search search) => context.Entry(search).Property(row => row.DueAt).IsModified = true;

    public void Add(Search search) => context.Searches.Add(search);

    public void Add(TripOffer offer) => context.TripOffers.Add(offer);

    public Task<TripOffer?> ReadOfferAsync(Guid id, CancellationToken cancellationToken) =>
        context.TripOffers.AsNoTracking().SingleOrDefaultAsync(offer => offer.Id == id, cancellationToken);

    public Task<TripOffer> LoadOfferAsync(Guid id, CancellationToken cancellationToken) =>
        context.TripOffers.SingleAsync(offer => offer.Id == id, cancellationToken);

    public async Task<IReadOnlyList<TripOffer>> ListOpenAsync(Guid searchId, CancellationToken cancellationToken) =>
        await OpenOffersOf(searchId).AsNoTracking().ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<TripOffer>> LoadOpenAsync(Guid searchId, CancellationToken cancellationToken) =>
        await OpenOffersOf(searchId).ToListAsync(cancellationToken);

    public Task<TripOffer?> LoadLastAsync(Guid searchId, Guid driverId, CancellationToken cancellationToken) =>
        NewestFirst(context.TripOffers.Where(offer => offer.SearchId == searchId && offer.DriverId == driverId))
            .FirstOrDefaultAsync(cancellationToken);

    public Task<Guid?> FindLastOfferAsync(Guid tripId, Guid driverId, CancellationToken cancellationToken) =>
        NewestFirst(context.TripOffers.Where(offer => offer.TripId == tripId && offer.DriverId == driverId))
            .Select(offer => (Guid?)offer.Id).FirstOrDefaultAsync(cancellationToken);

    public Task<TripOffer?> ReadOpenOfAsync(Guid driverId, CancellationToken cancellationToken) =>
        context.TripOffers.AsNoTracking()
            .SingleOrDefaultAsync(offer => offer.DriverId == driverId && offer.Result == OfferResult.Open, cancellationToken);

    public async Task<IReadOnlyList<Guid>> ListRefusedAsync(Guid tripId, CancellationToken cancellationToken) =>
        await context.TripOffers
            .Where(offer => offer.TripId == tripId && (offer.Result == OfferResult.Rejected || offer.Result == OfferResult.Expired))
            .Select(offer => offer.DriverId).Distinct().ToListAsync(cancellationToken);

    public async Task<IReadOnlySet<Guid>> FindWithOpenOfferAsync(IReadOnlyCollection<Guid> drivers, CancellationToken cancellationToken) =>
        await context.TripOffers.Where(offer => offer.Result == OfferResult.Open && drivers.Contains(offer.DriverId))
            .Select(offer => offer.DriverId).ToHashSetAsync(cancellationToken);

    public async Task<IReadOnlySet<Guid>> FindReadyAsync(
        IReadOnlyCollection<Guid> drivers, DateTimeOffset asked, CancellationToken cancellationToken) =>
        await context.DriverStates
            .Where(state => drivers.Contains(state.DriverId) && state.Wish == DriverWish.Online && state.OfflineAfterTrip == null
                && !context.TripOffers.Any(offer => offer.DriverId == state.DriverId
                    && (offer.Result == OfferResult.Open || (offer.Result == OfferResult.Accepted && offer.EndedAt > asked))))
            .Select(state => state.DriverId).ToHashSetAsync(cancellationToken);

    public Task NoteReceiptAsync(OfferReceipt receipt, CancellationToken cancellationToken) =>
        // One statement of its own. It takes no lock that an acceptance waits for.
        context.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO dispatch.offer_receipts (offer_id, received_at)
            VALUES ({receipt.OfferId}, {receipt.ReceivedAt.ToUniversalTime()}) ON CONFLICT DO NOTHING
            """,
            cancellationToken);

    public Task<bool> HasReceiptAsync(Guid offerId, CancellationToken cancellationToken) =>
        context.OfferReceipts.AnyAsync(receipt => receipt.OfferId == offerId, cancellationToken);

    public Task<bool> NamesVehicleAsync(Guid vehicleId, CancellationToken cancellationToken) =>
        context.TripOffers.AnyAsync(offer => offer.VehicleId == vehicleId, cancellationToken);

    public Task SaveAsync(CancellationToken cancellationToken) => context.SaveChangesAsync(cancellationToken);

    private IQueryable<TripOffer> OpenOffersOf(Guid searchId) =>
        context.TripOffers.Where(offer => offer.SearchId == searchId && offer.Result == OfferResult.Open);

    private static IQueryable<TripOffer> NewestFirst(IQueryable<TripOffer> offers) =>
        offers.OrderByDescending(offer => offer.SentAt).ThenByDescending(offer => offer.Id);
}

/// <summary>The turn of a driver, which keeps the changes of his wish and his offers one after the other (D-394).</summary>
internal static class DriverTurns
{
    /// <summary>
    /// Waits for the turns of these drivers, in the order of their identifiers, so that two who wait for several never
    /// wait for each other. A turn ends with the transaction.
    /// </summary>
    public static Task<int> WaitAsync(DispatchDbContext context, IEnumerable<Guid> drivers, CancellationToken cancellationToken)
    {
        // A driver who goes online for the first time has no row yet that could be locked, so the lock has a name.
        var turns = drivers.Distinct().Select(driver => driver.ToString()).Order(StringComparer.Ordinal)
            .Select(driver => $"dispatch.driver_states {driver}").ToArray();
        return context.Database.ExecuteSqlAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended(turn, 0)) FROM unnest({turns}) WITH ORDINALITY AS turns (turn, place) ORDER BY place",
            cancellationToken);
    }
}
