namespace Taxi.Modules.Catalog.Application.Records;

/// <summary>
/// Says for which service types a price is in force now. Riders do not see a type without one (F-02 BR-3),
/// and the panel says so. PLAN-15 builds the fare rules and puts its answer here.
/// </summary>
internal interface IFareRulesInForce
{
    Task<IReadOnlySet<Guid>> ListServiceTypesAsync(CancellationToken cancellationToken);
}

/// <summary>The answer while no fare rule exists: none.</summary>
internal sealed class NoFareRules : IFareRulesInForce
{
    public Task<IReadOnlySet<Guid>> ListServiceTypesAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlySet<Guid>>(new HashSet<Guid>());
}
