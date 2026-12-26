using Taxi.Shared.Primitives;

namespace Taxi.Modules.Catalog.Domain;

/// <summary>
/// The planned route of one question, with an estimate for each service type (F-04). It holds two places of
/// a person, so it lives short, and it is no record that a log could write.
/// </summary>
internal sealed class EstimatedRoute
{
    /// <summary>So long an estimate that has ended is still known. Then its places are deleted.</summary>
    public static readonly TimeSpan KnownAfterItsEnd = TimeSpan.FromMinutes(60);

    public required Guid Id { get; init; }

    /// <summary>The rider who asked. The table of the riders belongs to the module Identity.</summary>
    public required Guid RiderId { get; init; }

    public required GeoPoint Pickup { get; init; }

    public required GeoPoint Dropoff { get; init; }

    public required int DistanceMetres { get; init; }

    public required int DurationSeconds { get; init; }

    public required string Line { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    /// <summary>All estimates of one question end together (F-04 BR-7).</summary>
    public required DateTimeOffset EndsAt { get; init; }

    public required IReadOnlyList<EstimatedFare> Fares { get; init; }

    public bool HasEnded(DateTimeOffset now) => EndsAt <= now;

    public bool IsForgotten(DateTimeOffset now) => EndsAt + KnownAfterItsEnd <= now;
}

/// <summary>The estimate for one service type.</summary>
internal sealed class EstimatedFare
{
    public required Guid Id { get; init; }

    public Guid RouteId { get; init; }

    public EstimatedRoute Route { get; init; } = null!;

    public required Guid ServiceTypeId { get; init; }

    public ServiceType ServiceType { get; init; } = null!;

    public required Guid FareRuleId { get; init; }

    public FareRuleVersion FareRule { get; init; } = null!;

    public required Money Fare { get; init; }
}
