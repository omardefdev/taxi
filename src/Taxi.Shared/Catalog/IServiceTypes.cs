using Taxi.Shared.Errors;
using Taxi.Shared.Primitives;
using Taxi.Shared.Staff;

namespace Taxi.Shared.Catalog;

/// <summary>
/// The service types that the company offers (F-15.1, F-02). A method with an <see cref="Actor"/> is for
/// staff and asks for its permission, and each change writes an entry into the audit log. The other ones
/// are for the modules.
/// </summary>
public interface IServiceTypes
{
    /// <summary>One page of the list, by the order of the types. It needs the permission to see or to change them.</summary>
    Task<ListPage<ServiceTypeView>> ListAsync(Actor actor, RecordFilter filter, PageRequest page, CancellationToken cancellationToken);

    /// <summary>Every type, for a form or a filter that chooses one. Who manages vehicles may ask too.</summary>
    Task<IReadOnlyList<RecordChoice>> ListChoicesAsync(Actor actor, CancellationToken cancellationToken);

    /// <summary>One type. <c>common.not_found</c> when it is not there.</summary>
    Task<ServiceTypeView> GetAsync(Actor actor, Guid id, CancellationToken cancellationToken);

    /// <summary>Adds a type and returns its identifier.</summary>
    Task<Guid> AddAsync(Actor actor, ServiceTypeForm form, CancellationToken cancellationToken);

    /// <summary>
    /// Changes a type. <c>common.version_conflict</c> when somebody changed it since it was read, and
    /// <c>catalog.capacity_above_seats</c> when a vehicle of it has fewer seats than it would take passengers.
    /// </summary>
    Task ChangeAsync(Actor actor, Guid id, ServiceTypeForm form, long rowVersion, CancellationToken cancellationToken);

    /// <summary>Switches a type on or off, and changes nothing else.</summary>
    Task SwitchAsync(Actor actor, Guid id, bool isActive, long rowVersion, CancellationToken cancellationToken);

    /// <summary>Deletes a type that nothing uses, or fails with <c>catalog.record_in_use</c>.</summary>
    Task RemoveAsync(Actor actor, Guid id, long rowVersion, CancellationToken cancellationToken);

    /// <summary>One type, also one that is switched off, or null.</summary>
    Task<ServiceTypeInfo?> FindAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>The types that are switched on, in their order. Whether one has a price is not said here.</summary>
    Task<IReadOnlyList<ServiceTypeInfo>> ListActiveAsync(CancellationToken cancellationToken);
}

/// <summary>What a list of records with a flag shows.</summary>
/// <param name="Text">A part of a name, or null for every record.</param>
/// <param name="IsActive">Only the ones that are switched on, or off. Null for both.</param>
public sealed record RecordFilter(string? Text = null, bool? IsActive = null);

/// <summary>What a person says about a service type.</summary>
public sealed class ServiceTypeForm
{
    public const int LongestName = 60;
    public const int MostPassengers = 60;
    public const int LastOrder = 999;

    /// <summary>1 to 60 characters.</summary>
    public string? NameArabic { get; init; }

    /// <summary>1 to 60 characters.</summary>
    public string? NameEnglish { get; init; }

    /// <summary>1 to 60 passengers, without the driver.</summary>
    public int? Capacity { get; init; }

    /// <summary>1 to 999. A list is ascending.</summary>
    public int? Order { get; init; }

    public DispatchMode? Mode { get; init; }

    public bool IsActive { get; init; }

    /// <summary>Notes everything that is wrong with it.</summary>
    public void Check(Validation validation)
    {
        RecordNames.Check(NameArabic, isRequired: true, LongestName, "nameArabic", validation);
        RecordNames.Check(NameEnglish, isRequired: true, LongestName, "nameEnglish", validation);
        RecordNames.Check(Capacity, 1, MostPassengers, "capacity", validation);
        RecordNames.Check(Order, 1, LastOrder, "order", validation);
        validation.Require(Mode is null || Enum.IsDefined(Mode.Value), "mode", FieldError.UnknownValue);
        validation.Require(Mode is not null, "mode", FieldError.Required);
    }
}

/// <summary>A service type as staff see it.</summary>
public sealed class ServiceTypeView
{
    public required Guid Id { get; init; }

    public required RecordNames Names { get; init; }

    public required int Capacity { get; init; }

    public required int Order { get; init; }

    public required DispatchMode Mode { get; init; }

    public required bool IsActive { get; init; }

    /// <summary>So many vehicles have it, also ones that are switched off.</summary>
    public required int Vehicles { get; init; }

    /// <summary>Whether a price is in force for it. Riders do not see a type without one (F-02 BR-3).</summary>
    public required bool HasFareRule { get; init; }

    /// <summary>The version that a change names.</summary>
    public required long RowVersion { get; init; }
}

/// <summary>A service type as another module sees it. A trip copies what it needs (F-02 BR-7).</summary>
public sealed record ServiceTypeInfo(Guid Id, RecordNames Names, int Capacity, DispatchMode Mode, bool IsActive);
