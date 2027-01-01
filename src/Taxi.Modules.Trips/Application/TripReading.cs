using Taxi.Modules.Trips.Domain;
using Taxi.Shared.Errors;
using Taxi.Shared.Identity;
using Taxi.Shared.Primitives;
using Taxi.Shared.Requests;
using Taxi.Shared.Tracking;
using Taxi.Shared.Trips;

namespace Taxi.Modules.Trips.Application;

/// <summary>
/// A trip as a party reads it, with what the reader sees in its state. It is no record, because it holds places, names and
/// the number of a person and the code of the trip.
/// </summary>
internal sealed class SeenTrip
{
    public required Trip Trip { get; init; }

    public required TripSight Sight { get; init; }

    /// <summary>Where the driver is, however old the place is.</summary>
    public DriverPlace? DriverPlace { get; init; }

    /// <summary>The average of the driver, or null while he has too few ratings.</summary>
    public decimal? DriverAverage { get; init; }

    /// <summary>The code for the rider. Null when it cannot be read, and staff issue a new one then.</summary>
    public string? Code { get; init; }

    /// <summary>For the driver at the pickup point: so many wrong codes he may still type.</summary>
    public int? AttemptsLeft { get; init; }

    public string? RiderFirstName { get; init; }

    /// <summary>The number of the other party. Null when the reader does not see it in this state, or nobody knows it.</summary>
    public PhoneNumber? Phone { get; init; }

    public Rating? Rating { get; init; }

    /// <summary>Until when the rider may rate the trip. Null when he may not, or has done it.</summary>
    public DateTimeOffset? RatingOpenUntil { get; init; }
}

/// <summary>
/// Shows a trip to its parties (PLAN-16 section 3.7, PLAN-20 section 3.7, PLAN-25 section 3.1). For everybody else it does
/// not exist. Every answer with a trip comes from here, and <see cref="TripSight"/> decides what is asked for.
/// </summary>
internal sealed class TripReading(
    ITripStore store,
    ITripCodes codes,
    IRatingStore ratings,
    IDriverPlaces places,
    IFirstNames names,
    IAccountContacts contacts,
    TimeProvider clock)
{
    public async Task<SeenTrip> GetAsync(Guid tripId, TripActor reader, CancellationToken cancellationToken) =>
        await store.ReadAsync(tripId, cancellationToken) is { } trip && trip.IsParty(reader)
            ? await SeeAsync(trip, reader, cancellationToken)
            : throw new AppException(CommonErrors.NotFound);

    /// <summary>The open trips of a rider, or the trip that a driver holds, the newest first.</summary>
    public async Task<IReadOnlyList<SeenTrip>> ListCurrentAsync(TripActor reader, CancellationToken cancellationToken)
    {
        var seen = new List<SeenTrip>();
        foreach (var trip in await store.ListCurrentAsync(reader, cancellationToken))
        {
            seen.Add(await SeeAsync(trip, reader, cancellationToken));
        }

        return seen;
    }

    /// <summary>The first name of the rider of a trip, or null when this driver may not see it.</summary>
    public async Task<string?> FindRiderNameAsync(Guid tripId, TripActor driver, CancellationToken cancellationToken) =>
        await store.ReadAsync(tripId, cancellationToken) is { } trip && trip.IsParty(driver)
            ? await AskNameAsync(trip.RiderId, cancellationToken)
            : null;

    /// <summary>A trip as its party sees it after a step. It asks the module Identity, so it has no place inside a transaction.</summary>
    public async Task<SeenTrip> SeeAsync(Trip trip, TripActor reader, CancellationToken cancellationToken)
    {
        var sight = SightOf(trip, reader);
        var phone = sight.Phone ? await AskPhoneAsync(trip, reader, cancellationToken) : null;
        var riderFirstName = sight.Rider ? await AskNameAsync(trip.RiderId, cancellationToken) : null;
        return await SeeAsync(trip, reader, riderFirstName, phone, cancellationToken);
    }

    /// <summary>
    /// The completed trip for the driver who confirms its cash, and who has asked for the name before with
    /// <see cref="FindRiderNameAsync"/>: no other module is asked inside a transaction. A completed trip has no number.
    /// </summary>
    public Task<SeenTrip> SeeCompletedAsync(Trip trip, TripActor driver, string? riderFirstName, CancellationToken cancellationToken) =>
        SeeAsync(trip, driver, riderFirstName, phone: null, cancellationToken);

    private async Task<SeenTrip> SeeAsync(
        Trip trip, TripActor reader, string? riderFirstName, PhoneNumber? phone, CancellationToken cancellationToken)
    {
        var sight = SightOf(trip, reader);
        var code = sight.Code || sight.CodeEntry ? await codes.FindAsync(trip, cancellationToken) : null;
        var rating = sight.Rating ? await ratings.FindAsync(trip.Id, cancellationToken) : null;
        return new()
        {
            Trip = trip,
            Sight = sight,
            DriverPlace = sight.DriverPlace ? await places.FindLastAsync(trip.DriverId!.Value, cancellationToken) : null,
            DriverAverage = sight.Average ? await ratings.FindAverageAsync(trip.DriverId!.Value, cancellationToken) : null,
            Code = sight.Code ? code?.Digits : null,
            AttemptsLeft = sight.CodeEntry ? code?.AttemptsLeft ?? 0 : null,
            RiderFirstName = sight.Rider ? riderFirstName : null,
            Phone = sight.Phone ? phone : null,
            Rating = rating,
            RatingOpenUntil = sight.Rating && rating is null && trip.CanBeRated(clock.GetUtcNow()) ? trip.RatingEndsAt : null,
        };
    }

    private static TripSight SightOf(Trip trip, TripActor reader) =>
        TripSight.Of(trip.State, reader.Kind == TripActorKind.Rider ? AccountKind.Rider : AccountKind.Driver);

    private async Task<string?> AskNameAsync(Guid rider, CancellationToken cancellationToken) =>
        (await names.FindAsync(AccountKind.Rider, [rider], cancellationToken)).GetValueOrDefault(rider);

    /// <summary>The number of the other party as it is now. Null when nobody has the account any more.</summary>
    private async Task<PhoneNumber?> AskPhoneAsync(Trip trip, TripActor reader, CancellationToken cancellationToken)
    {
        var (kind, account) = reader.Kind == TripActorKind.Rider
            ? (AccountKind.Driver, trip.DriverId!.Value)
            : (AccountKind.Rider, trip.RiderId);
        return (await contacts.FindAsync(kind, account, cancellationToken))?.Phone;
    }
}
