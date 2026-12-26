using Taxi.Shared.Primitives;

namespace Taxi.Modules.Catalog.Application.Estimates;

/// <summary>What a rider gets: the planned route with a fare for each service type.</summary>
internal sealed class FareEstimates
{
    public required int DistanceMetres { get; init; }

    /// <summary>The time without traffic.</summary>
    public required int DurationSeconds { get; init; }

    /// <summary>The whole way as an encoded polyline with six decimals.</summary>
    public required string Line { get; init; }

    /// <summary>The moment at which every estimate of this answer ends. A trip needs one that has not ended.</summary>
    public required DateTimeOffset EndsAt { get; init; }

    /// <summary>In the order to show them. None means that no service is offered at the pickup point.</summary>
    public required IReadOnlyList<FareEstimate> Items { get; init; }
}

/// <summary>The estimate for one service type.</summary>
internal sealed class FareEstimate
{
    /// <summary>What the request of a trip names.</summary>
    public required Guid Id { get; init; }

    public required Guid ServiceTypeId { get; init; }

    /// <summary>The name of the service type in the language of the request.</summary>
    public required string Name { get; init; }

    /// <summary>The most passengers.</summary>
    public required int Capacity { get; init; }

    /// <summary>An estimate and no price: the final fare follows the actual trip.</summary>
    public required Money Fare { get; init; }
}
