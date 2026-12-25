using Taxi.Shared.Catalog;
using Taxi.Shared.Errors;

namespace Taxi.Modules.Catalog.Application.Fares;

/// <summary>A version of any state uses its service type and its zone (PLAN-15 section 3.7).</summary>
internal sealed class FareRuleUse(IFareRuleStore store) : ICatalogUse
{
    public LocalizedText Reason { get; } = new("تستخدمه قاعدة أجرة.", "A fare rule uses it.");

    public Task<bool> IsUsedAsync(CatalogRecordKind kind, Guid id, CancellationToken cancellationToken) => kind switch
    {
        CatalogRecordKind.ServiceType => store.IsOfServiceTypeAsync(id, cancellationToken),
        CatalogRecordKind.Zone => store.IsOfZoneAsync(id, cancellationToken),
        _ => Task.FromResult(false),
    };
}
