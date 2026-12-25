using Taxi.Modules.Catalog.Domain;
using Taxi.Shared.Primitives;

namespace Taxi.Modules.Catalog.Application.Fares;

/// <summary>Says what the fare rules mean at a moment. It stays inside the module.</summary>
internal interface IFareRulesInForce
{
    /// <summary>
    /// The service types with a price now, in one zone at least. Riders do not see a type without one
    /// (F-02 BR-3), and the panel says so.
    /// </summary>
    Task<IReadOnlySet<Guid>> ListServiceTypesAsync(CancellationToken cancellationToken);

    /// <summary>
    /// The version that counts at a place, for each service type that has one. The one of a zone that holds the
    /// place comes before the one for all zones (F-04 BR-4).
    /// </summary>
    Task<IReadOnlyDictionary<Guid, FareRuleVersion>> ListAtAsync(GeoPoint place, DateTimeOffset at, CancellationToken cancellationToken);
}

/// <summary>Answers from the published versions.</summary>
internal sealed class FareRulesInForce(IFareRuleStore store, Records.IZoneStore zones, TimeProvider clock) : IFareRulesInForce
{
    public async Task<IReadOnlySet<Guid>> ListServiceTypesAsync(CancellationToken cancellationToken) =>
        (await store.ListInForceAsync(clock.GetUtcNow(), cancellationToken)).Select(version => version.ServiceTypeId).ToHashSet();

    public async Task<IReadOnlyDictionary<Guid, FareRuleVersion>> ListAtAsync(GeoPoint place, DateTimeOffset at, CancellationToken cancellationToken)
    {
        var holding = (await zones.ListCoveringAsync(place, cancellationToken)).Select(zone => zone.Id).ToHashSet();
        // Two zones that hold a place and carry one service type overlap, and no change lets that happen (F-15 BR-7).
        return (await store.ListInForceAsync(at, cancellationToken))
            .Where(version => version.ZoneId is not { } zone || holding.Contains(zone))
            .GroupBy(version => version.ServiceTypeId)
            .ToDictionary(versions => versions.Key, versions => versions.FirstOrDefault(version => version.ZoneId is not null) ?? versions.First());
    }
}
