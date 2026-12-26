using Taxi.Shared.Primitives;

namespace Taxi.Shared.Catalog;

/// <summary>The estimates that riders got (F-04). A request of a trip names one of them and nothing else.</summary>
public interface IEstimates
{
    /// <summary>
    /// One estimate, for the rider who asked for it. Reading it does not use it up.
    /// <list type="bullet">
    /// <item><c>common.not_found</c>: nobody made it, another rider asked for it, or it ended an hour ago.</item>
    /// <item><c>catalog.estimate_expired</c>: it has ended.</item>
    /// <item><c>catalog.service_type_unavailable</c>: its service type was switched off since.</item>
    /// </list>
    /// </summary>
    Task<Estimate> GetAsync(Guid riderId, Guid estimateId, CancellationToken cancellationToken);
}

/// <summary>
/// What a trip takes over from an estimate. It is no record, because a record would write two places of a
/// person into every log line that names it.
/// </summary>
public sealed class Estimate
{
    public required Guid Id { get; init; }

    public required GeoPoint Pickup { get; init; }

    public required GeoPoint Dropoff { get; init; }

    /// <summary>The length of the planned route.</summary>
    public required int DistanceMetres { get; init; }

    /// <summary>The time of the planned route without traffic.</summary>
    public required int DurationSeconds { get; init; }

    /// <summary>The planned route as an encoded polyline with six decimals.</summary>
    public required string Line { get; init; }

    public required Guid ServiceTypeId { get; init; }

    public required Money Fare { get; init; }

    /// <summary>The version of the fare rule. <see cref="IFares"/> calculates with it again at the end of the trip.</summary>
    public required Guid FareRuleId { get; init; }

    /// <summary>The number of that version in its series.</summary>
    public required int FareRuleNumber { get; init; }

    public required DateTimeOffset EndsAt { get; init; }
}
