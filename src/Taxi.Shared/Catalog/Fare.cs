using Taxi.Shared.Primitives;

namespace Taxi.Shared.Catalog;

/// <summary>A fare with its five parts, which add up to it exactly (PLAN-15 section 3.6).</summary>
public sealed record Fare
{
    /// <summary>What the rider pays: a multiple of the rounding unit of the version.</summary>
    public required Money Total { get; init; }

    /// <summary>The amount at the start of the trip.</summary>
    public required Money FlagFall { get; init; }

    /// <summary>The amount for the distance, to two decimals.</summary>
    public required Money Distance { get; init; }

    /// <summary>The amount for the time, to two decimals.</summary>
    public required Money Time { get; init; }

    /// <summary>What the minimum fare adds to the three parts above, or zero.</summary>
    public required Money Minimum { get; init; }

    /// <summary>The fare less the four parts above. It can be below zero.</summary>
    public required Money Rounding { get; init; }
}
