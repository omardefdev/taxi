using System.Globalization;
using Taxi.Modules.Catalog.Domain;
using Taxi.Shared.Audit;
using Taxi.Shared.Errors;
using Taxi.Shared.Maps;
using Taxi.Shared.Primitives;
using Taxi.Shared.Staff;

namespace Taxi.Modules.Catalog.Application.Places;

/// <summary>Manages the places table (F-03, PLAN-11 section 3.9).</summary>
internal sealed class PlaceService(IPlaceStore store, IPlaceMemory memory, IAuditLog audit, TimeProvider clock) : IPlaces
{
    public const string Added = "catalog.place.added";
    public const string Changed = "catalog.place.changed";
    public const string Removed = "catalog.place.removed";

    /// <summary>The kind of the record that such an entry is about.</summary>
    private const string Subject = "place";

    public async Task<IReadOnlyList<PlaceView>> ListAsync(Actor actor, CancellationToken cancellationToken)
    {
        actor.Require(Permissions.Catalog.PlaceManage);
        return
        [.. (await store.ReadAsync(cancellationToken))
            .OrderBy(place => place.NameArabic, StringComparer.Ordinal).ThenBy(place => place.Id)
            .Select(ViewOf)];
    }

    public async Task<ListPage<PlaceView>> ListAsync(Actor actor, string? text, PageRequest page, CancellationToken cancellationToken)
    {
        var part = RecordText.PartOf(text ?? "");
        return ListPages.Of(
            await ListAsync(actor, cancellationToken), place => Has(place.NameArabic) || (place.NameEnglish is { } name && Has(name)), page);

        bool Has(string name) => RecordText.FormOf(name).Contains(part, StringComparison.Ordinal);
    }

    public async Task<PlaceView> GetAsync(Actor actor, Guid id, CancellationToken cancellationToken)
    {
        actor.Require(Permissions.Catalog.PlaceManage);
        return ViewOf(Find(await store.ReadAsync(cancellationToken), id));
    }

    public Task<Guid> AddAsync(Actor actor, PlaceForm form, CancellationToken cancellationToken)
    {
        actor.Require(Permissions.Catalog.PlaceManage);
        var place = Read(form);
        return ChangeAsync(
            table =>
            {
                Add(actor, table, place);
                return place.Id;
            },
            cancellationToken);
    }

    public Task<NewPlaces> AddMissingAsync(Actor actor, IReadOnlyList<PlaceForm> forms, CancellationToken cancellationToken)
    {
        actor.Require(Permissions.Catalog.PlaceManage);
        var validation = new Validation();
        for (var index = 0; index < forms.Count; index++)
        {
            forms[index].Check(validation, string.Create(CultureInfo.InvariantCulture, $"places[{index}]."));
        }

        validation.ThrowIfAny();
        var places = forms.Select(Read).ToList();
        return ChangeAsync(
            table =>
            {
                var known = table.Rows.ToLookup(place => PlaceText.FormOf(place.NameArabic), StringComparer.Ordinal);
                var added = new Dictionary<string, List<Place>>(StringComparer.Ordinal);
                foreach (var place in places)
                {
                    var name = PlaceText.FormOf(place.NameArabic);
                    var earlier = added.GetValueOrDefault(name) ?? [];
                    if (known[name].Concat(earlier).Any(other => other.Point.MetresTo(place.Point) <= IPlaces.SamePlaceMetres))
                    {
                        continue;
                    }

                    Add(actor, table, place);
                    added[name] = [.. earlier, place];
                }

                return new NewPlaces(table.Added.Count, places.Count - table.Added.Count);
            },
            cancellationToken);
    }

    public Task ChangeAsync(Actor actor, Guid id, PlaceForm form, long rowVersion, CancellationToken cancellationToken)
    {
        actor.Require(Permissions.Catalog.PlaceManage);
        var wanted = Read(form);
        return ChangeAsync(
            table =>
            {
                var place = Find(table.Rows, id, rowVersion);
                var changes = ChangesOf(place, wanted);
                if (changes.Count > 0)
                {
                    (place.NameArabic, place.NameEnglish, place.Point) = (wanted.NameArabic, wanted.NameEnglish, wanted.Point);
                    place.UpdatedAt = clock.GetUtcNow();
                    audit.Record(actor, new(Changed, Subject, id.ToString(), changes));
                }

                return true;
            },
            cancellationToken);
    }

    public Task RemoveAsync(Actor actor, Guid id, CancellationToken cancellationToken) =>
        RemoveAsync(actor, id, version: null, cancellationToken);

    public Task RemoveAsync(Actor actor, Guid id, long rowVersion, CancellationToken cancellationToken) =>
        RemoveAsync(actor, id, version: rowVersion, cancellationToken);

    private Task<bool> RemoveAsync(Actor actor, Guid id, long? version, CancellationToken cancellationToken)
    {
        actor.Require(Permissions.Catalog.PlaceManage);
        return ChangeAsync(
            table =>
            {
                var place = Find(table.Rows, id, version);
                table.Removed.Add(place);
                audit.Record(actor, new(Removed, Subject, id.ToString(), ChangesOf(place, null)));
                return true;
            },
            cancellationToken);
    }

    private async Task<T> ChangeAsync<T>(Func<PlaceTable, T> step, CancellationToken cancellationToken)
    {
        var result = await store.ChangeAsync(step, cancellationToken);
        memory.Forget();
        return result;
    }

    private void Add(Actor actor, PlaceTable table, Place place)
    {
        if (table.Rows.Count + table.Added.Count >= IPlaces.Most)
        {
            throw new AppException(CatalogErrors.PlaceLimitReached);
        }

        table.Added.Add(place);
        audit.Record(actor, new(Added, Subject, place.Id.ToString(), ChangesOf(null, place)));
    }

    /// <summary>The place, in the version that somebody saw. Null for who saw none.</summary>
    private static Place Find(IEnumerable<Place> rows, Guid id, long? version = null)
    {
        var place = rows.SingleOrDefault(place => place.Id == id) ?? throw new AppException(CommonErrors.NotFound);
        return version is null || place.RowVersion == version ? place : throw new AppException(CommonErrors.VersionConflict);
    }

    private static PlaceView ViewOf(Place place) => new()
    {
        Id = place.Id,
        NameArabic = place.NameArabic,
        NameEnglish = place.NameEnglish,
        Point = place.Point,
        RowVersion = place.RowVersion,
    };

    /// <summary>The fields that differ. Null stands for a place that is not there.</summary>
    private static List<AuditChange> ChangesOf(Place? before, Place? after)
    {
        (string Field, string? Before, string? After)[] fields =
        [
            ("name_arabic", before?.NameArabic, after?.NameArabic),
            ("name_english", before?.NameEnglish, after?.NameEnglish),
            ("point", before?.Point.ToString(), after?.Point.ToString()),
        ];
        return [.. fields.Where(field => field.Before != field.After).Select(field => AuditChange.Of(field.Field, field.Before, field.After))];
    }

    /// <summary>A new place from what a person said, or the error of every wrong field.</summary>
    private Place Read(PlaceForm form)
    {
        var validation = new Validation();
        form.Check(validation);
        validation.ThrowIfAny();
        var now = clock.GetUtcNow();
        return new()
        {
            Id = Guid.CreateVersion7(now),
            NameArabic = PlaceName.Clean(form.NameArabic),
            NameEnglish = PlaceName.Clean(form.NameEnglish) is { Length: > 0 } name ? name : null,
            Point = form.Point!,
            CreatedAt = now,
            UpdatedAt = now,
        };
    }
}
