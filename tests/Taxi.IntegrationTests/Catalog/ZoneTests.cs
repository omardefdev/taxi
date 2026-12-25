using Taxi.IntegrationTests.Events;
using Taxi.IntegrationTests.Staff;
using Taxi.Shared.Catalog;
using Taxi.Shared.Errors;
using Taxi.Shared.Maps;
using Taxi.Shared.Primitives;
using Taxi.Shared.Staff;
using static Taxi.IntegrationTests.Catalog.CatalogCalls;

namespace Taxi.IntegrationTests.Catalog;

/// <summary>AC-14-h, and AC-14-l for a zone. Every test begins with an empty table.</summary>
public sealed class ZoneTests(StaffServer server) : IClassFixture<StaffServer>, IAsyncLifetime
{
    /// <summary>Six corners around the middle of Aleppo.</summary>
    private static readonly GeoPoint[] Six =
        [new(36.17, 37.1), new(36.17, 37.17), new(36.2, 37.2), new(36.23, 37.17), new(36.23, 37.1), new(36.2, 37.07)];

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await server.ExecuteAsync("DELETE FROM catalog.zones");

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Each_change_is_stored_and_has_its_entry_with_the_border_as_one_value()
    {
        const string First = "36.17 37.1, 36.17 37.17, 36.2 37.2, 36.23 37.17, 36.23 37.1, 36.2 37.07";
        const string Then = "36.17 37.1, 36.17 37.17, 36.2 37.2";
        var sara = StaffWith(Permissions.Catalog.ZoneManage);
        var id = await server.CallAsync<IZones, Guid>(zones => zones.AddAsync(sara, ZoneForm(Six, " وسط  المدينة "), Cancellation));

        var added = await ZoneAsync(id);
        Assert.Equal((new("وسط المدينة", null), new(Six), true, 1L), (added.Names, added.Border, added.IsActive, added.RowVersion));

        await ChangeAsync(sara, id, 1, ZoneForm(Six[..3], "وسط المدينة", "City centre"));
        await ChangeAsync(sara, id, 2, ZoneForm(Six[..3], "وسط المدينة", "City centre"));
        await server.CallAsync<IZones>(zones => zones.SwitchAsync(sara, id, isActive: false, 2, Cancellation));
        Assert.Equal("common.version_conflict", await server.RefusalAsync<IZones>(zones => zones.RemoveAsync(sara, id, 2, Cancellation)));
        // The other direction is another value, although the zone stays where it is.
        await ChangeAsync(sara, id, 3, ZoneForm([.. Six[..3].Reverse()], "وسط المدينة", null, isActive: false));
        await server.CallAsync<IZones>(zones => zones.RemoveAsync(sara, id, 4, Cancellation));

        Assert.Equal("common.not_found", await server.RefusalAsync<IZones>(zones => zones.GetAsync(sara, id, Cancellation)));
        Assert.Equal(
            [
                $"catalog.zone.added name_arabic=>وسط المدينة border=>{First} active=>true",
                "catalog.zone.changed active=true>false",
                $"catalog.zone.changed name_english=>City centre border={First}>{Then}",
                $"catalog.zone.changed name_english=City centre> border={Then}>36.2 37.2, 36.17 37.17, 36.17 37.1",
                "catalog.zone.removed name_arabic=وسط المدينة> border=36.2 37.2, 36.17 37.17, 36.17 37.1> active=false>",
            ],
            await server.EntriesAsync(id));
    }

    [Fact]
    public async Task The_largest_entry_passes_the_limit_of_the_log()
    {
        // Every corner has all of its decimals, every one of them moves, and both names are as long as they can be.
        var id = await server.AddAsync(ZoneForm(Ring(new(-36.123457, -137.123457)), new('ع', 100), new('e', 100)));
        await ChangeAsync(Actor.System, id, 1, ZoneForm(Ring(new(-36.223459, -137.223459)), new('غ', 100), new('f', 100)));

        Assert.All((await ZoneAsync(id)).Border.Corners.Zip(Ring(new(-36.123457, -137.123457))), pair => Assert.NotEqual(pair.First, pair.Second));
        var entries = $"SELECT length(changes::text) FROM support.audit_entries WHERE action = 'catalog.zone.changed' AND subject_id = '{id}'";
        await EventHost.WaitUntilAsync(async () => (await server.QueryAsync<int>(entries)).Count == 1);
        // Both borders with 500 corners of about 23 signs. The limit is 64 KiB.
        Assert.InRange(Assert.Single(await server.QueryAsync<int>(entries)), 2 * 500 * 21, 30_000);

        static GeoPoint[] Ring(GeoPoint middle) =>
            [.. Enumerable.Range(0, 500).Select(index => index * 2 * Math.PI / 500).Select(turn =>
                new GeoPoint(middle.Lat + (0.05 * Math.Sin(turn)), middle.Lng + (0.05 * Math.Cos(turn))))];
    }

    [Fact]
    public async Task A_name_has_its_limits_and_an_english_one_may_be_missing()
    {
        await server.AddAsync(ZoneForm(Six, new('ع', 100), new('e', 100)));
        await server.AddAsync(ZoneForm(Six, "ع", " "));
        // Two zones without an English name are in nobody's way.
        await server.AddAsync(ZoneForm(Six, "غ", ""));

        Assert.Equal("nameArabic: out_of_range, nameEnglish: out_of_range", await AddAsync(ZoneForm(Six, new('ع', 101), new('e', 101))));
        Assert.Equal("corners: required, nameArabic: required", await AddAsync(ZoneForm([], "")));
        Assert.Equal("catalog.name_taken", await AddAsync(ZoneForm(Six, " ع ")));
        Assert.Equal("catalog.name_taken", await AddAsync(ZoneForm(Six, null, new('E', 100))));
    }

    [Fact]
    public async Task A_wrong_border_is_refused_with_its_limit_in_words_or_with_its_place()
    {
        var short1 = await FailureAsync(ZoneForm([Six[0], new(36.17, 37.100001), Six[2]]));
        var two = await FailureAsync(ZoneForm(Six[..2]));
        var small = await FailureAsync(ZoneForm([new(36.2, 37.1), new(36.2, 37.1001), new(36.2001, 37.1001)]));
        var far = await FailureAsync(ZoneForm([new(36.2, 37.1), new(36.2, 37.7), new(36.3, 37.4)]));
        var both = await FailureAsync(ZoneForm([Six[0], Six[1], Six[4], Six[3]], ""));
        var crossing = await FailureAsync(ZoneForm([new(36.2, 37.1), new(36.2, 37.2), new(36.3, 37.1), new(36.3, 37.2)]));

        Assert.All([short1, two, small, far], refusal => Assert.Equal("out_of_range", Assert.Single(refusal.Fields!["corners"]).Code));
        Assert.Equal(
            [
                new("المسافة بين النقطة 1 والنقطة التي تليها يجب أن تكون من 1 متر إلى 50 كم.", "Corner 1 and the next one must be 1 metre to 50 km apart."),
                new("لحدود المنطقة من 3 إلى 500 نقطة.", "A border has 3 to 500 corners."),
                new("مساحة المنطقة يجب ألا تقل عن 1000 متر مربع.", "The area must be at least 1000 square metres."),
                new("المسافة بين النقطة 1 والنقطة التي تليها يجب أن تكون من 1 متر إلى 50 كم.", "Corner 1 and the next one must be 1 metre to 50 km apart."),
            ],
            ((AppException[])[short1, two, small, far]).Select(refusal => refusal.Fields!["corners"][0].Message));
        // The other fields come first. A crossing has an answer of its own.
        Assert.Equal(["nameArabic"], both.Fields!.Keys);
        Assert.Equal(("catalog.zone_border_crosses", 422, new(36.25, 37.15)), (crossing.Error.Code, crossing.Error.Status, crossing.At));
        Assert.Equal([0L], await server.QueryAsync<long>("SELECT count(*) FROM catalog.zones"));
    }

    [Fact]
    public async Task The_table_takes_200_zones_and_no_more()
    {
        await server.ExecuteAsync(
            """
            INSERT INTO catalog.zones (id, border, is_active, created_at, updated_at, row_version, name_arabic, name_arabic_form)
            SELECT gen_random_uuid(), ST_GeomFromText('POLYGON((36 33,36.1 33,36.1 33.1,36 33))', 4326)::geography, false, now(), now(), 1, 'منطقه ' || n, 'منطقه ' || n
            FROM generate_series(1, 199) n
            """);
        var last = await server.AddAsync(ZoneForm(Six));

        Assert.Equal("catalog.zone_limit_reached", await AddAsync(ZoneForm(Six)));
        await server.CallAsync<IZones>(zones => zones.RemoveAsync(Actor.System, last, 1, Cancellation));
        Assert.Equal("", await AddAsync(ZoneForm(Six)));
    }

    [Fact]
    public async Task A_point_belongs_to_the_zones_that_hold_it()
    {
        var id = await server.AddAsync(ZoneForm(Six, "وسط", "Centre"));
        server.Clock.Advance(TimeSpan.FromSeconds(1));
        var east = await server.AddAsync(ZoneForm([new(36.19, 37.15), new(36.19, 37.25), new(36.21, 37.25), new(36.21, 37.15)], "شرق"));

        // F-15/AC-7, and a corner, and outside.
        Assert.Equal([new(id, new("وسط", "Centre"))], await CoveringAsync(new(36.2, 37.1)));
        Assert.Equal([id], (await CoveringAsync(Six[0])).Select(zone => zone.Id));
        Assert.Empty(await CoveringAsync(new(36.16, 37.13)));
        // Where two overlap, both answer.
        Assert.Equal([id, east], (await CoveringAsync(new(36.2, 37.18))).Select(zone => zone.Id));

        await server.CallAsync<IZones>(zones => zones.SwitchAsync(Actor.System, id, isActive: false, 1, Cancellation));
        Assert.Empty(await CoveringAsync(new(36.2, 37.1)));
        Assert.Equal([east], (await CoveringAsync(new(36.2, 37.18))).Select(zone => zone.Id));
    }

    [Fact]
    public async Task No_point_of_a_side_that_two_zones_share_is_lost()
    {
        GeoPoint south = new(36.171111, 37.151234), north = new(36.176345, 37.153217);
        await server.AddAsync(ZoneForm([new(36.171, 37.14), south, north, new(36.177, 37.14)]));
        await server.AddAsync(ZoneForm([south, new(36.171, 37.16), new(36.177, 37.16), north]));

        // Places as a phone sends them, with six decimals, and so up to some centimetres beside the side.
        var lost = new List<GeoPoint>();
        for (var step = 0; step <= 200; step++)
        {
            var part = step / 200d;
            GeoPoint point = new(south.Lat + (part * (north.Lat - south.Lat)), south.Lng + (part * (north.Lng - south.Lng)));
            if ((await CoveringAsync(point)).Count == 0)
            {
                lost.Add(point);
            }
        }

        Assert.Empty(lost);
        // They share a border and nothing more.
        Assert.All((await ListAsync(new())).Rows, zone => Assert.Empty(zone.Overlaps));
    }

    [Fact]
    public async Task The_list_has_the_corners_the_area_and_the_names_of_the_overlaps()
    {
        var centre = await server.AddAsync(ZoneForm(Six, "وسط", "Centre 50%"));
        server.Clock.Advance(TimeSpan.FromSeconds(1));
        var east = await server.AddAsync(ZoneForm([new(36.19, 37.15), new(36.19, 37.25), new(36.21, 37.25), new(36.21, 37.15)], "شرق", isActive: false));
        server.Clock.Advance(TimeSpan.FromSeconds(1));
        var far = await server.AddAsync(ZoneForm([new(33, 36), new(33, 36.1), new(33.1, 36.1)], "بعيد"));

        var all = await ListAsync(new());
        Assert.Equal([far, east, centre], all.Rows.Select(zone => zone.Id));
        Assert.Equal([3, 4, 6], all.Rows.Select(zone => zone.Corners));
        Assert.InRange(all.Rows[2].SquareMetres, 59_800_000, 60_000_000);
        // A zone that is switched off can overlap too.
        Assert.Equal(["", "وسط", "شرق"], all.Rows.Select(zone => string.Join(',', zone.Overlaps.Select(names => names.Arabic))));

        Assert.Equal([centre], (await ListAsync(new("%"))).Rows.Select(zone => zone.Id));
        Assert.Equal([east], (await ListAsync(new(IsActive: false))).Rows.Select(zone => zone.Id));
        // The overlap of a zone that the page shows with one that it does not.
        Assert.Equal(["شرق"], Assert.Single((await ListAsync(new("وسط"))).Rows).Overlaps.Select(names => names.Arabic));
        Assert.Equal([centre, east, far], (await server.CallAsync<IZones, IReadOnlyList<ZoneView>>(
            zones => zones.ListAllAsync(Actor.System, Cancellation))).Select(zone => zone.Id));
    }

    [Fact]
    public async Task The_area_of_the_rule_and_the_one_of_the_database_agree()
    {
        await server.AddAsync(ZoneForm(Six));

        var stored = Assert.Single((await ListAsync(new())).Rows).SquareMetres;

        Assert.InRange(Modules.Catalog.Domain.ZoneBorder.SquareMetresOf(Six) / stored, 0.99, 1.01);
    }

    [Fact]
    public async Task Nobody_without_a_permission_sees_or_changes_a_zone()
    {
        var id = await server.AddAsync(ZoneForm(Six));
        var blind = Without(Permissions.Catalog.ServiceTypeView, Permissions.Catalog.ZoneManage);
        var viewer = Without(Permissions.Catalog.ZoneManage);

        Assert.All(
            [
                await server.RefusalAsync<IZones>(zones => zones.ListAsync(blind, new(), All, Cancellation)),
                await server.RefusalAsync<IZones>(zones => zones.ListAllAsync(blind, Cancellation)),
                await server.RefusalAsync<IZones>(zones => zones.GetAsync(blind, id, Cancellation)),
                await server.RefusalAsync<IZones>(zones => zones.AddAsync(viewer, ZoneForm(Six), Cancellation)),
                await server.RefusalAsync<IZones>(zones => zones.ChangeAsync(viewer, id, ZoneForm(Six), 1, Cancellation)),
                await server.RefusalAsync<IZones>(zones => zones.SwitchAsync(viewer, id, isActive: false, 1, Cancellation)),
                await server.RefusalAsync<IZones>(zones => zones.RemoveAsync(viewer, id, 1, Cancellation)),
            ],
            refusal => Assert.Equal("common.permission_denied", refusal));
        foreach (var actor in (Actor[])[viewer, StaffWith(Permissions.Catalog.ZoneManage)])
        {
            Assert.Equal("", await server.RefusalAsync<IZones>(zones => zones.GetAsync(actor, id, Cancellation)));
            Assert.Equal("", await server.RefusalAsync<IZones>(zones => zones.ListAllAsync(actor, Cancellation)));
        }
    }

    private Task<string> AddAsync(ZoneForm form) => server.RefusalAsync<IZones>(zones => zones.AddAsync(Actor.System, form, Cancellation));

    private Task<AppException> FailureAsync(ZoneForm form) => Assert.ThrowsAsync<AppException>(() => server.AddAsync(form));

    private Task ChangeAsync(Actor actor, Guid id, long rowVersion, ZoneForm form) =>
        server.CallAsync<IZones>(zones => zones.ChangeAsync(actor, id, form, rowVersion, Cancellation));

    private Task<ZoneView> ZoneAsync(Guid id) => server.CallAsync<IZones, ZoneView>(zones => zones.GetAsync(Actor.System, id, Cancellation));

    private Task<IReadOnlyList<ZoneInfo>> CoveringAsync(GeoPoint point) =>
        server.CallAsync<IZones, IReadOnlyList<ZoneInfo>>(zones => zones.ListCoveringAsync(point, Cancellation));

    private Task<ListPage<ZoneRow>> ListAsync(RecordFilter filter) =>
        server.CallAsync<IZones, ListPage<ZoneRow>>(zones => zones.ListAsync(Actor.System, filter, All, Cancellation));
}
