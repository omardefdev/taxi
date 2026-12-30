using System.Reflection;
using Taxi.Modules.Trips.Domain;
using Taxi.Shared.Catalog;
using Taxi.Shared.Primitives;
using Taxi.Shared.Tracking;
using Taxi.Shared.Trips;

namespace Taxi.UnitTests;

/// <summary>A trip in each state, and an act for each step that passes its guard. The places are invented.</summary>
internal static class TripSample
{
    public static readonly Guid Rider = Guid.NewGuid();
    public static readonly Guid Driver = Guid.NewGuid();
    public static readonly GeoPoint Pickup = new(33.05, 36.05);
    public static readonly DateTimeOffset Start = new(2027, 3, 1, 9, 0, 0, TimeSpan.Zero);
    public static readonly VehicleInfo Vehicle =
        new(Guid.NewGuid(), "123456", new("كيا ريو", "Kia Rio"), 4, VehicleColour.White, "خط أصفر", Guid.NewGuid(), true);

    /// <summary>The defaults of the settings.</summary>
    public static readonly TripTerms Terms = new(
        ArrivalRadiusMetres: 150,
        NoShowWaitMinutes: 10,
        PaymentAttentionMinutes: 15,
        SignalAttentionMinutes: 5,
        CodeLength: 4,
        CodeMostAttempts: 5,
        RatingWindowHours: 72);

    public const string DriverFirstName = "أحمد";

    private static readonly Guid Staff = Guid.NewGuid();

    /// <summary>Each kind of account, as a party of the trip and as somebody else.</summary>
    public static IReadOnlyList<Caller> Callers { get; } =
    [
        new("rider", TripActor.Rider(Rider)),
        new("another rider", TripActor.Rider(Guid.NewGuid())),
        new("driver", TripActor.Driver(Driver)),
        new("another driver", TripActor.Driver(Guid.NewGuid())),
        new("staff", TripActor.Staff(Staff)),
        new("system", TripActor.System),
    ];

    /// <summary>The steps that lead to a state, each one ten minutes after the one before it.</summary>
    private static readonly Dictionary<TripState, TripStep[]> Ways = new()
    {
        [TripState.Requested] = [],
        [TripState.Searching] = [TripStep.StartSearch],
        [TripState.Accepted] = [TripStep.StartSearch, TripStep.Accept],
        [TripState.Arrived] = [TripStep.StartSearch, TripStep.Accept, TripStep.Arrive],
        [TripState.InProgress] = [TripStep.StartSearch, TripStep.Accept, TripStep.Arrive, TripStep.Start],
        [TripState.AwaitingPayment] = [TripStep.StartSearch, TripStep.Accept, TripStep.Arrive, TripStep.Start, TripStep.End],
        [TripState.Completed] = [TripStep.StartSearch, TripStep.Accept, TripStep.Arrive, TripStep.Start, TripStep.End, TripStep.Complete],
        [TripState.Cancelled] = [TripStep.StartSearch, TripStep.Cancel],
        [TripState.NoDriverFound] = [TripStep.StartSearch, TripStep.EndSearch],
    };

    /// <summary>The account that a trip of this sample has for a kind.</summary>
    public static TripActor ActorOf(TripActorKind kind) => kind switch
    {
        TripActorKind.Rider => TripActor.Rider(Rider),
        TripActorKind.Driver => TripActor.Driver(Driver),
        TripActorKind.Staff => TripActor.Staff(Staff),
        _ => TripActor.System,
    };

    public static Trip In(TripState state)
    {
        var trip = Trip.Request(
            Rider,
            new()
            {
                Id = Guid.NewGuid(),
                Pickup = Pickup,
                Dropoff = new(33.25, 36.05),
                DistanceMetres = 10_000,
                DurationSeconds = 960,
                Line = "line",
                ServiceTypeId = Vehicle.ServiceTypeId,
                Fare = new(380, "SYP"),
                FareRuleId = Guid.NewGuid(),
                FareRuleNumber = 1,
                EndsAt = Start.AddMinutes(10),
            },
            new(Vehicle.ServiceTypeId, new("عادي", "Standard"), 4, DispatchMode.Broadcast, true),
            Terms,
            Start);
        foreach (var step in Ways[state])
        {
            trip.Take(Act(trip, step, ActorOf(TripRules.Of(step).Actors[0])));
        }

        return trip;
    }

    /// <summary>Ten minutes after the last moment of the trip.</summary>
    public static DateTimeOffset Next(Trip trip) => new DateTimeOffset?[]
    {
        trip.RequestedAt, trip.SearchingAt, trip.AcceptedAt, trip.ArrivedAt, trip.StartedAt, trip.EndedAt, trip.CompletedAt, trip.CancelledAt,
    }.Max()!.Value.AddMinutes(10);

    /// <summary>An act that passes the guard of its step.</summary>
    public static TripAct Act(Trip trip, TripStep step, TripActor actor)
    {
        var (at, help) = (Next(trip), actor.Kind == TripActorKind.Staff ? "الهاتف معطل" : null);
        return step switch
        {
            TripStep.StartSearch => new StartSearchAct { Actor = actor, At = at },
            TripStep.Accept => new AcceptAct
            {
                Actor = actor,
                At = at,
                Vehicle = Vehicle,
                HoldsAnotherTrip = false,
                GaveItBack = false,
                DriverFirstName = DriverFirstName,
            },
            TripStep.EndSearch => new EndSearchAct { Actor = actor, At = at },
            TripStep.Arrive => new ArriveAct { Actor = actor, At = at, Place = Pickup },
            TripStep.Start => new StartAct { Actor = actor, At = at, IsCodeRight = true },
            TripStep.End => End(actor, at, FareOf(380), help),
            TripStep.Complete => new CompleteAct { Actor = actor, At = at, HelpReason = help, Cash = new(new(380, "SYP")) },
            TripStep.Cancel => new CancelAct { Actor = actor, At = at, Reason = ReasonOf(actor) },
            TripStep.GiveBack => new GiveBackAct { Actor = actor, At = at, Reason = ReasonOf(actor) },
            _ => new ReportNoShowAct { Actor = actor, At = at },
        };
    }

    /// <summary>The end of a ride that was driven as it was planned.</summary>
    public static EndAct End(TripActor actor, DateTimeOffset at, Fare fare, string? help = null, MeasuredDistance? distance = null, DateTimeOffset? endedAt = null) => new()
    {
        Actor = actor,
        At = at,
        RideEndedAt = endedAt ?? at,
        Distance = distance ?? Matched(10_000),
        Fare = fare,
        DifferencePercent = 30,
        HelpReason = help,
    };

    public static MeasuredDistance Matched(int metres) => new()
    {
        TracePoints = 200,
        CleanedPoints = 180,
        IsMatched = true,
        MatchedMetres = metres,
        CleanedMetres = 9_000,
        MatchConfidence = 90,
        BridgedGaps = 1,
    };

    public static Fare FareOf(decimal total, string currency = "SYP") => new()
    {
        Total = new(total, currency),
        FlagFall = new(100, currency),
        Distance = new(200, currency),
        Time = new(80, currency),
        Minimum = new(0, currency),
        Rounding = new(0, currency),
    };

    /// <summary>Everything that a trip holds.</summary>
    public static IReadOnlyList<object?> ValuesOf(Trip trip) =>
        [.. typeof(Trip).GetProperties(BindingFlags.Instance | BindingFlags.Public).Select(property => property.GetValue(trip))];

    private static CancellationReason ReasonOf(TripActor actor) => actor.Kind switch
    {
        TripActorKind.Rider => CancellationReason.RiderChangedMind,
        TripActorKind.Driver => CancellationReason.DriverEmergency,
        _ => CancellationReason.AdminSafety,
    };

    /// <param name="Name">For the message of a test.</param>
    /// <param name="Actor">Who acts.</param>
    internal sealed record Caller(string Name, TripActor Actor)
    {
        public override string ToString() => Name;
    }
}
