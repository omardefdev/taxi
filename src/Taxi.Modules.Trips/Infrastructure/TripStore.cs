using Microsoft.EntityFrameworkCore;
using Npgsql;
using Taxi.Modules.Trips.Application;
using Taxi.Modules.Trips.Domain;
using Taxi.Shared.Errors;
using Taxi.Shared.Trips;

namespace Taxi.Modules.Trips.Infrastructure;

/// <summary>Keeps the trips in the tables <c>trips.trips</c> and <c>trips.trip_events</c>.</summary>
internal sealed class TripStore(TripsDbContext context) : ITripStore
{
    public async Task<T> InTransactionAsync<T>(Func<Task<T>> work, CancellationToken cancellationToken)
    {
        if (context.Database.CurrentTransaction is not null)
        {
            return await work();
        }

        // A scope may take several steps, and each one reads its trip as it is now.
        context.ChangeTracker.Clear();
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var result = await work();
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    public Task<Trip?> ReadAsync(Guid id, CancellationToken cancellationToken) =>
        context.Trips.AsNoTracking().SingleOrDefaultAsync(trip => trip.Id == id, cancellationToken);

    public Task<Trip?> LoadAsync(Guid id, CancellationToken cancellationToken) =>
        context.Trips.SingleOrDefaultAsync(trip => trip.Id == id, cancellationToken);

    public void Add(Trip trip) => context.Trips.Add(trip);

    public void Add(TripEvent written) => context.TripEvents.Add(written);

    public async Task<bool> TrySaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await context.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (Exception failure) when (IsLost(failure))
        {
            // What was read is old. The transaction is still good, because a save goes back to its own beginning.
            context.ChangeTracker.Clear();
            return false;
        }
        catch (Exception failure) when (RefusalOf(failure) is { } refusal)
        {
            context.ChangeTracker.Clear();
            throw refusal;
        }
    }

    public Task WaitForTurnAsync(Guid riderId, CancellationToken cancellationToken)
    {
        var turn = $"trips.trips {riderId}";
        return context.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock(hashtextextended({turn}, 0))", cancellationToken);
    }

    public Task<int> CountOpenAsync(Guid riderId, CancellationToken cancellationToken) => OpenTripsOf(riderId).CountAsync(cancellationToken);

    public async Task<IReadOnlyList<DateTimeOffset>> ListRequestsAsync(
        Guid riderId, DateTimeOffset after, int most, CancellationToken cancellationToken) =>
        await context.Trips
            .Where(trip => trip.RiderId == riderId && trip.RequestedAt > after)
            .OrderByDescending(trip => trip.RequestedAt)
            .Select(trip => trip.RequestedAt)
            .Take(most)
            .ToListAsync(cancellationToken);

    public Task<bool> IsEstimateUsedAsync(Guid estimateId, CancellationToken cancellationToken) =>
        context.Trips.AnyAsync(trip => trip.EstimateId == estimateId, cancellationToken);

    public async Task<IReadOnlyList<Trip>> ListCurrentAsync(TripActor party, CancellationToken cancellationToken) =>
        await (party.Kind == TripActorKind.Rider ? OpenTripsOf(party.AccountId!.Value) : HeldTripsOf(party.AccountId!.Value))
            .AsNoTracking()
            .OrderByDescending(trip => trip.RequestedAt)
            .ThenByDescending(trip => trip.Number)
            .ToListAsync(cancellationToken);

    public Task<bool> HoldsTripAsync(Guid driverId, CancellationToken cancellationToken) =>
        HeldTripsOf(driverId).AnyAsync(cancellationToken);

    public async Task<IReadOnlyDictionary<Guid, Guid>> FindHeldTripsAsync(
        IReadOnlyCollection<Guid> drivers, CancellationToken cancellationToken) =>
        await HeldTrips.Where(trip => drivers.Contains(trip.DriverId!.Value))
            .Select(trip => new { Driver = trip.DriverId!.Value, trip.Id })
            .ToDictionaryAsync(held => held.Driver, held => held.Id, cancellationToken);

    public Task<bool> HasOpenTripAsync(Guid riderId, CancellationToken cancellationToken) => OpenTripsOf(riderId).AnyAsync(cancellationToken);

    public Task<bool> NamesServiceTypeAsync(Guid serviceTypeId, CancellationToken cancellationToken) =>
        context.Trips.AnyAsync(trip => trip.ServiceTypeId == serviceTypeId, cancellationToken);

    public async Task<bool> NamesVehicleAsync(Guid vehicleId, CancellationToken cancellationToken) =>
        await context.Trips.AnyAsync(trip => trip.VehicleId == vehicleId, cancellationToken)
        || await context.TripEvents.AnyAsync(written => written.VehicleId == vehicleId, cancellationToken);

    public async Task<IReadOnlyList<Guid>> ListLatePaymentsAsync(DateTimeOffset now, int most, CancellationToken cancellationToken) =>
        await context.Trips
            .Where(trip => trip.State == TripState.AwaitingPayment && trip.PaymentAttentionAt == null
                && trip.EndedAt!.Value.AddMinutes(trip.PaymentAttentionMinutes) <= now)
            .OrderBy(trip => trip.EndedAt)
            .Select(trip => trip.Id)
            .Take(most)
            .ToListAsync(cancellationToken);

    public Task<TripFollower?> FindFollowerAsync(Guid driverId, CancellationToken cancellationToken) =>
        FollowedTrips.Where(trip => trip.DriverId == driverId)
            .Select(trip => new TripFollower(trip.Id, trip.RiderId)).SingleOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<FollowedTrip>> ListFollowedAsync(CancellationToken cancellationToken) =>
        await FollowedTrips
            .Select(trip => new FollowedTrip(
                trip.Id, trip.DriverId!.Value, trip.AcceptedAt!.Value, trip.SignalAttentionMinutes, trip.SignalLostAt != null))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Guid>> ListGaveBackAsync(Guid tripId, CancellationToken cancellationToken) =>
        await context.TripEvents
            .Where(written => written.TripId == tripId && written.Step == TripStep.GiveBack)
            .Select(written => written.DriverId!.Value)
            .Distinct()
            .ToListAsync(cancellationToken);

    private IQueryable<Trip> FollowedTrips => context.Trips.Where(trip => EF.Constant(TripStates.Followed).Contains(trip.State));

    private IQueryable<Trip> OpenTripsOf(Guid riderId) =>
        context.Trips.Where(trip => trip.RiderId == riderId && EF.Constant(TripStates.Open).Contains(trip.State));

    /// <summary>A driver holds one trip at a time, and the index of that rule answers.</summary>
    private IQueryable<Trip> HeldTrips => context.Trips.Where(trip => EF.Constant(TripStates.Held).Contains(trip.State));

    private IQueryable<Trip> HeldTripsOf(Guid driverId) => HeldTrips.Where(trip => trip.DriverId == driverId);

    /// <summary>
    /// Whether somebody else changed the trip first. The save of a step writes the trip event before or after the
    /// trip, so the database notices it at the condition of the change or at the version of the event.
    /// </summary>
    private static bool IsLost(Exception failure) =>
        failure is AppException conflict ? conflict.Error == CommonErrors.VersionConflict : RefusedBy(failure) == TripsDbContext.OneEventForAVersion;

    /// <summary>The two guards behind the questions that a request and an acceptance ask before.</summary>
    private static Exception? RefusalOf(Exception failure) => RefusedBy(failure) switch
    {
        TripsDbContext.OneTripForAnEstimate => new AppException(TripErrors.EstimateUsed, cause: failure),
        TripsDbContext.OneTripForADriver => new AcceptRefusedException(AcceptOutcome.DriverHoldsAnotherTrip),
        _ => null,
    };

    /// <summary>The unique index that refused a row, or null.</summary>
    private static string? RefusedBy(Exception failure) =>
        failure is DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } refused }
            ? refused.ConstraintName
            : null;
}
