using System.Globalization;
using Taxi.Shared.Catalog;

namespace Taxi.Modules.Catalog.Domain;

/// <summary>A kind of ride that the company offers, such as "Economy" (F-02).</summary>
internal sealed class ServiceType : NamedRecord, ISwitchable
{
    /// <summary>The most passengers, without the driver. No vehicle of the type has fewer seats.</summary>
    public required int Capacity { get; set; }

    /// <summary>The place in a list. Of two types with one place the older one comes first.</summary>
    public required int Order { get; set; }

    public required DispatchMode Mode { get; set; }

    /// <summary>A type that is switched off is offered to nobody. Its vehicles keep it.</summary>
    public required bool IsActive { get; set; }

    public override IReadOnlyList<(string Field, string? Value)> Values => With(
        ("capacity", Capacity.ToString(CultureInfo.InvariantCulture)),
        ("order", Order.ToString(CultureInfo.InvariantCulture)),
        ("dispatch_mode", Mode.ToString()),
        ISwitchable.ValueOf(this));
}
