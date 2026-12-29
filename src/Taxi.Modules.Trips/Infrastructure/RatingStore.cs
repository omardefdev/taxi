using Microsoft.EntityFrameworkCore;
using Npgsql;
using Taxi.Modules.Trips.Application;
using Taxi.Modules.Trips.Domain;
using Taxi.Shared.Requests;

namespace Taxi.Modules.Trips.Infrastructure;

/// <summary>Keeps the ratings in <c>trips.ratings</c> and <c>trips.rating_criteria</c>.</summary>
internal sealed class RatingStore(TripsDbContext context) : IRatingStore
{
    public Task<Rating?> FindAsync(Guid tripId, CancellationToken cancellationToken) =>
        context.Ratings.AsNoTracking().Include(rating => rating.Marks)
            .SingleOrDefaultAsync(rating => rating.TripId == tripId && rating.RaterKind == AccountKind.Rider, cancellationToken);

    public async Task<bool> TryAddAsync(Rating rating, CancellationToken cancellationToken)
    {
        context.Ratings.Add(rating);
        try
        {
            await context.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException failure) when (failure.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: TripsDbContext.OneRatingForAParty,
        })
        {
            context.ChangeTracker.Clear();
            return false;
        }
    }

    public async Task<decimal?> FindAverageAsync(Guid driverId, CancellationToken cancellationToken)
    {
        var all = await context.Ratings.Where(rating => rating.DriverId == driverId && rating.RaterKind == AccountKind.Rider)
            .GroupBy(_ => 1)
            .Select(ratings => new { Count = ratings.Count(), Stars = ratings.Sum(rating => (long)rating.Stars) })
            .SingleOrDefaultAsync(cancellationToken);
        return all is null ? null : AverageRating.Of(all.Count, all.Stars);
    }
}
