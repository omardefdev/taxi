using System.Globalization;
using Taxi.Modules.Catalog.Application.Fares;
using Taxi.Modules.Catalog.Application.Records;
using Taxi.Modules.Catalog.Domain;
using Taxi.Shared.Catalog;
using Taxi.Shared.Errors;
using Taxi.Shared.Maps;
using Taxi.Shared.Primitives;
using Taxi.Shared.Requests;
using Taxi.Shared.Settings;

namespace Taxi.Modules.Catalog.Application.Estimates;

/// <summary>Makes the estimates of a rider, and gives one of them back (F-04, PLAN-15 section 3.8).</summary>
internal sealed class EstimateService(
    IEstimateStore store,
    IServiceArea area,
    IRoutes routes,
    IServiceTypeStore serviceTypes,
    IFareRulesInForce fareRules,
    ISettings settings,
    TimeProvider clock) : IEstimates
{
    /// <summary>The destination is so far from the pickup point at least, as the crow flies.</summary>
    internal const int ShortestWayMetres = 50;

    private static readonly FieldError TooNear = new("out_of_range", new(
        string.Create(CultureInfo.InvariantCulture, $"يجب أن تبعد نقطة الوصول عن نقطة الانطلاق {ShortestWayMetres} متراً على الأقل."),
        string.Create(CultureInfo.InvariantCulture, $"The destination must be at least {ShortestWayMetres} metres from the pickup point.")));

    /// <summary>
    /// The route with a fare for each service type that is offered at the pickup point. The types come in their
    /// order, and none is an answer too.
    /// </summary>
    public async Task<FareEstimates> MakeAsync(
        Guid riderId, GeoPoint pickup, GeoPoint dropoff, Language language, CancellationToken cancellationToken)
    {
        new Validation().Require(pickup.MetresTo(dropoff) >= ShortestWayMetres, "dropoff", TooNear).ThrowIfAny();
        await CountAsync(riderId, cancellationToken);
        // Before the route, so that nobody outside the area makes the server ask for one.
        if (!await area.IsServedAsync(pickup, cancellationToken))
        {
            throw new AppException(CatalogErrors.OutsideServiceArea);
        }

        var route = await routes.FindRouteAsync([pickup, dropoff], cancellationToken) switch
        {
            { Route: { } found } => found,
            { Outcome: RouteOutcome.NoRoad } => throw new AppException(CatalogErrors.RouteNotFound),
            _ => throw new AppException(CommonErrors.TemporarilyUnavailable),
        };
        // One moment for the rules and for the end. The wait for the route is over by now.
        var now = clock.GetUtcNow();
        var rules = await fareRules.ListAtAsync(pickup, now, cancellationToken);
        var offered = (await serviceTypes.ListAllAsync(cancellationToken)).Where(type => type.IsActive && rules.ContainsKey(type.Id)).ToList();
        var estimated = new EstimatedRoute
        {
            Id = Guid.CreateVersion7(now),
            RiderId = riderId,
            Pickup = pickup,
            Dropoff = dropoff,
            DistanceMetres = route.DistanceMetres,
            DurationSeconds = route.DurationSeconds,
            Line = route.Line,
            CreatedAt = now,
            EndsAt = now.AddMinutes(await settings.GetAsync(CatalogSettings.EstimateMinutes, cancellationToken)),
            Fares =
            [
                .. from type in offered
                    let rule = rules[type.Id]
                    select new EstimatedFare
                    {
                        Id = Guid.CreateVersion7(now),
                        ServiceTypeId = type.Id,
                        FareRuleId = rule.Id,
                        Fare = FareCalculation.Of(rule.Prices, route.DistanceMetres, route.DurationSeconds).Total,
                    },
            ],
        };
        // Without an estimate nobody can ask for the places again, so they are not kept.
        if (estimated.Fares.Count > 0)
        {
            await store.AddAsync(estimated, cancellationToken);
        }

        return new()
        {
            DistanceMetres = estimated.DistanceMetres,
            DurationSeconds = estimated.DurationSeconds,
            Line = estimated.Line,
            EndsAt = estimated.EndsAt,
            Items =
            [
                .. offered.Zip(estimated.Fares, (type, fare) => new FareEstimate
                {
                    Id = fare.Id,
                    ServiceTypeId = type.Id,
                    Name = new RecordNames(type.NameArabic, type.NameEnglish).In(language),
                    Capacity = type.Capacity,
                    Fare = fare.Fare,
                }),
            ],
        };
    }

    public async Task<Estimate> GetAsync(Guid riderId, Guid estimateId, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        // The deletion runs from time to time. An estimate that waits for it is as good as gone.
        if (await store.ReadAsync(riderId, estimateId, cancellationToken) is not { } estimate || estimate.Route.IsForgotten(now))
        {
            throw new AppException(CommonErrors.NotFound);
        }

        if (estimate.Route.HasEnded(now))
        {
            throw new AppException(CatalogErrors.EstimateExpired);
        }

        if (!estimate.ServiceType.IsActive)
        {
            throw new AppException(CatalogErrors.ServiceTypeUnavailable);
        }

        return new()
        {
            Id = estimate.Id,
            Pickup = estimate.Route.Pickup,
            Dropoff = estimate.Route.Dropoff,
            DistanceMetres = estimate.Route.DistanceMetres,
            DurationSeconds = estimate.Route.DurationSeconds,
            Line = estimate.Route.Line,
            ServiceTypeId = estimate.ServiceTypeId,
            Fare = estimate.Fare,
            FareRuleId = estimate.FareRuleId,
            FareRuleNumber = estimate.FareRule.Number!.Value,
            EndsAt = estimate.Route.EndsAt,
        };
    }

    private async Task CountAsync(Guid riderId, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        if (await store.CountAsync(new() { Id = Guid.CreateVersion7(now), RiderId = riderId, CreatedAt = now }, cancellationToken) is { } room)
        {
            throw new AppException(CommonErrors.RateLimited) { RetryAfter = room - now };
        }
    }
}
