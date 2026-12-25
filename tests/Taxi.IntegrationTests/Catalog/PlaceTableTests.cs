using Taxi.IntegrationTests.Events;
using Taxi.IntegrationTests.Staff;
using Taxi.Shared.Errors;
using Taxi.Shared.Maps;
using Taxi.Shared.Primitives;
using Taxi.Shared.Requests;
using Taxi.Shared.Staff;

namespace Taxi.IntegrationTests.Catalog;

/// <summary>AC-11-n: the places table behind its interface. Every test begins with an empty table.</summary>
public sealed class PlaceTableTests(StaffServer server) : IClassFixture<StaffServer>, IAsyncLifetime
{
    private static readonly GeoPoint Square = new(33.513807, 36.276528);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await server.ExecuteAsync("DELETE FROM catalog.places");

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Each_change_is_stored_and_has_an_entry_in_the_audit_log()
    {
        var sara = Staff("sara", Permissions.Catalog.PlaceManage);
        var id = await CallAsync(places => places.AddAsync(sara, Form("  مكتب   الشركة ", " ", Square), Cancellation));

        var added = Assert.Single(await ListAsync());
        Assert.Equal((id, "مكتب الشركة", null, Square, 1L), (added.Id, added.NameArabic, added.NameEnglish, added.Point, added.RowVersion));

        await CallAsync(places => places.ChangeAsync(sara, id, Form("مكتب الشركة", "Company office", new(33.5, -36.25)), 1, Cancellation));
        var changed = Assert.Single(await ListAsync());
        Assert.Equal(("Company office", new(33.5, -36.25), 2L), (changed.NameEnglish, changed.Point, changed.RowVersion));

        // The same again is no change, and an old version is refused.
        await CallAsync(places => places.ChangeAsync(sara, id, Form("مكتب الشركة", "Company office", new(33.5, -36.25)), 2, Cancellation));
        Assert.Equal("common.version_conflict", await RefusalAsync(places => places.ChangeAsync(sara, id, Form("آخر", null, Square), 1, Cancellation)));

        Assert.Equal("common.version_conflict", await RefusalAsync(places => places.RemoveAsync(sara, id, 1, Cancellation)));
        Assert.Equal(2, (await CallAsync(places => places.GetAsync(sara, id, Cancellation))).RowVersion);

        await CallAsync(places => places.RemoveAsync(sara, id, 2, Cancellation));
        Assert.Empty(await ListAsync());
        Assert.Equal("common.not_found", await RefusalAsync(places => places.GetAsync(sara, id, Cancellation)));
        Assert.Equal("common.not_found", await RefusalAsync(places => places.RemoveAsync(sara, id, Cancellation)));
        Assert.Equal("common.not_found", await RefusalAsync(places => places.ChangeAsync(sara, id, Form("آخر", null, Square), 1, Cancellation)));

        var entries = $"SELECT concat_ws(' ', action, subject_kind, actor_name, changes) FROM support.audit_entries WHERE subject_id = '{id}' ORDER BY action";
        await EventHost.WaitUntilAsync(async () => (await server.QueryAsync<string>(entries)).Count >= 3);
        Assert.Collection(
            await server.QueryAsync<string>(entries),
            entry => AssertEntry(entry, "catalog.place.added place sara ", "مكتب الشركة", "33.513807 36.276528"),
            entry => AssertEntry(entry, "catalog.place.changed place sara ", "Company office", "33.513807 36.276528", "33.5 -36.25"),
            entry => AssertEntry(entry, "catalog.place.removed place sara ", "مكتب الشركة", "Company office", "33.5 -36.25"));
    }

    [Fact]
    public async Task Nobody_without_the_permission_sees_or_changes_a_place()
    {
        var omar = Staff("omar", [.. Permissions.All.Where(permission => permission != Permissions.Catalog.PlaceManage)]);
        var id = await CallAsync(places => places.AddAsync(Actor.System, Form("مكتب", null, Square), Cancellation));

        Assert.All(
            [
                await RefusalAsync(places => places.ListAsync(omar, Cancellation)),
                await RefusalAsync(places => places.AddAsync(omar, Form("آخر", null, Square), Cancellation)),
                await RefusalAsync(places => places.AddMissingAsync(omar, [Form("آخر", null, Square)], Cancellation)),
                await RefusalAsync(places => places.ChangeAsync(omar, id, Form("آخر", null, Square), 1, Cancellation)),
                await RefusalAsync(places => places.RemoveAsync(omar, id, Cancellation)),
                await RefusalAsync(places => places.RemoveAsync(omar, id, 1, Cancellation)),
                await RefusalAsync(places => places.GetAsync(omar, id, Cancellation)),
                await RefusalAsync(places => places.ListAsync(omar, null, new(1, 25), Cancellation)),
            ],
            refusal => Assert.Equal("common.permission_denied", refusal));
        Assert.Equal("مكتب", Assert.Single(await ListAsync()).NameArabic);
    }

    [Fact]
    public async Task A_name_has_its_limits_and_a_place_its_point()
    {
        var longest = new string('م', 100);
        await CallAsync(places => places.AddAsync(Actor.System, Form(longest, new string('a', 100), Square), Cancellation));

        Assert.Equal(
            "nameArabic: required, nameEnglish: out_of_range, point: required",
            await RefusalAsync(places => places.AddAsync(Actor.System, Form(" \u200F ", new string('a', 101), null), Cancellation)));
        Assert.Equal("nameArabic: out_of_range", await RefusalAsync(places => places.AddAsync(Actor.System, Form(longest + "م", null, Square), Cancellation)));
        Assert.Equal("nameArabic: malformed", await RefusalAsync(places => places.AddAsync(Actor.System, Form("مكتب\0", null, Square), Cancellation)));
        Assert.Equal(
            "places[1].nameArabic: required",
            await RefusalAsync(places => places.AddMissingAsync(Actor.System, [Form("أول", null, Square), Form("", null, Square)], Cancellation)));
        Assert.Single(await ListAsync());
    }

    [Fact]
    public async Task The_table_takes_2000_places_and_no_more()
    {
        await FillAsync(1998);

        // Three at once for two places.
        var both = await Task.WhenAll(Enumerable.Range(0, 3).Select(index => RefusalAsync(
            places => places.AddAsync(Actor.System, Form($"جديد {index}", null, Square), Cancellation))));
        Assert.Equal(["", "", "catalog.place_limit_reached"], both.Order(StringComparer.Ordinal));

        await server.ExecuteAsync("DELETE FROM catalog.places WHERE name_arabic = 'مكان 7'");
        Assert.Equal("catalog.place_limit_reached", await RefusalAsync(places => places.AddMissingAsync(
            Actor.System, [Form("أول", null, Square), Form("ثان", null, Square)], Cancellation)));
        Assert.Equal([1999L], await server.QueryAsync<long>("SELECT count(*) FROM catalog.places"));

        // What is there already takes no room.
        var added = await CallAsync(places => places.AddMissingAsync(
            Actor.System, [Form("مكان 8", null, new(33, 36)), Form("أول", null, Square)], Cancellation));
        Assert.Equal(new(Added: 1, AlreadyThere: 1), added);
    }

    [Fact]
    public async Task A_list_leaves_out_what_is_there_and_what_it_names_twice()
    {
        // About 45 and 56 metres to the north.
        GeoPoint near = new(33.514207, 36.276528), far = new(33.514307, 36.276528);
        await CallAsync(places => places.AddAsync(Actor.System, Form("ساحة الأمويين", null, Square), Cancellation));

        var added = await CallAsync(places => places.AddMissingAsync(
            Actor.System,
            [
                Form("ساحه الامويين", "Umayyad Square", near),
                Form("ساحة الأمويين", null, far),
                Form("كراج", null, Square),
                Form("كراج", null, near),
                Form("كراج", null, new(36.2, 37.1)),
            ],
            Cancellation));

        Assert.Equal(new(Added: 3, AlreadyThere: 2), added);
        Assert.Equal(["ساحة الأمويين", "ساحة الأمويين", "كراج", "كراج"], (await ListAsync()).Select(place => place.NameArabic));
    }

    private static PlaceForm Form(string? arabic, string? english, GeoPoint? point) => new() { NameArabic = arabic, NameEnglish = english, Point = point };

    private static Actor Staff(string userName, params string[] permissions) => Actor.Of(new()
    {
        AccountId = Guid.NewGuid(),
        SessionId = Guid.NewGuid(),
        UserName = userName,
        Name = userName,
        Language = Language.Arabic,
        Roles = [],
        Permissions = permissions.ToHashSet(StringComparer.Ordinal),
    });

    private static void AssertEntry(string entry, string start, params string[] parts)
    {
        Assert.StartsWith(start, entry, StringComparison.Ordinal);
        Assert.All(parts, part => Assert.Contains($"\"{part}\"", entry, StringComparison.Ordinal));
    }

    private Task FillAsync(int count) => server.ExecuteAsync(
        $"""
        INSERT INTO catalog.places (id, name_arabic, point, created_at, updated_at, row_version)
        SELECT gen_random_uuid(), 'مكان ' || number, ST_Point(36, 33)::geography, now(), now(), 1 FROM generate_series(1, {count}) AS number
        """);

    private Task<IReadOnlyList<PlaceView>> ListAsync() => CallAsync(places => places.ListAsync(Actor.System, Cancellation));

    private Task<T> CallAsync<T>(Func<IPlaces, Task<T>> call) => server.CallAsync(call);

    private Task CallAsync(Func<IPlaces, Task> call) => server.CallAsync(call);

    /// <summary>The code of the refusal, or its fields with their codes. Empty when the call worked.</summary>
    private async Task<string> RefusalAsync(Func<IPlaces, Task> call)
    {
        try
        {
            await CallAsync(call);
            return "";
        }
        catch (AppException refusal)
        {
            return refusal.Fields is { } fields
                ? string.Join(", ", fields.OrderBy(field => field.Key, StringComparer.Ordinal).Select(field => $"{field.Key}: {field.Value[0].Code}"))
                : refusal.Error.Code;
        }
    }
}
