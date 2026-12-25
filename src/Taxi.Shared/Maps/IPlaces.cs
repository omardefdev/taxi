using Taxi.Shared.Errors;
using Taxi.Shared.Primitives;
using Taxi.Shared.Staff;

namespace Taxi.Shared.Maps;

/// <summary>
/// The places of the company: what riders and drivers search for and the map does not know, or knows
/// by another name. Each method needs <c>perm.catalog.place.manage</c>, and each change writes an entry
/// into the audit log.
/// </summary>
public interface IPlaces
{
    /// <summary>The most places that the table takes, because every search looks through all of them.</summary>
    const int Most = 2000;

    /// <summary>A new place with a name of the table within this distance is the same place.</summary>
    const int SamePlaceMetres = 50;

    /// <summary>Every place, by its Arabic name.</summary>
    Task<IReadOnlyList<PlaceView>> ListAsync(Actor actor, CancellationToken cancellationToken);

    /// <summary>One page of that list.</summary>
    /// <param name="actor">Who asks.</param>
    /// <param name="text">A part of a name in either language, compared as the names of the other records. Null for every place.</param>
    /// <param name="page">The wanted page.</param>
    /// <param name="cancellationToken">Ends the work.</param>
    Task<ListPage<PlaceView>> ListAsync(Actor actor, string? text, PageRequest page, CancellationToken cancellationToken);

    /// <summary>One place. <c>common.not_found</c> when it is not there.</summary>
    Task<PlaceView> GetAsync(Actor actor, Guid id, CancellationToken cancellationToken);

    /// <summary>Adds one place and returns its identifier. <c>catalog.place_limit_reached</c> when the table is full.</summary>
    Task<Guid> AddAsync(Actor actor, PlaceForm form, CancellationToken cancellationToken);

    /// <summary>
    /// Adds the places that are not there yet, all of them or none. A place is there already when one with
    /// the same Arabic name is within <see cref="SamePlaceMetres"/>, in the table or earlier in the list.
    /// </summary>
    Task<NewPlaces> AddMissingAsync(Actor actor, IReadOnlyList<PlaceForm> forms, CancellationToken cancellationToken);

    /// <summary>Changes a place. <c>common.version_conflict</c> when somebody changed it since it was read.</summary>
    Task ChangeAsync(Actor actor, Guid id, PlaceForm form, long rowVersion, CancellationToken cancellationToken);

    /// <summary>Removes a place for good. <c>common.not_found</c> when it is not there.</summary>
    Task RemoveAsync(Actor actor, Guid id, CancellationToken cancellationToken);

    /// <summary>Removes a place that somebody saw in a version. <c>common.version_conflict</c> when it has another one now.</summary>
    Task RemoveAsync(Actor actor, Guid id, long rowVersion, CancellationToken cancellationToken);
}

/// <summary>What a person says about a place.</summary>
public sealed class PlaceForm
{
    public const int LongestName = 100;

    /// <summary>1 to 100 characters.</summary>
    public string? NameArabic { get; init; }

    /// <summary>At most 100 characters. Null or empty when the place has no English name.</summary>
    public string? NameEnglish { get; init; }

    public GeoPoint? Point { get; init; }

    /// <summary>Notes everything that is wrong with it.</summary>
    /// <param name="validation">Takes the errors.</param>
    /// <param name="prefix">Goes before the name of each field, for a form that is one of several.</param>
    public void Check(Validation validation, string prefix = "")
    {
        CheckName(PlaceName.Clean(NameArabic), isRequired: true, prefix + "nameArabic", validation);
        CheckName(PlaceName.Clean(NameEnglish), isRequired: false, prefix + "nameEnglish", validation);
        validation.Require(Point is not null, prefix + "point", FieldError.Required);
    }

    private static void CheckName(string name, bool isRequired, string field, Validation validation) => validation
        .Require(name.Length > 0 || !isRequired, field, FieldError.Required)
        .Require(name.Length <= LongestName, field, FieldError.OutOfRange(isRequired ? 1 : 0, LongestName))
        .Require(PlaceName.IsPlainText(name), field, FieldError.Malformed);
}

/// <summary>A place as staff see it.</summary>
public sealed class PlaceView
{
    public required Guid Id { get; init; }

    public required string NameArabic { get; init; }

    public string? NameEnglish { get; init; }

    public required GeoPoint Point { get; init; }

    /// <summary>The version that a change names.</summary>
    public required long RowVersion { get; init; }
}

/// <summary>What came of a list of places.</summary>
/// <param name="Added">So many are new in the table.</param>
/// <param name="AlreadyThere">So many were left out.</param>
public sealed record NewPlaces(int Added, int AlreadyThere);
