using Taxi.Modules.Trips.Application;
using Taxi.Modules.Trips.Domain;
using Taxi.Shared.Catalog;
using Taxi.Shared.Primitives;
using Taxi.Shared.Requests;
using Taxi.Shared.Tracking;
using Taxi.Shared.Trips;

namespace Taxi.Modules.Trips.Api;

// What a party of a trip gets (PLAN-16 section 3.7). No answer has the text of a reason or the reason of a lower
// amount. The answers with a place are no records: a record would write it into every log line that names it.

/// <summary>A trip as the reader may see it. A member that is not for the reader, or not known yet, is null.</summary>
internal sealed class TripAnswer
{
    public required Guid Id { get; init; }

    /// <summary>The trip number, which people can read to each other.</summary>
    public required long Number { get; init; }

    public required TripState State { get; init; }

    /// <summary>It grows with every change. A message of the realtime channel has the same one, so an app keeps the newest.</summary>
    public required long Sequence { get; init; }

    public required TripMoments Moments { get; init; }

    public required GeoPoint Pickup { get; init; }

    public required GeoPoint Dropoff { get; init; }

    public required PlannedRouteAnswer PlannedRoute { get; init; }

    public required TripServiceTypeAnswer ServiceType { get; init; }

    /// <summary>What the rider confirmed. The final fare follows the actual trip.</summary>
    public required Money EstimatedFare { get; init; }

    public required PaymentMethod PaymentMethod { get; init; }

    /// <summary>For the rider while a driver holds the trip, and in a completed trip.</summary>
    public TripVehicleAnswer? Vehicle { get; init; }

    /// <summary>Only for the rider, while a driver holds the trip and in a completed trip.</summary>
    public TripDriverAnswer? Driver { get; init; }

    /// <summary>Only for the driver.</summary>
    public TripRiderAnswer? Rider { get; init; }

    /// <summary>
    /// The trip code, only for the rider, until the ride starts. The rider tells it to the driver in the vehicle. Null when
    /// nobody can read it. The company issues a new one then.
    /// </summary>
    public string? Code { get; init; }

    /// <summary>Only for the driver, while he waits at the pickup point.</summary>
    public CodeEntryAnswer? CodeEntry { get; init; }

    /// <summary>
    /// For the rider only, while the driver comes or drives. It can be old, so an app shows the age of its moment. Null
    /// when the driver never sent a place.
    /// </summary>
    public DriverPlaceAnswer? DriverPlace { get; init; }

    /// <summary>From the end of the ride on.</summary>
    public FinalFareAnswer? FinalFare { get; init; }

    /// <summary>Only of a completed trip.</summary>
    public CollectedCashAnswer? CollectedCash { get; init; }

    /// <summary>The number of the invoice, which people can read to each other. Only of a completed trip.</summary>
    public long? InvoiceNumber { get; init; }

    /// <summary>What the rider said about the ride. Only for the rider.</summary>
    public RatingAnswer? Rating { get; init; }

    /// <summary>Until when the rider can rate the trip, this moment included. Null when that is not possible.</summary>
    public DateTimeOffset? RatingOpenUntil { get; init; }

    /// <summary>Only of a cancelled trip.</summary>
    public CancellationAnswer? Cancellation { get; init; }

    /// <summary>Only for the driver, while he waits at the pickup point.</summary>
    public NoShowAnswer? NoShow { get; init; }

    /// <summary>A trip for one of its two parties.</summary>
    /// <param name="seen">What the party sees of the trip.</param>
    /// <param name="language">The language of the reader.</param>
    public static TripAnswer Of(SeenTrip seen, Language language) => Of(seen.Trip, seen, language);

    private static TripAnswer Of(Trip trip, SeenTrip seen, Language language) => new()
    {
        Id = trip.Id,
        Number = trip.Number,
        State = trip.State,
        Sequence = trip.RowVersion,
        Moments = new(
            trip.RequestedAt,
            trip.SearchingAt,
            trip.AcceptedAt,
            trip.ArrivedAt,
            trip.StartedAt,
            trip.EndedAt,
            trip.CompletedAt,
            trip.CancelledAt,
            trip.NoDriverFoundAt),
        Pickup = trip.Pickup,
        Dropoff = trip.Dropoff,
        PlannedRoute = new() { DistanceMetres = trip.PlannedMetres, DurationSeconds = trip.PlannedSeconds, Line = trip.PlannedLine },
        ServiceType = new(trip.ServiceTypeId, new RecordNames(trip.ServiceTypeArabic, trip.ServiceTypeEnglish).In(language), trip.Capacity),
        EstimatedFare = trip.MoneyOf(trip.EstimatedFare),
        PaymentMethod = trip.PaymentMethod,
        Vehicle = seen.Sight.Vehicle ? VehicleOf(trip, language) : null,
        Driver = seen.Sight.Driver
            ? new() { FirstName = trip.DriverFirstName, AverageRating = seen.DriverAverage, Phone = seen.Phone?.Value }
            : null,
        Rider = seen.Sight.Rider ? new() { FirstName = seen.RiderFirstName, Phone = seen.Phone?.Value } : null,
        Code = seen.Code,
        CodeEntry = seen.AttemptsLeft is { } attempts ? new(trip.CodeLength, attempts) : null,
        DriverPlace = seen.DriverPlace is { } place ? new() { Place = place.Place, At = place.At } : null,
        FinalFare = FinalFareOf(trip),
        CollectedCash = trip is { ReceivedAmount: { } received, UncollectedAmount: { } uncollected }
            ? new(trip.MoneyOf(received), trip.MoneyOf(uncollected))
            : null,
        InvoiceNumber = seen.Sight.Invoice ? trip.InvoiceNumber : null,
        Rating = seen.Rating is { } rating ? RatingAnswer.Of(rating) : null,
        RatingOpenUntil = seen.RatingOpenUntil,
        Cancellation = trip is { CancelledByKind: { } by, CancellationReason: { } reason } ? new(by, reason) : null,
        NoShow = seen.Sight.NoShow && trip.NoShowPossibleFrom is { } from
            ? new(from, trip.NoShowReportedAt)
            : null,
    };

    private static TripVehicleAnswer? VehicleOf(Trip trip, Language language) =>
        trip is { VehiclePlate: { } plate, VehicleTypeArabic: { } type, VehicleColour: { } colour }
            ? new(
                plate,
                new RecordNames(type, trip.VehicleTypeEnglish).In(language),
                colour,
                VehicleColours.NameOf(colour).In(language),
                trip.VehicleMark)
            : null;

    private static FinalFareAnswer? FinalFareOf(Trip trip) => trip.FinalFare is { } total
        ? new()
        {
            Total = trip.MoneyOf(total),
            FlagFall = trip.MoneyOf(trip.FlagFallPart!.Value),
            Distance = trip.MoneyOf(trip.DistancePart!.Value),
            Time = trip.MoneyOf(trip.TimePart!.Value),
            Minimum = trip.MoneyOf(trip.MinimumPart!.Value),
            Rounding = trip.MoneyOf(trip.RoundingPart!.Value),
            DistanceMetres = trip.FinalMetres!.Value,
            DurationSeconds = trip.FinalSeconds!.Value,
            DistanceMethod = trip.DistanceMethod!.Value,
        }
        : null;
}

/// <summary>The driver as the rider may see him. It is no record, because it holds a name and a number.</summary>
internal sealed class TripDriverAnswer
{
    /// <summary>The first name alone, as it was when he took the trip. Null when it is not known.</summary>
    public required string? FirstName { get; init; }

    /// <summary>
    /// The mean of all stars of the driver, with one decimal. Null before his fifth rating and in a completed trip. An app
    /// says then that the driver is new.
    /// </summary>
    public required decimal? AverageRating { get; init; }

    /// <summary>
    /// The phone number in the international form, for a call about this trip. Only while the driver holds the trip, and null
    /// in a completed trip or when it is not known. An app calls with the newest answer alone and keeps no number.
    /// </summary>
    public required string? Phone { get; init; }
}

/// <summary>The rider as the driver may see them. It is no record, because it holds a name and a number.</summary>
internal sealed class TripRiderAnswer
{
    /// <summary>The first name alone. Null when it is not known.</summary>
    public required string? FirstName { get; init; }

    /// <summary>
    /// The phone number in the international form, for a call about this trip. Only while the driver holds the trip, and null
    /// in a completed or a cancelled trip or when it is not known. An app calls with the newest answer alone and keeps no number.
    /// </summary>
    public required string? Phone { get; init; }
}

/// <summary>What the driver needs to type the code of the rider. It never says the code.</summary>
/// <param name="Length">So many digits the code has.</param>
/// <param name="AttemptsLeft">So many wrong codes the driver may still type. 0 says that the company has to issue a new code.</param>
internal sealed record CodeEntryAnswer(int Length, int AttemptsLeft);

/// <summary>What the rider said about the ride. It is no record, because it holds a comment.</summary>
internal sealed class RatingAnswer
{
    /// <summary>1 to 5.</summary>
    public required int Stars { get; init; }

    /// <summary>What the rider marked. A criterion that the rider left out is not there.</summary>
    public required IReadOnlyList<CriterionMark> Criteria { get; init; }

    public required string? Comment { get; init; }

    public static RatingAnswer Of(Rating rating) => new()
    {
        Stars = rating.Stars,
        Criteria = [.. rating.Marks.OrderBy(mark => mark.Criterion).Select(mark => new CriterionMark(mark.Criterion, mark.IsGood))],
        Comment = rating.Comment,
    };
}

/// <summary>One criterion of a rating with the mark of the rider.</summary>
/// <param name="Criterion">What it is about.</param>
/// <param name="IsGood">Whether it was good.</param>
internal sealed record CriterionMark(RatingCriterion Criterion, bool IsGood);

/// <summary>Where the driver of a trip is. <c>DriverLocationUpdated</c> of the realtime channel says the next place.</summary>
internal sealed class DriverPlaceAnswer
{
    public required GeoPoint Place { get; init; }

    /// <summary>The moment that counts for the place, by the clock of the server.</summary>
    public required DateTimeOffset At { get; init; }
}

/// <summary>The open trips of the caller, the newest first. A driver has one at most.</summary>
internal sealed class CurrentTripsAnswer
{
    public required IReadOnlyList<TripAnswer> Items { get; init; }
}

/// <summary>When the trip came into each state. A state that it never had, or that a driver took back, has no moment.</summary>
/// <param name="RequestedAt">The request.</param>
/// <param name="SearchingAt">The search for a driver began. It begins again when a driver gives the trip back.</param>
/// <param name="AcceptedAt">A driver took the trip.</param>
/// <param name="ArrivedAt">The driver was at the pickup point.</param>
/// <param name="StartedAt">The ride began.</param>
/// <param name="EndedAt">The ride ended.</param>
/// <param name="CompletedAt">The cash was confirmed.</param>
/// <param name="CancelledAt">The trip was cancelled.</param>
/// <param name="NoDriverFoundAt">The search ended without a driver.</param>
internal sealed record TripMoments(
    DateTimeOffset RequestedAt,
    DateTimeOffset? SearchingAt,
    DateTimeOffset? AcceptedAt,
    DateTimeOffset? ArrivedAt,
    DateTimeOffset? StartedAt,
    DateTimeOffset? EndedAt,
    DateTimeOffset? CompletedAt,
    DateTimeOffset? CancelledAt,
    DateTimeOffset? NoDriverFoundAt);

/// <summary>The route that the estimate was made with.</summary>
internal sealed class PlannedRouteAnswer
{
    public required int DistanceMetres { get; init; }

    /// <summary>The time without traffic.</summary>
    public required int DurationSeconds { get; init; }

    /// <summary>The whole way as an encoded polyline with six decimals.</summary>
    public required string Line { get; init; }
}

/// <summary>The service type as it was at the request.</summary>
/// <param name="Id">Its identifier.</param>
/// <param name="Name">Its name in the language of the request.</param>
/// <param name="Capacity">The most passengers.</param>
internal sealed record TripServiceTypeAnswer(Guid Id, string Name, int Capacity);

/// <summary>How to know the vehicle in the street.</summary>
/// <param name="Plate">Its plate, with Western digits.</param>
/// <param name="TypeName">The name of its vehicle type in the language of the request.</param>
/// <param name="Colour">Its colour.</param>
/// <param name="ColourName">The name of the colour in the language of the request.</param>
/// <param name="Mark">Its distinguishing mark, when it has one.</param>
internal sealed record TripVehicleAnswer(string Plate, string TypeName, VehicleColour Colour, string ColourName, string? Mark);

/// <summary>The final fare. Its five parts add up to it.</summary>
internal sealed class FinalFareAnswer
{
    /// <summary>What the rider pays.</summary>
    public required Money Total { get; init; }

    public required Money FlagFall { get; init; }

    public required Money Distance { get; init; }

    public required Money Time { get; init; }

    /// <summary>What the minimum fare adds, or zero.</summary>
    public required Money Minimum { get; init; }

    /// <summary>What the rounding adds. It can be below zero.</summary>
    public required Money Rounding { get; init; }

    /// <summary>The metres that counted.</summary>
    public required int DistanceMetres { get; init; }

    /// <summary>The seconds that counted.</summary>
    public required int DurationSeconds { get; init; }

    /// <summary>How the metres were found.</summary>
    public required DistanceMethod DistanceMethod { get; init; }
}

/// <summary>The cash that the driver confirmed.</summary>
/// <param name="Received">What the driver received.</param>
/// <param name="Uncollected">The final fare less the received amount.</param>
internal sealed record CollectedCashAnswer(Money Received, Money Uncollected);

/// <summary>Who ended the trip before its start, and why.</summary>
/// <param name="CancelledBy">The rider or the staff.</param>
/// <param name="Reason">The code of the reason.</param>
internal sealed record CancellationAnswer(TripActorKind CancelledBy, CancellationReason Reason);

/// <summary>The report that the rider did not come.</summary>
/// <param name="PossibleFrom">From this moment on the driver may report it.</param>
/// <param name="ReportedAt">When the driver did.</param>
internal sealed record NoShowAnswer(DateTimeOffset PossibleFrom, DateTimeOffset? ReportedAt);
