using Taxi.Modules.Trips.Domain;
using Taxi.Shared.Catalog;
using Taxi.Shared.Errors;
using Taxi.Shared.Primitives;
using Taxi.Shared.Trips;

namespace Taxi.UnitTests;

/// <summary>The guard of each step, and what a trip keeps of it (PLAN-16 sections 3.8 to 3.14).</summary>
public class TripGuardTests
{
    private static readonly TripActor Rider = TripSample.ActorOf(TripActorKind.Rider);
    private static readonly TripActor Driver = TripSample.ActorOf(TripActorKind.Driver);
    private static readonly TripActor Staff = TripSample.ActorOf(TripActorKind.Staff);

    [Theory]
    [InlineData(true, true, false, AcceptOutcome.DriverGaveItBack)]
    [InlineData(false, true, false, AcceptOutcome.DriverHoldsAnotherTrip)]
    [InlineData(false, false, false, AcceptOutcome.VehicleUnknown)]
    public void An_acceptance_that_is_refused_says_why(bool gaveItBack, bool holdsAnother, bool knowsVehicle, AcceptOutcome outcome)
    {
        var trip = TripSample.In(TripState.Searching);

        var refusal = Assert.Throws<AcceptRefusedException>(() => trip.Take(new AcceptAct
        {
            Actor = Driver,
            At = TripSample.Next(trip),
            GaveItBack = gaveItBack,
            HoldsAnotherTrip = holdsAnother,
            Vehicle = knowsVehicle ? TripSample.Vehicle : null,
            DriverFirstName = null,
        }));

        Assert.Equal((outcome, TripState.Searching, null), (refusal.Outcome, trip.State, trip.DriverId));
    }

    [Fact]
    public void A_trip_keeps_its_driver_and_the_vehicle_until_he_gives_it_back()
    {
        var trip = TripSample.In(TripState.Arrived);
        trip.Take(new ReportNoShowAct { Actor = Driver, At = TripSample.Next(trip) });
        Assert.Equal(
            (TripSample.Driver, TripSample.Vehicle.Id, "123456", "كيا ريو", "Kia Rio", VehicleColour.White, "خط أصفر"),
            (trip.DriverId, trip.VehicleId, trip.VehiclePlate, trip.VehicleTypeArabic, trip.VehicleTypeEnglish, trip.VehicleColour, trip.VehicleMark));
        Assert.NotNull(trip.NoShowReportedAt);
        var at = TripSample.Next(trip);

        trip.Take(new GiveBackAct { Actor = Driver, At = at, Reason = CancellationReason.DriverEmergency });

        Assert.Equal((TripState.Searching, at), (trip.State, trip.SearchingAt));
        Assert.All(
            [
                trip.DriverId, trip.DriverFirstName, trip.VehicleId, trip.VehiclePlate, trip.VehicleTypeArabic, trip.VehicleTypeEnglish,
                trip.VehicleColour, trip.VehicleMark, trip.AcceptedAt, trip.ArrivedAt, trip.NoShowReportedAt, trip.CancellationReason,
            ],
            (object? value) => Assert.Null(value));
    }

    [Theory]
    // One metre of a latitude is about 0.000009 degrees.
    [InlineData(33.05, null, "to Arrived")]
    [InlineData(33.05134, null, "to Arrived")]
    [InlineData(33.05136, 152, "trips.not_at_pickup")]
    [InlineData(33.06, 1112, "trips.not_at_pickup")]
    [InlineData(null, null, "trips.not_at_pickup")]
    public void A_driver_arrives_within_the_radius_that_the_trip_keeps(double? latitude, int? metres, string expected)
    {
        var trip = TripSample.In(TripState.Accepted);
        var act = new ArriveAct { Actor = Driver, At = TripSample.Next(trip), Place = latitude is { } lat ? new(lat, 36.05) : null };

        var refusal = Record.Exception(() => trip.Take(act)) as AppException;

        Assert.Equal((expected, metres), (refusal?.Error.Code ?? $"to {trip.State}", refusal?.DistanceMetres));
    }

    [Fact]
    public void A_wrong_code_starts_no_trip()
    {
        var trip = TripSample.In(TripState.Arrived);

        AssertRefused("trips.code_wrong", () => trip.Take(new StartAct { Actor = Driver, At = TripSample.Next(trip), IsCodeRight = false }));

        Assert.Equal((TripState.Arrived, null), (trip.State, trip.StartedAt));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(999, 0)]
    [InlineData(1_000, 1)]
    [InlineData(961_999, 961)]
    public void The_end_counts_whole_seconds_and_the_metres_that_count(int milliseconds, int seconds)
    {
        var trip = TripSample.In(TripState.InProgress);
        var at = trip.StartedAt!.Value.AddMilliseconds(milliseconds);
        Assert.Equal(seconds, trip.SecondsUntil(at));

        trip.Take(TripSample.End(Driver, at, TripSample.FareOf(390), distance: TripSample.Matched(12_000)));

        Assert.Equal((12_000, seconds, DistanceMethod.Matched, 390m), (trip.FinalMetres, trip.FinalSeconds, trip.DistanceMethod, trip.FinalFare));
        Assert.Equal((100m, 200m, 80m, 0m, 0m), (trip.FlagFallPart, trip.DistancePart, trip.TimePart, trip.MinimumPart, trip.RoundingPart));
    }

    /// <summary>PLAN-21 sections 3.6 and 3.8: the metres that count, their method, and what else the trip keeps.</summary>
    [Fact]
    public void The_trip_keeps_what_the_measurement_saw()
    {
        var matched = Ended(TripSample.Matched(12_000));
        Assert.Equal((DistanceMethod.Matched, 12_000, 12_000, 9_000, 90), Of(matched));
        Assert.Equal((200, 180, 1), (matched.TracePoints, matched.CleanedPoints, matched.BridgedGaps));

        var weak = Ended(TripSample.Matched(12_000) with { IsMatched = false, MatchConfidence = 40 });
        Assert.Equal((DistanceMethod.CleanedPoints, 9_000, 12_000, 9_000, 40), Of(weak));

        var alone = Ended(new() { TracePoints = 7, CleanedPoints = 1, IsMatched = false, CleanedMetres = 0, BridgedGaps = 0 });
        Assert.Equal((DistanceMethod.CleanedPoints, 0, null, 0, null), Of(alone));

        var none = Ended(new() { TracePoints = 0, CleanedPoints = 0, IsMatched = false, CleanedMetres = 0, BridgedGaps = 0 });
        Assert.Equal((DistanceMethod.Planned, 10_000, null, null, null), Of(none));
        Assert.Equal((0, 0, 0), (none.TracePoints, none.CleanedPoints, none.BridgedGaps));

        // The version before PLAN-21 reads this column, and knows one method.
        Assert.All([matched, weak, alone, none], trip => Assert.Equal(DistanceMethod.Planned, trip.MethodForBefore));

        static (DistanceMethod?, int?, int?, int?, int?) Of(Trip trip) =>
            (trip.DistanceMethod, trip.FinalMetres, trip.MatchedMetres, trip.CleanedMetres, trip.MatchConfidence);

        static Trip Ended(Taxi.Shared.Tracking.MeasuredDistance distance)
        {
            var trip = TripSample.In(TripState.InProgress);
            trip.Take(TripSample.End(Driver, TripSample.Next(trip), TripSample.FareOf(390), distance: distance));
            return trip;
        }
    }

    /// <summary>AC-21-l and C-15/BR-6: exactly the percent is no alert.</summary>
    [Theory]
    [InlineData(380, 500, 30, true)]
    [InlineData(380, 380, 30, false)]
    [InlineData(300, 390, 30, false)]
    [InlineData(300, 390.01, 30, true)]
    [InlineData(300, 400, 30, true)]
    [InlineData(300, 210, 30, false)]
    [InlineData(300, 200, 30, true)]
    [InlineData(300, 400, 34, false)]
    [InlineData(300, 320, 5, true)]
    [InlineData(300, 0, 100, false)]
    [InlineData(0, 0, 30, false)]
    [InlineData(0, 10, 200, true)]
    public void A_fare_is_far_from_its_estimate_above_the_percent_in_either_direction(double estimate, double fare, int percent, bool isFar)
    {
        Assert.Equal(isFar, Trip.IsFarFrom((decimal)estimate, (decimal)fare, percent));
    }

    /// <summary>AC-21-k and AC-21-l. The estimate is 380.</summary>
    [Fact]
    public void An_end_can_have_each_reason_both_and_none()
    {
        Taxi.Shared.Tracking.MeasuredDistance none = new() { TracePoints = 0, CleanedPoints = 0, IsMatched = false, CleanedMetres = 0, BridgedGaps = 0 };
        Assert.Equal([], After(TripSample.Matched(10_000), 490));
        Assert.Equal([TripAttention.FareDifference], After(TripSample.Matched(10_000), 500));
        Assert.Equal([TripAttention.NoUsablePoints], After(none, 380));
        Assert.Equal([TripAttention.FareDifference, TripAttention.NoUsablePoints], After(none, 500));
        // It stood on one spot. That is a measured ride.
        Assert.Equal([], After(none with { TracePoints = 9, CleanedPoints = 1 }, 380));

        static IReadOnlyList<TripAttention> After(Taxi.Shared.Tracking.MeasuredDistance distance, decimal fare)
        {
            var trip = TripSample.In(TripState.InProgress);
            var act = TripSample.End(Driver, TripSample.Next(trip), TripSample.FareOf(fare), distance: distance);
            trip.Take(act);
            return trip.AttentionAfter(act);
        }
    }

    /// <summary>AC-21-d and C-15/AC-8. The seconds are those of the phone, and its clock is this far away from the right one.</summary>
    [Theory]
    [InlineData(0)]
    [InlineData(-600)]
    [InlineData(600)]
    [InlineData(-800_000_000)]
    public void A_ride_ends_at_its_press_whatever_the_clock_of_the_phone_says(int away)
    {
        // Twenty minutes of a ride, whose end arrives four minutes after its press.
        var (started, arrived) = (TripSample.Start, TripSample.Start.AddMinutes(24));

        Assert.Equal(started.AddMinutes(20), EndPress.EndOf(new(started.AddMinutes(20).AddSeconds(away), arrived.AddSeconds(away)), started, arrived));
        // The network took a second of the way, which nobody can tell from the ride.
        Assert.Equal(started.AddMinutes(20).AddSeconds(1), EndPress.EndOf(
            new(started.AddMinutes(20).AddSeconds(away), arrived.AddSeconds(away - 1)), started, arrived));
        Assert.Equal(started, EndPress.EndOf(new(started.AddSeconds(away), arrived.AddSeconds(away)), started, arrived));
    }

    [Fact]
    public void Without_a_press_that_can_be_believed_the_ride_ends_at_the_arrival()
    {
        var (started, arrived) = (TripSample.Start, TripSample.Start.AddMinutes(24));

        Assert.Equal(arrived, EndPress.EndOf(null, started, arrived));
        // Before the start, after its own sending, and in years that no phone has.
        Assert.Equal(arrived, EndPress.EndOf(new(started.AddMilliseconds(-1), arrived), started, arrived));
        Assert.Equal(arrived, EndPress.EndOf(new(arrived.AddMinutes(1), arrived), started, arrived));
        Assert.Equal(arrived, EndPress.EndOf(new(DateTimeOffset.MinValue, DateTimeOffset.MaxValue), started, arrived));
        Assert.Equal(arrived, EndPress.EndOf(new(DateTimeOffset.MaxValue, DateTimeOffset.MinValue), started, arrived));
    }

    [Fact]
    public void A_final_fare_in_another_currency_is_a_mistake_of_the_code()
    {
        var trip = TripSample.In(TripState.InProgress);

        Assert.Throws<InvalidOperationException>(() => trip.Take(TripSample.End(Driver, TripSample.Next(trip), TripSample.FareOf(390, "USD"))));
    }

    [Theory]
    [InlineData("380", "SYP", null, "0 null")]
    [InlineData("380", "SYP", "لا يهم", "0 null")]
    [InlineData("300", "SYP", " نقص  النقد ", "80 نقص النقد")]
    [InlineData("0", "SYP", "x", "380 x")]
    [InlineData("379.99", "SYP", null, "lowerAmountReason: required")]
    [InlineData("300", "SYP", "  ", "lowerAmountReason: required")]
    [InlineData("300", "SYP", "\u0007", "lowerAmountReason: malformed")]
    [InlineData("380.01", "SYP", "x", "received: out_of_range")]
    [InlineData("-0.01", "SYP", "x", "received: out_of_range")]
    [InlineData("380", "USD", null, "received: unknown_value")]
    public void The_cash_is_the_final_fare_or_less_with_a_reason(string amount, string currency, string? reason, string expected)
    {
        var trip = TripSample.In(TripState.AwaitingPayment);
        var act = new CompleteAct
        {
            Actor = Driver,
            At = TripSample.Next(trip),
            Cash = new(new(decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture), currency), reason),
        };

        Assert.Equal(expected, Answer(() =>
        {
            var written = trip.Take(act)!;
            Assert.Null(written.ReasonText);
            Assert.Equal(380m, trip.ReceivedAmount + trip.UncollectedAmount);
            Assert.Equal((TripActorKind.Driver, TripSample.Driver), (trip.ConfirmedByKind, trip.ConfirmedById));
            return string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{trip.UncollectedAmount:0.##} {written.LowerAmountReason ?? "null"}");
        }));
    }

    [Fact]
    public void Every_reason_belongs_to_one_actor_and_only_another_reason_needs_a_text()
    {
        foreach (var (reason, actor) in from reason in Enum.GetValues<CancellationReason>() from actor in new[] { Rider, Staff, Driver } select (reason, actor))
        {
            var isOwn = CancellationReasons.ActorOf(reason) == actor.Kind;
            foreach (var text in new[] { null, "نص", new string('ا', 200), new string('ا', 201) })
            {
                var trip = TripSample.In(TripState.Accepted);
                var at = TripSample.Next(trip);
                TripAct act = actor == Driver
                    ? new GiveBackAct { Actor = actor, At = at, Reason = reason, Text = text }
                    : new CancelAct { Actor = actor, At = at, Reason = reason, Text = text };

                var answer = Answer(() => trip.Take(act)!.ReasonText ?? "no text");

                var expected = !isOwn ? "reason: unknown_value"
                    : !CancellationReasons.NeedsText(reason) ? "no text"
                    : text is null ? "text: required"
                    : text.Length > 200 ? "text: out_of_range"
                    : text;
                Assert.Equal((reason, expected), (reason, answer));
            }
        }
    }

    [Fact]
    public void Staff_help_a_driver_only_with_a_reason()
    {
        foreach (var (state, step) in new[] { (TripState.InProgress, TripStep.End), (TripState.AwaitingPayment, TripStep.Complete) })
        {
            foreach (var (text, expected) in new[] { (null, "reason: required"), (new string('x', 201), "reason: out_of_range"), (" الهاتف  معطل ", "الهاتف معطل") })
            {
                var trip = TripSample.In(state);
                var at = TripSample.Next(trip);
                TripAct act = step == TripStep.End
                    ? TripSample.End(Staff, at, TripSample.FareOf(380), text)
                    : new CompleteAct { Actor = Staff, At = at, HelpReason = text, Cash = new(new(300, "SYP"), "نقص") };

                Assert.Equal(expected, Answer(() => trip.Take(act)!.ReasonText!));
            }
        }
    }

    [Fact]
    public void A_report_waits_for_the_minutes_of_the_trip_and_counts_once()
    {
        var trip = TripSample.In(TripState.Arrived);
        var possible = trip.ArrivedAt!.Value.AddMinutes(10);
        Assert.Equal(possible, trip.NoShowPossibleFrom);

        var refusal = AssertRefused("trips.no_show_too_early", () => trip.Take(new ReportNoShowAct { Actor = Driver, At = possible.AddSeconds(-1) }));
        Assert.Equal(TimeSpan.FromSeconds(1), refusal.RetryAfter);

        Assert.NotNull(trip.Take(new ReportNoShowAct { Actor = Driver, At = possible }));
        Assert.Null(trip.Take(new ReportNoShowAct { Actor = Driver, At = possible.AddMinutes(1) }));
        Assert.Equal((TripState.Arrived, possible), (trip.State, trip.NoShowReportedAt));
    }

    [Fact]
    public void A_late_payment_is_noted_once_and_only_while_the_trip_waits_for_it()
    {
        foreach (var state in Enum.GetValues<TripState>())
        {
            var trip = TripSample.In(state);
            Assert.Equal(state == TripState.AwaitingPayment, trip.NoteLatePayment(TripSample.Start.AddDays(1)));
            Assert.False(trip.NoteLatePayment(TripSample.Start.AddDays(2)));
        }

        var waiting = TripSample.In(TripState.AwaitingPayment);
        var due = waiting.EndedAt!.Value.AddMinutes(15);
        Assert.False(waiting.NoteLatePayment(due.AddTicks(-1)));
        Assert.True(waiting.NoteLatePayment(due));
        Assert.Equal((TripState.AwaitingPayment, due), (waiting.State, waiting.PaymentAttentionAt));
    }

    private static AppException AssertRefused(string code, Func<object?> act)
    {
        var refusal = Assert.Throws<AppException>(act);
        Assert.Equal(code, refusal.Error.Code);
        return refusal;
    }

    /// <summary>What the act returns, or the refused field with its code.</summary>
    private static string Answer(Func<string> act)
    {
        try
        {
            return act();
        }
        catch (AppException refusal) when (refusal.Fields is { } fields)
        {
            var (field, errors) = Assert.Single(fields);
            return $"{field}: {Assert.Single(errors).Code}";
        }
    }
}
