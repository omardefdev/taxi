using Taxi.Modules.Catalog.Domain;
using Taxi.Shared.Errors;

namespace Taxi.Modules.Catalog.Application.Fares;

/// <summary>
/// Two active zones that carry one service type do not overlap (F-15 BR-7), so that a place has one price. A
/// zone carries a type from the publication of a version for it on, and until that version is withdrawn. It is
/// asked inside a change, where the lock of the catalog holds.
/// </summary>
internal sealed class OverlapRule(IFareRuleStore store)
{
    /// <summary>Refuses a zone as it would be after its change.</summary>
    public async Task RefuseAsync(Zone zone, CancellationToken cancellationToken)
    {
        if (zone.IsActive)
        {
            await RefuseAsync(zone, await store.ListCarriedAsync(zone.Id, cancellationToken), cancellationToken);
        }
    }

    /// <summary>Refuses a version that would make its zone carry its service type.</summary>
    public async Task RefuseAsync(FareRuleVersion version, CancellationToken cancellationToken)
    {
        if (version.Zone is { IsActive: true } zone)
        {
            await RefuseAsync(zone, [version.ServiceTypeId], cancellationToken);
        }
    }

    private async Task RefuseAsync(Zone zone, IReadOnlyList<Guid> serviceTypes, CancellationToken cancellationToken)
    {
        if (serviceTypes.Count > 0 && await store.FindOverlappingAsync(zone, serviceTypes, cancellationToken) is { } other)
        {
            throw new AppException(CatalogErrors.ZonesOverlap)
            {
                // The marks keep a name in its own direction, whatever the language of the sentence is.
                Reason = new($"المنطقة الأخرى: \u2068{other.Arabic}\u2069", $"The other zone: \u2068{other.English ?? other.Arabic}\u2069"),
            };
        }
    }
}
