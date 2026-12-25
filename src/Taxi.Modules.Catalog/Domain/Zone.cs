using Taxi.Shared.Primitives;

namespace Taxi.Modules.Catalog.Domain;

/// <summary>A piece of the city that staff drew on the map (F-15.3).</summary>
internal sealed class Zone : NamedRecord, ISwitchable
{
    /// <summary>A border without a fault, <see cref="ZoneBorder.FaultOf"/>.</summary>
    public required GeoPolygon Border { get; set; }

    /// <summary>A zone that is switched off covers nothing.</summary>
    public required bool IsActive { get; set; }

    /// <summary>The border is one value, however many corners moved.</summary>
    public override IReadOnlyList<(string Field, string? Value)> Values => With(("border", Border.ToString()), ISwitchable.ValueOf(this));
}
