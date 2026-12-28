using Taxi.IntegrationTests.Support;
using Taxi.Modules.Dispatch.Domain;
using Taxi.Shared.Catalog;
using Taxi.Shared.Primitives;
using Taxi.Shared.Trips;

namespace Taxi.IntegrationTests.Dispatch;

/// <summary>Searches and offers for a test of the tables, made without the module Trips. The places are invented.</summary>
internal static class SearchRows
{
    /// <summary>The values of the specification.</summary>
    public static readonly SearchTerms Terms = new(
        InitialRadiusKm: 2, OfferSeconds: 15, BroadcastSize: 5, SearchSeconds: 180, RadiusWidenings: 2, RadiusFactor: 2, ManualSearchSeconds: 600);

    public static TripSearch Trip(DateTimeOffset since, Guid? trip = null, long version = 2, DispatchMode mode = DispatchMode.Broadcast) => new()
    {
        TripId = trip ?? Guid.NewGuid(),
        Version = version,
        Pickup = new(33.05, 36.05),
        Dropoff = new(33.25, 36.05),
        PlannedMetres = 10_000,
        PlannedSeconds = 960,
        EstimatedFare = new(380, "SYP"),
        PaymentMethod = PaymentMethod.Cash,
        ServiceTypeId = Guid.NewGuid(),
        ServiceType = new("عادي", "Standard"),
        Capacity = 4,
        Mode = mode,
        Since = since,
        DriversWhoGaveItBack = [],
    };

    public static TripOffer Offer(Search search, DateTimeOffset now, Guid? driver = null, Guid? vehicle = null) => new()
    {
        Id = Guid.CreateVersion7(now),
        TripId = search.TripId,
        SearchId = search.Id,
        DriverId = driver ?? Guid.NewGuid(),
        VehicleId = vehicle ?? Guid.NewGuid(),
        SentAt = now,
        Deadline = search.DeadlineFrom(now),
        Rank = 1,
        ArrivalSeconds = 180,
        PickupMetres = 1400,
        Ordering = OfferOrdering.Road,
        RadiusMetres = search.RadiusMetres,
    };
}
