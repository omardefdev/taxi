using Taxi.Shared.Errors;
using Taxi.Shared.Primitives;
using Taxi.Shared.Staff;

namespace Taxi.Shared.Catalog;

/// <summary>
/// The zones that staff draw on the map (F-15.3). A method with an <see cref="Actor"/> is for staff and
/// asks for its permission, and each change writes an entry into the audit log. The other one is for the
/// modules.
/// </summary>
public interface IZones
{
    /// <summary>The most zones, because the page of the zones draws all of them.</summary>
    const int Most = 200;

    /// <summary>One page of the list, the newest first.</summary>
    Task<ListPage<ZoneRow>> ListAsync(Actor actor, RecordFilter filter, PageRequest page, CancellationToken cancellationToken);

    /// <summary>Every zone with its border, for the map.</summary>
    Task<IReadOnlyList<ZoneView>> ListAllAsync(Actor actor, CancellationToken cancellationToken);

    /// <summary>One zone. <c>common.not_found</c> when it is not there.</summary>
    Task<ZoneView> GetAsync(Actor actor, Guid id, CancellationToken cancellationToken);

    /// <summary>
    /// Adds a zone and returns its identifier. <c>catalog.zone_border_crosses</c> names the place where the
    /// border crosses or touches itself, and <c>catalog.zone_limit_reached</c> says that the table is full.
    /// </summary>
    Task<Guid> AddAsync(Actor actor, ZoneForm form, CancellationToken cancellationToken);

    /// <summary>
    /// Changes a zone, with the same rules. <c>catalog.zones_overlap</c> when it would overlap another active zone
    /// while both have a fare rule for one service type.
    /// </summary>
    Task ChangeAsync(Actor actor, Guid id, ZoneForm form, long rowVersion, CancellationToken cancellationToken);

    /// <summary>Switches a zone on or off, and changes nothing else. A zone that is switched on may not overlap either.</summary>
    Task SwitchAsync(Actor actor, Guid id, bool isActive, long rowVersion, CancellationToken cancellationToken);

    /// <summary>Deletes a zone that nothing uses, or fails with <c>catalog.record_in_use</c>.</summary>
    Task RemoveAsync(Actor actor, Guid id, long rowVersion, CancellationToken cancellationToken);

    /// <summary>
    /// The active zones that hold a point, the oldest first. The border belongs to a zone. They are several
    /// where zones overlap or share a border. The database gives the answer, and nobody calculates it a second time.
    /// </summary>
    Task<IReadOnlyList<ZoneInfo>> ListCoveringAsync(GeoPoint point, CancellationToken cancellationToken);
}

/// <summary>What a person says about a zone.</summary>
public sealed class ZoneForm
{
    public const int LongestName = 100;

    /// <summary>1 to 100 characters.</summary>
    public string? NameArabic { get; init; }

    /// <summary>At most 100 characters. Null or empty when the zone has no English name.</summary>
    public string? NameEnglish { get; init; }

    /// <summary>The corners in their order. The module Catalog says which borders are right.</summary>
    public IReadOnlyList<GeoPoint> Corners { get; init; } = [];

    public bool IsActive { get; init; }

    /// <summary>Notes what is wrong with it, except its border.</summary>
    public void Check(Validation validation)
    {
        RecordNames.Check(NameArabic, isRequired: true, LongestName, "nameArabic", validation);
        RecordNames.Check(NameEnglish, isRequired: false, LongestName, "nameEnglish", validation);
        validation.Require(Corners.Count > 0, "corners", FieldError.Required);
    }
}

/// <summary>A zone with its border, as staff see it.</summary>
public sealed class ZoneView
{
    public required Guid Id { get; init; }

    public required RecordNames Names { get; init; }

    public required GeoPolygon Border { get; init; }

    public required bool IsActive { get; init; }

    /// <summary>The version that a change names.</summary>
    public required long RowVersion { get; init; }
}

/// <summary>A row of the list of the zones.</summary>
public sealed class ZoneRow
{
    public required Guid Id { get; init; }

    public required RecordNames Names { get; init; }

    public required int Corners { get; init; }

    public required double SquareMetres { get; init; }

    /// <summary>The zones that share more than a border with it, also ones that are switched off.</summary>
    public required IReadOnlyList<RecordNames> Overlaps { get; init; }

    public required bool IsActive { get; init; }

    /// <summary>The version that a change names.</summary>
    public required long RowVersion { get; init; }
}

/// <summary>A zone as another module sees it.</summary>
public sealed record ZoneInfo(Guid Id, RecordNames Names);
