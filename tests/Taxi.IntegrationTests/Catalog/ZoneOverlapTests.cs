using Taxi.IntegrationTests.Staff;
using Taxi.Shared.Catalog;
using Taxi.Shared.Errors;
using Taxi.Shared.Primitives;
using Taxi.Shared.Staff;
using static Taxi.IntegrationTests.Catalog.CatalogCalls;
using static Taxi.IntegrationTests.Catalog.FareRuleTests;

namespace Taxi.IntegrationTests.Catalog;

/// <summary>AC-15-g and AC-15-i: zones that carry one service type do not overlap, and a record that a version names stays.</summary>
public sealed class ZoneOverlapTests(StaffServer server) : IClassFixture<StaffServer>, IAsyncLifetime
{
    /// <summary>What the refusal says when the zone of the west stands in the way.</summary>
    private const string West = "catalog.zones_overlap The other zone: \u2068West\u2069";

    private Guid _west;
    private Guid _type;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    /// <summary>Each test begins with one zone that carries one type.</summary>
    public async ValueTask InitializeAsync()
    {
        await server.ExecuteAsync("DELETE FROM catalog.fare_rule_versions");
        await server.ExecuteAsync("DELETE FROM catalog.zones");
        _type = await server.AddAsync(TypeForm());
        _west = await server.AddAsync(ZoneForm(Square(33, 36), "الغرب", "West"));
        await PublishAsync(_type, _west);
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task A_version_for_a_zone_that_overlaps_is_not_published()
    {
        var east = await server.AddAsync(ZoneForm(Square(33, 36.05), "الشرق"));
        var draft = await server.AddAsync(RuleForm(_type, east, Start()));

        Assert.Equal(West, await PublishAsync(draft));
        Assert.Equal((FareRuleState.Draft, 1L), ((await server.RuleAsync(draft)).State, (await server.RuleAsync(draft)).RowVersion));

        // A zone that is switched off is in nobody's way, on both sides.
        await SwitchAsync(_west, false, 1);
        Assert.Equal("", await PublishAsync(draft));
        Assert.Equal("catalog.zones_overlap The other zone: \u2068الشرق\u2069", await SwitchAsync(_west, true, 2));
    }

    [Fact]
    public async Task A_zone_that_carries_the_type_does_not_move_over_another_one()
    {
        var east = await server.AddAsync(ZoneForm(Square(33, 36.2), "الشرق", "East"));
        await PublishAsync(_type, east);

        Assert.Equal(West, await MoveAsync(east, Square(33, 36.05), 1));
        // F-15/AC-9 names the zone in both languages.
        var refusal = await Assert.ThrowsAsync<AppException>(() => ChangeAsync(east, Square(33, 36.05), 1));
        Assert.Equal((409, new LocalizedText("المنطقة الأخرى: \u2068الغرب\u2069", "The other zone: \u2068West\u2069")), (refusal.Error.Status, refusal.Reason));

        // A shared side is no overlap, and the zone may move there. A new name alone passes as well.
        Assert.Equal("", await MoveAsync(east, Square(33, 36.1), 1));
        Assert.Equal("", await MoveAsync(east, Square(33, 36.1), 2));
        // Switched off, it goes where it wants, and does not come back.
        Assert.Equal("", await server.RefusalAsync<IZones>(zones =>
            zones.ChangeAsync(Actor.System, east, ZoneForm(Square(33, 36.05), "الشرق", "East", isActive: false), 3, Cancellation)));
        Assert.Equal(West, await SwitchAsync(east, true, 4));
        Assert.Equal(West, await MoveAsync(east, Square(33, 36.05), 4));
        Assert.False((await ZoneAsync(east)).IsActive);
    }

    [Fact]
    public async Task What_carries_no_common_type_may_overlap()
    {
        var other = await server.AddAsync(TypeForm());
        // Nothing, a draft, a withdrawn version, another type, and a version for all zones.
        var (nothing, draft, withdrawn, another) = (
            await server.AddAsync(ZoneForm(Square(33, 36.01))), await server.AddAsync(ZoneForm(Square(33, 36.02))),
            await server.AddAsync(ZoneForm(Square(33, 36.2))), await server.AddAsync(ZoneForm(Square(33, 36.04))));
        await server.AddAsync(RuleForm(_type, draft, Start(), "A-1"));
        var taken = await PublishAsync(_type, withdrawn);
        await server.CallAsync<IFareRules>(rules => rules.WithdrawAsync(Actor.System, taken, "خطأ", 2, Cancellation));
        await PublishAsync(other, another);
        await PublishAsync(_type, null);

        Assert.Equal("", await MoveAsync(nothing, Square(33, 36.05), 1));
        Assert.Equal("", await MoveAsync(draft, Square(33, 36.05), 1));
        Assert.Equal("", await MoveAsync(withdrawn, Square(33, 36.05), 1));
        Assert.Equal("", await MoveAsync(another, Square(33, 36.05), 1));
        Assert.Equal(["", ""], [await SwitchAsync(another, false, 2), await SwitchAsync(another, true, 3)]);
        // And the other way round: the zone that carries the type moves over all of them.
        Assert.Equal("", await MoveAsync(_west, Square(33, 36.03), 1, "الغرب"));
    }

    [Fact]
    public async Task A_zone_carries_a_type_also_while_its_version_waits_and_after_a_later_one_came()
    {
        var east = await server.AddAsync(ZoneForm(Square(33, 36.05), "الشرق"));
        var draft = await server.AddAsync(RuleForm(_type, east, Start().AddDays(9)));
        // The version of the west starts tomorrow. Then it is in force, and then a second one is.
        Assert.Equal(West, await PublishAsync(draft));
        await PublishAsync(_type, _west, Start().AddDays(1));
        server.Clock.Advance(TimeSpan.FromDays(1.5));
        Assert.Equal(West, await PublishAsync(draft));
        server.Clock.Advance(TimeSpan.FromDays(1));
        Assert.Equal(West, await PublishAsync(draft));
    }

    [Fact]
    public async Task A_service_type_and_a_zone_that_a_version_names_are_not_deleted()
    {
        const string InUse = "catalog.record_in_use A fare rule uses it.";
        var (type, zone) = (await server.AddAsync(TypeForm()), await server.AddAsync(ZoneForm(Square(35, 36))));
        var draft = await server.AddAsync(RuleForm(type, zone, Start()));

        Assert.Equal([InUse, InUse], [await RemoveTypeAsync(type), await RemoveZoneAsync(zone)]);
        await server.PublishAsync(draft);
        Assert.Equal([InUse, InUse], [await RemoveTypeAsync(type), await RemoveZoneAsync(zone)]);
        await server.CallAsync<IFareRules>(rules => rules.WithdrawAsync(Actor.System, draft, "خطأ", 2, Cancellation));
        Assert.Equal([InUse, InUse], [await RemoveTypeAsync(type), await RemoveZoneAsync(zone)]);

        var (free, empty) = (await server.AddAsync(TypeForm()), await server.AddAsync(ZoneForm(Square(35, 37))));
        var second = await server.AddAsync(RuleForm(free, empty));
        await server.CallAsync<IFareRules>(rules => rules.RemoveAsync(Actor.System, second, 1, Cancellation));
        Assert.Equal(["", ""], [await RemoveTypeAsync(free), await RemoveZoneAsync(empty)]);
    }

    [Fact]
    public async Task Two_publications_at_one_moment_never_break_the_rule_together()
    {
        for (var round = 0; round < 25; round++)
        {
            var type = await server.AddAsync(TypeForm());
            var (north, south) = (await server.AddAsync(ZoneForm(Square(35, 36))), await server.AddAsync(ZoneForm(Square(35.05, 36))));
            var (one, two) = (await server.AddAsync(RuleForm(type, north, Start())), await server.AddAsync(RuleForm(type, south, Start())));

            var answers = await RecordUseTests.TogetherAsync(() => PublishAsync(one), () => PublishAsync(two));

            Assert.Single(answers, "");
            Assert.Single(answers, answer => answer.StartsWith("catalog.zones_overlap ", StringComparison.Ordinal));
        }

        Assert.Empty(await server.QueryAsync<Guid>(
            """
            SELECT one.id FROM catalog.fare_rule_versions one
            JOIN catalog.fare_rule_versions two ON two.service_type_id = one.service_type_id AND two.zone_id <> one.zone_id
            JOIN catalog.zones a ON a.id = one.zone_id AND a.is_active JOIN catalog.zones b ON b.id = two.zone_id AND b.is_active
            WHERE one.state = 'Published' AND two.state = 'Published' AND ST_Relate(a.border::geometry, b.border::geometry, 'T********')
            """));
    }

    /// <summary>A whole minute about a day from now.</summary>
    private DateTimeOffset Start()
    {
        var day = server.Clock.GetUtcNow().AddDays(1);
        return day.AddTicks(-(day.UtcTicks % TimeSpan.TicksPerMinute));
    }

    private Task<Guid> PublishAsync(Guid type, Guid? zone, DateTimeOffset? start = null) => server.AddPublishedAsync(RuleForm(type, zone, start ?? Start()));

    private Task<string> PublishAsync(Guid draft) =>
        server.RefusalAsync<IFareRules>(rules => rules.PublishAsync(Actor.System, draft, "A-1", 1, Cancellation));

    private Task ChangeAsync(Guid zone, IReadOnlyList<GeoPoint> corners, long version) => server.CallAsync<IZones>(zones =>
        zones.ChangeAsync(Actor.System, zone, ZoneForm(corners, "الشرق", "East"), version, Cancellation));

    /// <summary>A new border, with a new name when it has none of its own.</summary>
    private Task<string> MoveAsync(Guid zone, IReadOnlyList<GeoPoint> corners, long version, string? name = null) =>
        server.RefusalAsync<IZones>(zones => zones.ChangeAsync(Actor.System, zone, ZoneForm(corners, name), version, Cancellation));

    private Task<string> SwitchAsync(Guid zone, bool isActive, long version) =>
        server.RefusalAsync<IZones>(zones => zones.SwitchAsync(Actor.System, zone, isActive, version, Cancellation));

    private Task<ZoneView> ZoneAsync(Guid id) => server.CallAsync<IZones, ZoneView>(zones => zones.GetAsync(Actor.System, id, Cancellation));

    private Task<string> RemoveTypeAsync(Guid id) => server.RefusalAsync<IServiceTypes>(types => types.RemoveAsync(Actor.System, id, 1, Cancellation));

    private Task<string> RemoveZoneAsync(Guid id) => server.RefusalAsync<IZones>(zones => zones.RemoveAsync(Actor.System, id, 1, Cancellation));
}
