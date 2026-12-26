namespace Taxi.Shared.Catalog;

/// <summary>The amounts of one version of a fare rule. All of them have its currency.</summary>
public sealed record FarePrices
{
    /// <summary>The amount at the start of a trip.</summary>
    public required decimal FlagFall { get; init; }

    /// <summary>The amount for 1,000 metres.</summary>
    public required decimal PricePerKm { get; init; }

    /// <summary>The amount for 60 seconds.</summary>
    public required decimal PricePerMinute { get; init; }

    /// <summary>The lowest fare, before the rounding.</summary>
    public required decimal MinimumFare { get; init; }

    /// <summary>A fare is a multiple of it. It is never zero.</summary>
    public required decimal Rounding { get; init; }

    /// <summary>The ISO 4217 code of every amount.</summary>
    public required string Currency { get; init; }
}
