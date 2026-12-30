using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Trips.Application;
using Taxi.Modules.Trips.Domain;
using Taxi.Shared.Catalog;
using Taxi.Shared.Primitives;
using Taxi.Shared.Tracking;
using Taxi.Shared.Trips;

namespace Taxi.IntegrationTests.Trips;

/// <summary>Trips for a test of the tables, made without the paths and without the catalog. The places are invented.</summary>
internal static class TripRows
{
    public static readonly VehicleInfo Vehicle =
        new(Guid.NewGuid(), "123456", new("كيا ريو", "Kia Rio"), 4, VehicleColour.White, "خط أصفر", Guid.NewGuid(), true);

    /// <summary>The fare of 10 kilometres and 16 minutes by the test rule of F-04.</summary>
    public static readonly Fare Fare = new()
    {
        Total = new(380, "SYP"),
        FlagFall = new(100, "SYP"),
        Distance = new(200, "SYP"),
        Time = new(80, "SYP"),
        Minimum = new(0, "SYP"),
        Rounding = new(0, "SYP"),
    };

    /// <summary>A ride that was driven as it was planned.</summary>
    public static readonly MeasuredDistance Distance = new()
    {
        TracePoints = 181,
        CleanedPoints = 181,
        IsMatched = true,
        MatchedMetres = 10_000,
        CleanedMetres = 9_990,
        MatchConfidence = 90,
        BridgedGaps = 0,
    };

    /// <summary>A ride without a point.</summary>
    public static readonly MeasuredDistance NoDistance = new()
    {
        TracePoints = 0,
        CleanedPoints = 0,
        IsMatched = false,
        CleanedMetres = 0,
        BridgedGaps = 0,
    };

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public static Trip New(
        DateTimeOffset now, Guid? estimate = null, Guid? serviceType = null, Guid? rider = null, Guid? fareRule = null,
        DispatchMode mode = DispatchMode.Sequential, RecordNames? name = null) => Trip.Request(
        rider ?? Guid.NewGuid(),
        new()
        {
            Id = estimate ?? Guid.NewGuid(),
            Pickup = new(33.05, 36.05),
            Dropoff = new(33.25, 36.05),
            DistanceMetres = 10_000,
            DurationSeconds = 960,
            Line = "uxi|~@_ibE",
            ServiceTypeId = serviceType ?? Vehicle.ServiceTypeId,
            Fare = new(380, "SYP"),
            FareRuleId = fareRule ?? Guid.NewGuid(),
            FareRuleNumber = 3,
            EndsAt = now.AddMinutes(10),
        },
        new(serviceType ?? Vehicle.ServiceTypeId, name ?? new("عادي", "Standard"), 4, mode, true),
        new(
            ArrivalRadiusMetres: 150,
            NoShowWaitMinutes: 10,
            PaymentAttentionMinutes: 15,
            SignalAttentionMinutes: 5,
            CodeLength: 4,
            CodeMostAttempts: 5,
            RatingWindowHours: 72),
        now);

    /// <summary>A trip that stays in <see cref="TripState.Requested"/>, which no request leaves behind.</summary>
    public static async Task AddAsync(TaxiHost host, Trip trip)
    {
        await using var scope = host.Services.CreateAsyncScope();
        var store = scope.ServiceProvider.GetRequiredService<ITripStore>();
        store.Add(trip);
        store.Add(trip.Creation());
        Assert.True(await store.TrySaveAsync(Cancellation));
    }

    /// <summary>A trip that searches, with its first two rows.</summary>
    public static async Task<Guid> SearchAsync(
        TaxiHost host, DateTimeOffset now, Guid? estimate = null, Guid? serviceType = null, Guid? rider = null, Guid? fareRule = null,
        DispatchMode mode = DispatchMode.Sequential, RecordNames? name = null)
    {
        await using var scope = host.Services.CreateAsyncScope();
        var store = scope.ServiceProvider.GetRequiredService<ITripStore>();
        var trip = New(now, estimate, serviceType, rider, fareRule, mode, name);
        return await store.InTransactionAsync(
            async () =>
            {
                store.Add(trip);
                store.Add(trip.Creation());
                Assert.True(await store.TrySaveAsync(Cancellation));
                await scope.ServiceProvider.GetRequiredService<TripSteps>().TakeAsync(
                    trip.Id, new StartSearchAct { Actor = TripActor.Rider(trip.RiderId), At = now }, Cancellation);
                return trip.Id;
            },
            Cancellation);
    }

    /// <summary>One step in a scope of its own, as a request has one.</summary>
    public static async Task<Trip> TakeAsync(TaxiHost host, Guid trip, TripAct act)
    {
        await using var scope = host.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<TripSteps>().TakeAsync(trip, act, Cancellation);
    }

    public static async Task<Trip> ReadAsync(TaxiHost host, Guid trip)
    {
        await using var scope = host.Services.CreateAsyncScope();
        return Assert.IsType<Trip>(await scope.ServiceProvider.GetRequiredService<ITripStore>().ReadAsync(trip, Cancellation));
    }

    /// <summary>A fare whose distance costs what the other parts leave.</summary>
    public static Fare FareOf(decimal total) => new()
    {
        Total = new(total, "SYP"),
        FlagFall = new(100, "SYP"),
        Distance = new(total - 180, "SYP"),
        Time = new(80, "SYP"),
        Minimum = new(0, "SYP"),
        Rounding = new(0, "SYP"),
    };

    /// <summary>The end of a ride, without a question to another module.</summary>
    public static EndAct End(TripActor actor, DateTimeOffset now, Fare? fare = null, MeasuredDistance? distance = null) =>
        new() { Actor = actor, At = now, RideEndedAt = now, Distance = distance ?? Distance, Fare = fare ?? Fare, DifferencePercent = 30 };

    public static AcceptAct Accept(Guid driver, DateTimeOffset now, VehicleInfo? vehicle = null) => new()
    {
        Actor = TripActor.Driver(driver),
        At = now,
        Vehicle = vehicle ?? Vehicle,
        HoldsAnotherTrip = false,
        GaveItBack = false,
        DriverFirstName = "أحمد",
    };
}
