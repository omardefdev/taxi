using System.Text.RegularExpressions;
using Taxi.Modules.Trips.Domain;
using Taxi.Shared.Errors;
using Taxi.Shared.Requests;
using Taxi.Shared.Trips;

namespace Taxi.UnitTests;

/// <summary>AC-20-q and AC-20-r without a server: what a rating may say, and the average of a driver (PLAN-20 sections 3.10 and 3.11).</summary>
public partial class RatingTests
{
    [Fact]
    public void The_criteria_are_the_ones_of_the_specification_in_both_languages()
    {
        var rule = CriteriaRule().Match(Repository.Read("docs/spec/features/F-11-driver-rating.md")).Groups["list"].Value;

        var named = Criterion().Matches(rule).Select(found => new LocalizedText(
            found.Groups["ar"].Value, char.ToUpperInvariant(found.Groups["en"].Value[0]) + found.Groups["en"].Value[1..]));

        Assert.Equal(named, Enum.GetValues<RatingCriterion>().Select(RatingCriteria.NameOf));
        Assert.Equal(["SafeDriving", "GoodTreatment", "CleanVehicle", "Punctuality"], Enum.GetNames<RatingCriterion>());
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(5, true)]
    [InlineData(6, false)]
    public void A_rating_has_one_to_five_stars(int stars, bool isGood) => Assert.Equal(isGood ? "" : "stars: out_of_range", Refusal(stars));

    [Fact]
    public void A_criterion_comes_once_or_not_at_all()
    {
        Assert.Equal("", Refusal(marks: []));
        Assert.Equal("", Refusal(marks: [.. Enum.GetValues<RatingCriterion>().Select(criterion => Mark(criterion))]));
        Assert.Equal("criteria: malformed", Refusal(marks: [Mark(RatingCriterion.CleanVehicle), Mark(RatingCriterion.CleanVehicle, isGood: false)]));
        Assert.Equal("criteria: unknown_value", Refusal(marks: [Mark((RatingCriterion)4)]));
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("", null)]
    [InlineData(" \t\r\n ", null)]
    [InlineData("  سائق   ممتاز ", "سائق ممتاز")]
    [InlineData("one\r\ntwo\nthree", "one two three")]
    [InlineData("<b>good</b> & \"quick\"", "<b>good</b> & \"quick\"")]
    public void A_comment_is_one_clean_line_or_none(string? typed, string? kept) =>
        Assert.Equal(kept, RatingWish.Read(5, [], typed).Comment);

    [Fact]
    public void A_comment_has_five_hundred_characters_at_most()
    {
        Assert.Equal("", Refusal(comment: "  " + new string('ن', 500) + " "));
        Assert.Equal("comment: out_of_range", Refusal(comment: new string('ن', 501)));
        // Every wrong field is named at once.
        Assert.Equal(
            "comment: out_of_range, criteria: unknown_value, stars: out_of_range",
            Refusal(9, [Mark((RatingCriterion)9)], new string('x', 501)));
    }

    [Theory]
    [InlineData(0, 0, null)]
    [InlineData(4, 20, null)]
    // F-11/AC-2: four times five stars and once three.
    [InlineData(5, 23, "4.6")]
    [InlineData(5, 25, "5.0")]
    [InlineData(5, 5, "1.0")]
    // 4.65 goes up, and so does 4.45, which the usual rounding of the platform takes down to 4.4.
    [InlineData(20, 93, "4.7")]
    [InlineData(20, 89, "4.5")]
    // 4.649
    [InlineData(1000, 4649, "4.6")]
    public void The_average_has_one_decimal_and_a_half_goes_up(int count, long stars, string? expected) =>
        Assert.Equal(expected, AverageRating.Of(count, stars)?.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture));

    [Fact]
    public void Only_a_completed_trip_takes_a_rating_and_only_in_time()
    {
        var wish = RatingWish.Read(4, [Mark(RatingCriterion.CleanVehicle)], "نظيفة");
        foreach (var state in Enum.GetValues<TripState>().Where(state => state != TripState.Completed))
        {
            var open = TripSample.In(state);
            Assert.Equal("trips.invalid_transition", Assert.Throws<AppException>(() => Rating.Of(open, wish, TripSample.Next(open))).Error.Code);
        }

        var trip = TripSample.In(TripState.Completed);
        var last = trip.CompletedAt!.Value.AddHours(72);
        Assert.Equal(last, trip.RatingEndsAt);
        var rating = Rating.Of(trip, wish, last);
        Assert.Equal(
            (trip.Id, AccountKind.Rider, trip.RiderId, trip.DriverId, 4, "نظيفة", last),
            (rating.TripId, rating.RaterKind, rating.RaterId, rating.DriverId, rating.Stars, rating.Comment, rating.CreatedAt));
        Assert.Equal("trips.rating_closed", Assert.Throws<AppException>(() => Rating.Of(trip, wish, last.AddMicroseconds(1))).Error.Code);
    }

    [Theory]
    [InlineData("0123", 4, "0123")]
    [InlineData(" 0123\t", 4, "0123")]
    [InlineData("٠١٢٣", 4, "0123")]
    [InlineData("۰۱۲۳", 4, "0123")]
    [InlineData("١23٤5٦", 6, "123456")]
    [InlineData("123", 4, null)]
    [InlineData("12345", 4, null)]
    [InlineData("1234", 6, null)]
    [InlineData("12 34", 4, null)]
    [InlineData("12a4", 4, null)]
    [InlineData("-123", 4, null)]
    [InlineData("१२३४", 4, null)]
    [InlineData("", 4, null)]
    public void A_typed_code_counts_in_both_forms_of_the_digits(string typed, int length, string? digits) =>
        Assert.Equal(digits, TripCode.Read(typed, length));

    private static RatingMark Mark(RatingCriterion criterion, bool isGood = true) => new() { Criterion = criterion, IsGood = isGood };

    /// <summary>The fields that are wrong, or nothing.</summary>
    private static string Refusal(int stars = 5, IReadOnlyList<RatingMark>? marks = null, string? comment = null) =>
        Record.Exception(() => RatingWish.Read(stars, marks ?? [], comment)) switch
        {
            null => "",
            AppException failure => string.Join(", ", failure.Fields!.SelectMany(field => field.Value.Select(error => $"{field.Key}: {error.Code}"))),
            var other => throw other,
        };

    [GeneratedRegex(@"\*\*BR-3\*\* \[proposed\] — The criteria are (?<list>.+?)\. The rider")]
    private static partial Regex CriteriaRule();

    [GeneratedRegex(@"(?:, and |, |^)(?<en>[a-z ]+) \((?<ar>[^)]+)\)")]
    private static partial Regex Criterion();
}
