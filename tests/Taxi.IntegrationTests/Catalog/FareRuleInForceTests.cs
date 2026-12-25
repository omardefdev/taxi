using Taxi.IntegrationTests.Staff;
using Taxi.Modules.Catalog.Application.Fares;
using Taxi.Shared.Catalog;
using Taxi.Shared.Primitives;
using Taxi.Shared.Staff;
using static Taxi.IntegrationTests.Catalog.CatalogCalls;
using static Taxi.IntegrationTests.Catalog.FareRuleTests;

namespace Taxi.IntegrationTests.Catalog;

/// <summary>AC-15-f and AC-15-m: which version counts at a moment and at a place, and what the price page may show.</summary>
public sealed class FareRuleInForceTests(StaffServer server) : IClassFixture<StaffServer>, IAsyncLifetime
{
    private static readonly GeoPoint InA = new(33.05, 36.02);
    private static readonly GeoPoint InBoth = new(33.05, 36.07);
    private static readonly GeoPoint InNone = new(33.5, 36.5);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        await server.ExecuteAsync("DELETE FROM catalog.fare_rule_versions");
        await server.ExecuteAsync("DELETE FROM catalog.zones");
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task The_version_with_the_latest_start_that_has_come_is_in_force()
    {
        var type = await server.AddAsync(TypeForm());
        var (january, march) = (new DateOnly(2028, 1, 1), new DateOnly(2028, 3, 1));
        await MoveAsync(new(2027, 12, 1), default);
        var first = await server.AddPublishedAsync(RuleForm(type, null, DamascusTime.MomentOf(january, default)));
        var second = await server.AddPublishedAsync(RuleForm(type, null, DamascusTime.MomentOf(march, default)));
        // Neither a draft nor a version that was taken back ever counts.
        await server.AddAsync(RuleForm(type, null, DamascusTime.MomentOf(new(2028, 2, 1), default)));

        await MoveAsync(new(2027, 12, 31), new(23, 59));
        Assert.Equal((null, false), (await AtAsync(type, InNone), await HasPriceAsync(type)));
        await MoveAsync(january, default);
        Assert.Equal((first, true), (await AtAsync(type, InNone), await HasPriceAsync(type)));
        await MoveAsync(new(2028, 2, 15), default);
        Assert.Equal(first, await AtAsync(type, InNone));
        await MoveAsync(new(2028, 2, 29), new(23, 59));
        Assert.Equal(first, await AtAsync(type, InNone));
        await MoveAsync(march, default);
        Assert.Equal(second, await AtAsync(type, InNone));

        // The third row: the second version was withdrawn in February.
        await MoveAsync(new(2028, 2, 20), default);
        await server.CallAsync<IFareRules>(rules => rules.WithdrawAsync(Actor.System, second, "خطأ", 2, Cancellation));
        await MoveAsync(new(2028, 3, 15), default);
        Assert.Equal((first, true), (await AtAsync(type, InNone), await HasPriceAsync(type)));
    }

    [Fact]
    public async Task A_type_whose_only_version_starts_tomorrow_has_no_price_today()
    {
        var (type, other) = (await server.AddAsync(TypeForm()), await server.AddAsync(TypeForm()));
        await MoveAsync(new(2028, 5, 1), new(12, 0));
        await server.AddPublishedAsync(RuleForm(type, null, DamascusTime.MomentOf(new(2028, 5, 2), default)));

        Assert.False((await server.TypeAsync(type)).HasFareRule);
        Assert.Empty(await AtAsync(InNone));

        await MoveAsync(new(2028, 5, 2), default);
        Assert.Equal((true, false), ((await server.TypeAsync(type)).HasFareRule, (await server.TypeAsync(other)).HasFareRule));
        var list = await server.CallAsync<IServiceTypes, ListPage<ServiceTypeView>>(types => types.ListAsync(Actor.System, new(), All, Cancellation));
        Assert.Equal([type], list.Rows.Where(row => row.HasFareRule).Select(row => row.Id));
    }

    [Fact]
    public async Task The_rule_of_a_zone_comes_before_the_one_for_all_zones()
    {
        var a = await server.AddAsync(ZoneForm(Square(33, 36), "أ"));
        var b = await server.AddAsync(ZoneForm(Square(33, 36.05), "ب"));
        // One type for each row of the table of PLAN-15 section 3.4.
        var (ofA, ofAll, ofB, none) = (await server.AddAsync(TypeForm()), await server.AddAsync(TypeForm()), await server.AddAsync(TypeForm()), await server.AddAsync(TypeForm()));
        var start = DamascusTime.MomentOf(new(2028, 6, 2), default);
        await MoveAsync(new(2028, 6, 1), default);
        var (typeOfA, forAllBesideA) = (await server.AddPublishedAsync(RuleForm(ofA, a, start)), await server.AddPublishedAsync(RuleForm(ofA, null, start)));
        var onlyForAll = await server.AddPublishedAsync(RuleForm(ofAll, null, start));
        var (typeOfB, forAllBesideB) = (await server.AddPublishedAsync(RuleForm(ofB, b, start)), await server.AddPublishedAsync(RuleForm(ofB, null, start)));
        await MoveAsync(new(2028, 6, 2), default);

        Assert.Equal(Rules((ofA, typeOfA), (ofAll, onlyForAll), (ofB, forAllBesideB)), await AtAsync(InA));
        Assert.Equal(Rules((ofA, typeOfA), (ofAll, onlyForAll), (ofB, typeOfB)), await AtAsync(InBoth));
        Assert.Equal(Rules((ofA, forAllBesideA), (ofAll, onlyForAll), (ofB, forAllBesideB)), await AtAsync(InNone));
        Assert.DoesNotContain(none, (await AtAsync(InA)).Keys);

        // A zone that is switched off holds no place, and its series counts nowhere.
        await server.CallAsync<IZones>(zones => zones.SwitchAsync(Actor.System, a, isActive: false, 1, Cancellation));
        Assert.Equal(forAllBesideA, (await AtAsync(InA))[ofA]);

        static Dictionary<Guid, Guid> Rules(params (Guid Type, Guid Rule)[] rules) => rules.ToDictionary(rule => rule.Type, rule => rule.Rule);
    }

    [Fact]
    public async Task A_type_with_a_rule_of_a_zone_alone_is_not_offered_elsewhere_and_still_has_a_price()
    {
        var (type, zone) = (await server.AddAsync(TypeForm()), await server.AddAsync(ZoneForm(Square(33, 36))));
        await MoveAsync(new(2028, 7, 1), default);
        await server.AddPublishedAsync(RuleForm(type, zone, DamascusTime.MomentOf(new(2028, 7, 2), default)));
        await MoveAsync(new(2028, 7, 3), default);

        Assert.True(await HasPriceAsync(type));
        Assert.Equal([type], (await AtAsync(InA)).Keys);
        Assert.Empty(await AtAsync(InNone));
    }

    [Fact]
    public async Task A_version_that_was_published_answers_for_a_trip_also_after_its_end()
    {
        var type = await server.AddAsync(TypeForm());
        await MoveAsync(new(2028, 8, 1), default);
        var first = await server.AddPublishedAsync(RuleForm(type, null, DamascusTime.MomentOf(new(2028, 8, 2), default)));
        var second = await server.AddPublishedAsync(RuleForm(type, null, DamascusTime.MomentOf(new(2028, 8, 3), default), flagFall: 200));
        var withdrawn = await server.AddPublishedAsync(RuleForm(type, null, DamascusTime.MomentOf(new(2028, 8, 4), default)));
        await server.CallAsync<IFareRules>(rules => rules.WithdrawAsync(Actor.System, withdrawn, "خطأ", 2, Cancellation));
        var draft = await server.AddAsync(RuleForm(type));
        await MoveAsync(new(2028, 8, 5), default);

        Assert.Equal(FareRuleStanding.Ended, (await server.RuleAsync(first)).Standing);
        // The version of F-04/AC-3, with its five parts.
        Assert.Equal(
            new() { Total = Pounds(380), FlagFall = Pounds(100), Distance = Pounds(206), Time = Pounds(75), Minimum = Pounds(0), Rounding = Pounds(-1) },
            await FareAsync(first));
        Assert.Equal(Pounds(480), (await FareAsync(second))!.Total);
        Assert.Equal([null, null, null], [await FareAsync(draft), await FareAsync(withdrawn), await FareAsync(Guid.NewGuid())]);

        Task<Fare?> FareAsync(Guid id) => server.CallAsync<IFares, Fare?>(fares => fares.FindAsync(id, 10_300, 900, Cancellation));

        static Money Pounds(decimal amount) => new(amount, "SYP");
    }

    [Fact]
    public async Task The_price_page_gets_what_is_in_force_and_what_starts_later_and_nothing_else()
    {
        var (second, first) = (await server.AddAsync(TypeForm("ثان", "Second", order: 2)), await server.AddAsync(TypeForm("أول", "First", order: 1)));
        var zone = await server.AddAsync(ZoneForm(Square(33, 36), "المدينة", "City"));
        await MoveAsync(new(2028, 9, 1), default);
        await server.AddPublishedAsync(RuleForm(first, null, Day(2)));
        await server.AddPublishedAsync(RuleForm(first, null, Day(20), flagFall: 130));
        await server.AddPublishedAsync(RuleForm(first, null, Day(3), flagFall: 120));
        await server.AddPublishedAsync(RuleForm(first, zone, Day(4)));
        await server.AddPublishedAsync(RuleForm(second, null, Day(9)));
        var withdrawn = await server.AddPublishedAsync(RuleForm(second, null, Day(8)));
        await server.CallAsync<IFareRules>(rules => rules.WithdrawAsync(Actor.System, withdrawn, "خطأ", 2, Cancellation));
        await server.AddAsync(RuleForm(second, null, Day(7), "A-1"));
        await MoveAsync(new(2028, 9, 5), default);

        var page = await server.CallAsync<IFareRules, IReadOnlyList<PublishedFareRule>>(rules => rules.ListPublishedAsync(Cancellation));

        Assert.Equal(
            [
                (first, null, 3, 120m, Day(3), Day(20)),
                (first, null, 2, 130m, Day(20), null),
                (first, "City", 1, 100m, Day(4), null),
                (second, null, 1, 100m, Day(9), null),
            ],
            page.Select(row => (row.ServiceTypeId, row.Zone?.English, row.Number, row.Prices.FlagFall, row.EffectiveFrom, row.EffectiveUntil)));
        Assert.Equal(("First", (Guid?)zone), (page[0].ServiceType.English, page[2].ZoneId));

        static DateTimeOffset Day(int day) => DamascusTime.MomentOf(new(2028, 9, day), default);
    }

    /// <summary>Moves the clock to a time of Damascus, also back.</summary>
    private Task MoveAsync(DateOnly day, TimeOnly time)
    {
        server.Clock.Advance(DamascusTime.MomentOf(day, time) - server.Clock.GetUtcNow());
        return Task.CompletedTask;
    }

    private async Task<Dictionary<Guid, Guid>> AtAsync(GeoPoint place) => await server.CallAsync<IFareRulesInForce, Dictionary<Guid, Guid>>(async rules =>
        (await rules.ListAtAsync(place, server.Clock.GetUtcNow(), Cancellation)).ToDictionary(rule => rule.Key, rule => rule.Value.Id));

    private async Task<Guid?> AtAsync(Guid type, GeoPoint place) => (await AtAsync(place)).TryGetValue(type, out var rule) ? rule : null;

    private async Task<bool> HasPriceAsync(Guid type) => (await server.TypeAsync(type)).HasFareRule;
}
