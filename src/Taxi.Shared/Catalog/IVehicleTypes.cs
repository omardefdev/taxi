using Taxi.Shared.Errors;
using Taxi.Shared.Primitives;
using Taxi.Shared.Staff;

namespace Taxi.Shared.Catalog;

/// <summary>
/// The models of the vehicles with their seats (F-15.4). Every method asks the actor for its permission,
/// and each change writes an entry into the audit log.
/// </summary>
public interface IVehicleTypes
{
    /// <summary>One page of the list, the newest first.</summary>
    /// <param name="actor">Who sees service types or manages vehicles.</param>
    /// <param name="text">A part of a name, or null for every type.</param>
    /// <param name="page">The wanted page.</param>
    /// <param name="cancellationToken">Ends the question.</param>
    Task<ListPage<VehicleTypeView>> ListAsync(Actor actor, string? text, PageRequest page, CancellationToken cancellationToken);

    /// <summary>Every type by its Arabic name, for a form or a filter that chooses one.</summary>
    Task<IReadOnlyList<RecordChoice>> ListChoicesAsync(Actor actor, CancellationToken cancellationToken);

    /// <summary>One type. <c>common.not_found</c> when it is not there.</summary>
    Task<VehicleTypeView> GetAsync(Actor actor, Guid id, CancellationToken cancellationToken);

    /// <summary>Adds a type and returns its identifier.</summary>
    Task<Guid> AddAsync(Actor actor, VehicleTypeForm form, CancellationToken cancellationToken);

    /// <summary>
    /// Changes a type. <c>catalog.capacity_above_seats</c> when a vehicle of it has a service type that
    /// takes more passengers than it would have seats.
    /// </summary>
    Task ChangeAsync(Actor actor, Guid id, VehicleTypeForm form, long rowVersion, CancellationToken cancellationToken);

    /// <summary>Deletes a type that no vehicle has, or fails with <c>catalog.record_in_use</c>.</summary>
    Task RemoveAsync(Actor actor, Guid id, long rowVersion, CancellationToken cancellationToken);
}

/// <summary>What a person says about a vehicle type.</summary>
public sealed class VehicleTypeForm
{
    public const int LongestName = 60;
    public const int MostSeats = 60;

    /// <summary>1 to 60 characters.</summary>
    public string? NameArabic { get; init; }

    /// <summary>1 to 60 characters.</summary>
    public string? NameEnglish { get; init; }

    /// <summary>1 to 60, without the seat of the driver.</summary>
    public int? Seats { get; init; }

    /// <summary>Notes everything that is wrong with it.</summary>
    public void Check(Validation validation)
    {
        RecordNames.Check(NameArabic, isRequired: true, LongestName, "nameArabic", validation);
        RecordNames.Check(NameEnglish, isRequired: true, LongestName, "nameEnglish", validation);
        RecordNames.Check(Seats, 1, MostSeats, "seats", validation);
    }
}

/// <summary>A vehicle type as staff see it.</summary>
public sealed class VehicleTypeView
{
    public required Guid Id { get; init; }

    public required RecordNames Names { get; init; }

    public required int Seats { get; init; }

    /// <summary>So many vehicles have it, also ones that are switched off.</summary>
    public required int Vehicles { get; init; }

    /// <summary>The version that a change names.</summary>
    public required long RowVersion { get; init; }
}
