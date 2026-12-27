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
            throw refusal;
        }
    }

    public Task<bool> HoldsTripAsync(Guid driverId, CancellationToken cancellationToken) =>
        context.Trips.AnyAsync(trip => trip.DriverId == driverId && EF.Constant(TripStates.Held).Contains(trip.State), cancellationToken);

    public async Task<IReadOnlyList<Guid>> ListGaveBackAsync(Guid tripId, CancellationToken cancellationToken) =>
        await context.TripEvents
            .Where(written => written.TripId == tripId && written.Step == TripStep.GiveBack)
            .Select(written => written.DriverId!.Value)
            .Distinct()
            .ToListAsync(cancellationToken);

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
