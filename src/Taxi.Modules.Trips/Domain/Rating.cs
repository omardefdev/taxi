using Taxi.Shared.Errors;
using Taxi.Shared.Maps;
using Taxi.Shared.Requests;
using Taxi.Shared.Trips;

namespace Taxi.Modules.Trips.Domain;

/// <summary>What the rider marked. A criterion that the rider left out has no mark.</summary>
internal sealed class RatingMark
{
    public Guid RatingId { get; init; }

    public required RatingCriterion Criterion { get; init; }

    public required bool IsGood { get; init; }
}

/// <summary>
/// What a rider thinks of a ride (F-11). Nobody changes it after it was sent. It is no record, because the comment says
/// something about a person.
/// </summary>
internal sealed class Rating
{
    public const int FewestStars = 1;
    public const int MostStars = 5;
    public const int LongestComment = 500;

    // A list that grows, because the database fills it one by one.
    private readonly List<RatingMark> _marks = [];

    private Rating()
    {
    }

    public required Guid Id { get; init; }

    public required Guid TripId { get; init; }

    /// <summary>Always the rider. A driver rates from F-28 on.</summary>
    public required AccountKind RaterKind { get; init; }

    public required Guid RaterId { get; init; }

    /// <summary>The driver of the trip, for the average.</summary>
    public required Guid DriverId { get; init; }

    public required int Stars { get; init; }

    public string? Comment { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    public IReadOnlyList<RatingMark> Marks => _marks;

    /// <summary>The rating of a trip by its rider. The trip has none yet.</summary>
    /// <param name="trip">A trip of the rider.</param>
    /// <param name="wish">What the rider sent, checked.</param>
    /// <param name="now">The moment.</param>
    public static Rating Of(Trip trip, RatingWish wish, DateTimeOffset now)
    {
        if (trip is not { State: TripState.Completed, DriverId: { } driver })
        {
            throw new AppException(TripErrors.InvalidTransition);
        }

        if (!trip.CanBeRated(now))
        {
            throw new AppException(TripErrors.RatingClosed);
        }

        var rating = new Rating
        {
            Id = Guid.CreateVersion7(now),
            TripId = trip.Id,
            RaterKind = AccountKind.Rider,
            RaterId = trip.RiderId,
            DriverId = driver,
            Stars = wish.Stars,
            Comment = wish.Comment,
            CreatedAt = now,
        };
        rating._marks.AddRange(wish.Marks);
        return rating;
    }
}

/// <summary>What a rider sent as a rating, checked and clean. It is no record, because it holds the comment.</summary>
internal sealed class RatingWish
{
    private RatingWish()
    {
    }

    public required int Stars { get; init; }

    public required IReadOnlyList<RatingMark> Marks { get; init; }

    /// <summary>One line of 1 to 500 characters, or null.</summary>
    public required string? Comment { get; init; }

    /// <summary>Reads it, or fails with <c>common.validation_failed</c> and every field that is wrong.</summary>
    public static RatingWish Read(int stars, IReadOnlyList<RatingMark> marks, string? comment)
    {
        var clean = PlaceName.Clean(comment);
        new Validation()
            .Require(stars is >= Rating.FewestStars and <= Rating.MostStars, "stars", FieldError.OutOfRange(Rating.FewestStars, Rating.MostStars))
            .Require(marks.All(mark => Enum.IsDefined(mark.Criterion)), "criteria", FieldError.UnknownValue)
            .Require(marks.DistinctBy(mark => mark.Criterion).Count() == marks.Count, "criteria", TripErrors.CriterionTwice)
            .Require(clean.Length <= Rating.LongestComment, "comment", FieldError.OutOfRange(0, Rating.LongestComment))
            .Require(PlaceName.IsPlainText(clean), "comment", FieldError.Malformed)
            .ThrowIfAny();
        return new() { Stars = stars, Marks = marks, Comment = clean.Length > 0 ? clean : null };
    }
}

/// <summary>The average of a driver, as a rider sees it (PLAN-20 section 3.11).</summary>
internal static class AverageRating
{
    /// <summary>Fewer ratings make no average that says something. The app calls such a driver new.</summary>
    private const int FewestRatings = 5;

    /// <summary>The mean with one decimal, where a half goes up. Null before the fifth rating.</summary>
    /// <param name="count">So many ratings the driver has.</param>
    /// <param name="stars">All their stars together.</param>
    public static decimal? Of(int count, long stars) =>
        count < FewestRatings ? null : Math.Round((decimal)stars / count, 1, MidpointRounding.AwayFromZero);
}
