using Taxi.Modules.Trips.Domain;
using Taxi.Shared.Errors;
using Taxi.Shared.Trips;

namespace Taxi.Modules.Trips.Application;

/// <summary>Takes the rating of a rider (F-11, PLAN-20 section 3.10). No event tells of it, and no log names it.</summary>
internal sealed class TripRatings(ITripStore trips, IRatingStore ratings, TimeProvider clock)
{
    /// <returns>The trip that has the rating now.</returns>
    public async Task<Trip> RateAsync(TripActor rider, Guid tripId, RatingWish wish, CancellationToken cancellationToken)
    {
        var trip = await trips.ReadAsync(tripId, cancellationToken) is { } known && known.IsParty(rider)
            ? known
            : throw new AppException(CommonErrors.NotFound);
        if (trip.State != TripState.Completed)
        {
            throw new AppException(TripErrors.InvalidTransition);
        }

        // Asked before the window, so that a rider who sends it twice hears that the first one counts.
        if (await ratings.FindAsync(trip.Id, cancellationToken) is not null
            || !await ratings.TryAddAsync(Rating.Of(trip, wish, clock.GetUtcNow()), cancellationToken))
        {
            throw new AppException(TripErrors.AlreadyRated);
        }

        return trip;
    }
}
