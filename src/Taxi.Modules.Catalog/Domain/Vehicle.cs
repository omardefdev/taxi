using Taxi.Shared.Catalog;

namespace Taxi.Modules.Catalog.Domain;

/// <summary>A vehicle of the company (F-15.4). Nothing in it says who drives it.</summary>
internal sealed class Vehicle : CatalogRecord, ISwitchable
{
    /// <summary>With Western digits.</summary>
    public string Plate { get; private set; } = "";

    /// <summary>The compared form, <see cref="RecordText.PlateFormOf"/>. Among the active vehicles it stands once.</summary>
    public string PlateForm { get; private set; } = "";

    public Guid VehicleTypeId { get; private set; }

    public VehicleType VehicleType { get; private set; } = null!;

    public Guid ServiceTypeId { get; private set; }

    public ServiceType ServiceType { get; private set; } = null!;

    public required VehicleColour Colour { get; set; }

    /// <summary>Null for a vehicle without one.</summary>
    public string? Mark { get; private set; }

    /// <summary>The form in which somebody finds it.</summary>
    public string? MarkForm { get; private set; }

    public required bool IsActive { get; set; }

    /// <summary>No service type takes more passengers than its vehicles have seats (F-15 BR-10).</summary>
    public bool HasEnoughSeats => ServiceType.Capacity <= VehicleType.Seats;

    /// <summary>The names of the types, as they are now. Among the types a name stands once, and a reader knows it.</summary>
    public override IReadOnlyList<(string Field, string? Value)> Values =>
    [
        ("plate", Plate),
        ("vehicle_type", VehicleType.NameArabic),
        ("colour", Colour.ToString()),
        ("service_type", ServiceType.NameArabic),
        ("mark", Mark),
        ISwitchable.ValueOf(this),
    ];

    /// <param name="plate">A clean plate with Western digits.</param>
    /// <param name="mark">A clean mark. An empty one counts as none.</param>
    public void Label(string plate, string? mark)
    {
        (Plate, PlateForm) = (plate, RecordText.PlateFormOf(plate));
        (Mark, MarkForm) = string.IsNullOrEmpty(mark) ? (null, null) : (mark, RecordText.FormOf(mark));
    }

    public void Take(VehicleType vehicleType, ServiceType serviceType)
    {
        (VehicleTypeId, VehicleType) = (vehicleType.Id, vehicleType);
        (ServiceTypeId, ServiceType) = (serviceType.Id, serviceType);
    }
}
