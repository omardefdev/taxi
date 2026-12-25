using System.Globalization;

namespace Taxi.Modules.Catalog.Domain;

/// <summary>A model of a vehicle.</summary>
internal sealed class VehicleType : NamedRecord
{
    /// <summary>Without the seat of the driver.</summary>
    public required int Seats { get; set; }

    public override IReadOnlyList<(string Field, string? Value)> Values => With(("seats", Seats.ToString(CultureInfo.InvariantCulture)));
}
