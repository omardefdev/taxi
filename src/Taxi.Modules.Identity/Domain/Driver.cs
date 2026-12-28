using Taxi.Shared.Primitives;
using Taxi.Shared.Requests;

namespace Taxi.Modules.Identity.Domain;

internal enum DriverState
{
    Active,

    /// <summary>Staff stopped the driver from working. Whoever sets it also decides when the sessions end.</summary>
    Suspended,
}

/// <summary>The account of a driver. Only staff create it (D-073).</summary>
internal sealed class Driver : IRowVersioned
{
    public Guid Id { get; init; }

    public required PhoneNumber Phone { get; init; }

    public required string Name { get; init; }

    public Language Language { get; private set; }

    public DriverState State { get; private set; }

    /// <summary>The vehicle that the driver works with, or null. A record of the module Catalog.</summary>
    public Guid? VehicleId { get; private set; }

    public DateTimeOffset CreatedAt { get; init; }

    public long RowVersion { get; private set; }

    public static Driver Create(PhoneNumber phone, PersonName name, Language language, DateTimeOffset now) => new()
    {
        Id = Guid.CreateVersion7(now),
        Phone = phone,
        Name = name.Value,
        Language = language,
        State = DriverState.Active,
        CreatedAt = now,
    };

    public void Speak(Language language) => Language = language;

    public void Drive(Guid? vehicle) => VehicleId = vehicle;
}
