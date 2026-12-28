using Taxi.Shared.Errors;
using Taxi.Shared.Maps;
using Taxi.Shared.Primitives;
using Taxi.Shared.Staff;

namespace Taxi.Shared.Catalog;

/// <summary>
/// The vehicles of the company (F-15.4). Nothing here says who drives one. A method with an
/// <see cref="Actor"/> is for staff and asks for its permission, and each change writes an entry into the
/// audit log. The other ones are for the modules.
/// </summary>
public interface IVehicles
{
    /// <summary>One page of the list, the newest first.</summary>
    Task<ListPage<VehicleView>> ListAsync(Actor actor, VehicleFilter filter, PageRequest page, CancellationToken cancellationToken);

    /// <summary>One vehicle. <c>common.not_found</c> when it is not there.</summary>
    Task<VehicleView> GetAsync(Actor actor, Guid id, CancellationToken cancellationToken);

    /// <summary>
    /// Adds a vehicle and returns its identifier. <c>catalog.capacity_above_seats</c> when its service
    /// type takes more passengers than it has seats, and <c>catalog.plate_taken</c> when an active vehicle
    /// has the plate.
    /// </summary>
    Task<Guid> AddAsync(Actor actor, VehicleForm form, CancellationToken cancellationToken);

    /// <summary>Changes a vehicle, with the same rules.</summary>
    Task ChangeAsync(Actor actor, Guid id, VehicleForm form, long rowVersion, CancellationToken cancellationToken);

    /// <summary>Switches a vehicle on or off. It is not switched on while an active one has its plate.</summary>
    Task SwitchAsync(Actor actor, Guid id, bool isActive, long rowVersion, CancellationToken cancellationToken);

    /// <summary>Deletes a vehicle that nothing uses, or fails with <c>catalog.record_in_use</c>.</summary>
    Task RemoveAsync(Actor actor, Guid id, long rowVersion, CancellationToken cancellationToken);

    /// <summary>One vehicle, also one that is switched off, or null.</summary>
    Task<VehicleInfo?> FindAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>These vehicles in one question, also the ones that are switched off. One that is gone is not in the answer.</summary>
    Task<IReadOnlyDictionary<Guid, VehicleInfo>> FindAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken);

    /// <summary>
    /// The active vehicle with exactly this plate, or null. Spaces and signs between the parts of a plate do not count,
    /// and both forms of the digits are taken. Two active vehicles never have one plate.
    /// </summary>
    Task<VehicleInfo?> FindByPlateAsync(string plate, CancellationToken cancellationToken);

    /// <summary>
    /// The active vehicles whose plate begins with a text, by their plate. Spaces and signs between the
    /// parts of a plate do not count, and both forms of the digits are taken.
    /// </summary>
    /// <param name="text">What somebody typed. Without a letter or a digit nothing is found.</param>
    /// <param name="most">So many at most.</param>
    /// <param name="cancellationToken">Ends the question.</param>
    Task<IReadOnlyList<VehicleInfo>> ListByPlateAsync(string text, int most, CancellationToken cancellationToken);
}

/// <summary>What the list of the vehicles shows. Null means every vehicle.</summary>
/// <param name="Text">A part of the plate or of the distinguishing mark.</param>
/// <param name="ServiceTypeId">Only the vehicles of this service type.</param>
/// <param name="VehicleTypeId">Only the vehicles of this vehicle type.</param>
/// <param name="IsActive">Only the ones that are switched on, or off.</param>
public sealed record VehicleFilter(string? Text = null, Guid? ServiceTypeId = null, Guid? VehicleTypeId = null, bool? IsActive = null);

/// <summary>What a person says about a vehicle.</summary>
public sealed class VehicleForm
{
    public const int LongestPlate = 20;
    public const int LongestMark = 50;

    /// <summary>1 to 20 characters, at least one of them a letter or a digit.</summary>
    public string? Plate { get; init; }

    public Guid? VehicleTypeId { get; init; }

    public VehicleColour? Colour { get; init; }

    public Guid? ServiceTypeId { get; init; }

    /// <summary>At most 50 characters. Null or empty when the vehicle has none.</summary>
    public string? Mark { get; init; }

    public bool IsActive { get; init; }

    /// <summary>Notes everything that is wrong with it.</summary>
    public void Check(Validation validation)
    {
        RecordNames.Check(Plate, isRequired: true, LongestPlate, "plate", validation);
        var plate = PlaceName.Clean(Plate);
        validation
            .Require(plate.Length == 0 || plate.Any(char.IsLetterOrDigit), "plate", FieldError.Malformed)
            .Require(VehicleTypeId is not null, "vehicleType", FieldError.Required)
            .Require(Colour is not null, "colour", FieldError.Required)
            .Require(Colour is null || Enum.IsDefined(Colour.Value), "colour", FieldError.UnknownValue)
            .Require(ServiceTypeId is not null, "serviceType", FieldError.Required);
        RecordNames.Check(Mark, isRequired: false, LongestMark, "mark", validation);
    }
}

/// <summary>A vehicle as staff see it.</summary>
public sealed class VehicleView
{
    public required Guid Id { get; init; }

    /// <summary>With Western digits.</summary>
    public required string Plate { get; init; }

    public required RecordChoice VehicleType { get; init; }

    public required RecordChoice ServiceType { get; init; }

    public required VehicleColour Colour { get; init; }

    /// <summary>Null for a vehicle without one.</summary>
    public string? Mark { get; init; }

    public required bool IsActive { get; init; }

    /// <summary>The version that a change names.</summary>
    public required long RowVersion { get; init; }
}

/// <summary>A vehicle as another module sees it. A module copies what it needs later.</summary>
/// <param name="Id">Its identifier.</param>
/// <param name="Plate">Its plate, with Western digits.</param>
/// <param name="Type">The names of its vehicle type.</param>
/// <param name="Seats">Its seats without the one of the driver.</param>
/// <param name="Colour">Its colour. <see cref="VehicleColours"/> has the names.</param>
/// <param name="Mark">Its distinguishing mark, or null.</param>
/// <param name="ServiceTypeId">Its service type.</param>
/// <param name="IsActive">Whether it is switched on.</param>
public sealed record VehicleInfo(
    Guid Id, string Plate, RecordNames Type, int Seats, VehicleColour Colour, string? Mark, Guid ServiceTypeId, bool IsActive);
