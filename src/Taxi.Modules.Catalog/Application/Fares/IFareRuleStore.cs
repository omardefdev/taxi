using Taxi.Modules.Catalog.Application.Records;
using Taxi.Modules.Catalog.Domain;
using Taxi.Shared.Catalog;
using Taxi.Shared.Primitives;

namespace Taxi.Modules.Catalog.Application.Fares;

/// <summary>Where the versions of the fare rules are kept.</summary>
internal interface IFareRuleStore : IRecordStore<FareRuleVersion>
{
    /// <summary>One page of the versions, the newest first.</summary>
    Task<ListPage<FoundVersion>> ListAsync(FareRuleFilter filter, PageRequest page, DateTimeOffset now, CancellationToken cancellationToken);

    /// <summary>One version, only to read, or null.</summary>
    Task<FoundVersion?> ReadAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>The service type and the zone of a form, to use them inside a step. Null for one that is not there.</summary>
    Task<(ServiceType? ServiceType, Zone? Zone)> FindSeriesAsync(Guid serviceTypeId, Guid? zoneId, CancellationToken cancellationToken);

    /// <summary>The number that the next publication in the series of a version gets.</summary>
    Task<int> NextNumberAsync(FareRuleVersion version, CancellationToken cancellationToken);

    /// <summary>Whether another published version of the series starts at the same moment.</summary>
    Task<bool> IsStartTakenAsync(FareRuleVersion version, CancellationToken cancellationToken);

    /// <summary>The version of a series that is in force at a moment, only to read, or null.</summary>
    Task<FareRuleVersion?> ReadInForceAsync(Guid serviceTypeId, Guid? zoneId, DateTimeOffset at, CancellationToken cancellationToken);
}

/// <summary>A version with what stands in other rows.</summary>
/// <param name="Version">The version, without the records that it names.</param>
/// <param name="ServiceType">The names of its service type.</param>
/// <param name="Zone">The names of its zone, or null for all zones.</param>
/// <param name="Next">The start of the next published version of its series, or null.</param>
internal sealed record FoundVersion(FareRuleVersion Version, RecordNames ServiceType, RecordNames? Zone, DateTimeOffset? Next);
