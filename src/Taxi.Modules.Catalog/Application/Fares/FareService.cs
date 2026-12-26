using Taxi.Modules.Catalog.Domain;
using Taxi.Shared.Catalog;

namespace Taxi.Modules.Catalog.Application.Fares;

/// <summary>Calculates by a version that was published.</summary>
internal sealed class FareService(IFareRuleStore store) : IFares
{
    public async Task<Fare?> FindAsync(Guid fareRuleId, int distanceMetres, int durationSeconds, CancellationToken cancellationToken) =>
        await store.ReadAsync(fareRuleId, cancellationToken) is { Version: { State: FareRuleState.Published } version }
            ? FareCalculation.Of(version.Prices, distanceMetres, durationSeconds)
            : null;
}
