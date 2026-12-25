using Taxi.IntegrationTests.Staff;
using Taxi.Modules.Catalog.Application;
using Taxi.Shared.Catalog;
using Taxi.Shared.Errors;
using Taxi.Shared.Primitives;
using Taxi.Shared.Staff;
using static Taxi.IntegrationTests.Catalog.CatalogCalls;

namespace Taxi.IntegrationTests.Catalog;

/// <summary>AC-15-e and AC-15-r: the versions of the fare rules, their states and their entries. The amounts are invented.</summary>
public sealed class FareRuleTests(StaffServer server) : IClassFixture<StaffServer>
{
    private static readonly TimeSpan Second = TimeSpan.FromSeconds(1);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    /// <summary>The first whole minute that is at least a day away.</summary>
    private DateTimeOffset Tomorrow
    {
        get
        {
            var day = server.Clock.GetUtcNow().AddDays(1);
            return day.AddTicks(-(day.UtcTicks % TimeSpan.TicksPerMinute));
        }
    }

    [Fact]
    public async Task A_draft_keeps_what_its_form_says_and_gets_the_currency_of_the_setting()
    {
        var (type, zone) = (await server.AddAsync(TypeForm("اقتصادي أ", "Economy A")), await server.AddAsync(ZoneForm(Square(33, 36), "المدينة", "City")));
        var id = await server.AddAsync(RuleForm(type, zone, Tomorrow, "  A  7\u200f ", 2.5m, 1.25m, 0.05m, 0, 0.01m));

        var draft = await server.RuleAsync(id);
        Assert.Equal(
            (type, new("اقتصادي أ", "Economy A"), (Guid?)zone, new("المدينة", "City"), (DateTimeOffset?)Tomorrow, "A 7"),
            (draft.ServiceTypeId, draft.ServiceType, draft.ZoneId, draft.Zone, draft.EffectiveFrom, draft.ApprovalReference));
        Assert.Equal(
            new() { FlagFall = 2.5m, PerKilometre = 1.25m, PerMinute = 0.05m, MinimumFare = 0, Rounding = 0.01m, Currency = "SYP" }, draft.Prices);
        Assert.Equal(
            (FareRuleState.Draft, FareRuleStanding.Draft, null, null, null, null, null, 1L),
            (draft.State, draft.Standing, draft.Number, draft.PublishedAt, draft.WithdrawnAt, draft.WithdrawalReason, draft.EffectiveUntil, draft.RowVersion));

        await server.ChangeSettingAsync(CatalogSettings.FareCurrency, "USD");
        var dollars = await server.AddAsync(RuleForm(type));
        await server.ChangeSettingAsync(CatalogSettings.FareCurrency, "SYP");
        await server.CallAsync<IFareRules>(rules => rules.ChangeAsync(Actor.System, dollars, RuleForm(type, flagFall: 7), 1, Cancellation));
        // A version keeps its currency, also through a change.
        var changed = await server.RuleAsync(dollars);
        Assert.Equal((7, "USD", null, null), (changed.Prices.FlagFall, changed.Prices.Currency, changed.EffectiveFrom, changed.ApprovalReference));
    }

    [Fact]
    public async Task Each_limit_holds_at_both_of_its_ends()
    {
        var type = await server.AddAsync(TypeForm());
        const decimal Most = 100_000_000;

        Assert.Equal("", await AddAsync(RuleForm(type, null, null, null, 0, 0, 0, 0, 0.01m)));
        Assert.Equal("", await AddAsync(RuleForm(type, null, null, new('أ', 100), Most, Most, Most, Most, 1_000_000)));
        Assert.Equal(
            "approvalReference: out_of_range, flagFall: out_of_range, minimumFare: out_of_range, perKilometre: out_of_range, perMinute: out_of_range, rounding: out_of_range",
            await AddAsync(RuleForm(type, null, null, new('أ', 101), -0.01m, -0.01m, -0.01m, -0.01m, 0)));
        Assert.Equal(
            "flagFall: out_of_range, minimumFare: out_of_range, perKilometre: out_of_range, perMinute: out_of_range, rounding: out_of_range",
            await AddAsync(RuleForm(type, null, null, null, Most + 0.01m, Most + 0.01m, Most + 0.01m, Most + 0.01m, 1_000_000.01m)));
        Assert.Equal("flagFall: malformed, rounding: malformed", await AddAsync(RuleForm(type, flagFall: 1.005m, rounding: 0.015m)));
        Assert.Equal("rounding: out_of_range", await AddAsync(RuleForm(type, rounding: 0.009m)));
        Assert.Equal(
            "flagFall: required, minimumFare: required, perKilometre: required, perMinute: required, rounding: required, serviceType: required",
            await AddAsync(new()));
        Assert.Equal("effectiveFrom: malformed", await AddAsync(RuleForm(type, start: Tomorrow + Second)));
        Assert.Equal("approvalReference: malformed", await AddAsync(RuleForm(type, reference: "A\0")));
        Assert.Equal("serviceType: unknown_value, zone: unknown_value", await AddAsync(RuleForm(Guid.NewGuid(), Guid.NewGuid())));
    }

    [Fact]
    public async Task Every_step_has_its_entry_with_its_person_and_a_save_without_a_change_has_none()
    {
        var (accountant, administrator) = (StaffWith(Permissions.Catalog.FareRuleManage), StaffWith(Permissions.Catalog.FareRulePublish));
        var (type, zone) = (await server.AddAsync(TypeForm("عائلي ب", "Family B")), await server.AddAsync(ZoneForm(Square(35, 36), "الساحل")));
        var id = await server.CallAsync<IFareRules, Guid>(rules => rules.AddAsync(accountant, RuleForm(type, zone), Cancellation));
        await server.CallAsync<IFareRules>(rules => rules.ChangeAsync(accountant, id, RuleForm(type, zone), 1, Cancellation));
        await server.CallAsync<IFareRules>(rules => rules.ChangeAsync(accountant, id, RuleForm(type, null, Tomorrow, "A-7", perMinute: 5.5m), 1, Cancellation));
        await server.CallAsync<IFareRules>(rules => rules.PublishAsync(administrator, id, " A-8 ", 2, Cancellation));
        await server.CallAsync<IFareRules>(rules => rules.WithdrawAsync(administrator, id, " خطأ في  السعر ", 3, Cancellation));
        var draft = await server.CallAsync<IFareRules, Guid>(rules => rules.AddAsync(accountant, RuleForm(type), Cancellation));
        await server.CallAsync<IFareRules>(rules => rules.RemoveAsync(accountant, draft, 1, Cancellation));

        const string Amounts = "flag_fall={0}100.00 SYP{1} price_per_kilometre={0}20.00 SYP{1} price_per_minute={0}5.00 SYP{1} minimum_fare={0}150.00 SYP{1} rounding={0}10.00 SYP{1}";
        var start = FormattableString.Invariant($"{Tomorrow.UtcDateTime:yyyy-MM-dd}T{Tomorrow.UtcDateTime:HH:mm}Z");
        Assert.Equal(
            [
                "catalog.fare_rule.added service_type=>عائلي ب zone=>الساحل " + Amounts.Replace("{0}", ">", StringComparison.Ordinal).Replace("{1}", "", StringComparison.Ordinal),
                $"catalog.fare_rule.changed zone=الساحل> price_per_minute=5.00 SYP>5.50 SYP effective_from=>{start} approval_reference=>A-7",
                $"catalog.fare_rule.published number=>1 effective_from={start}>{start} approval_reference=A-7>A-8",
                "catalog.fare_rule.withdrawn reason=>خطأ في السعر",
            ],
            await server.EntriesAsync(id));
        Assert.Equal(
            "catalog.fare_rule.removed service_type=عائلي ب> " + Amounts.Replace("{0}", "", StringComparison.Ordinal).Replace("{1}", ">", StringComparison.Ordinal),
            (await server.EntriesAsync(draft))[^1]);
        // The preparation and the publication stand apart, each with its person (C-08 BR-6).
        Assert.Equal(
            [$"added {accountant.AccountId}", $"changed {accountant.AccountId}", $"published {administrator.AccountId}", $"withdrawn {administrator.AccountId}"],
            await server.QueryAsync<string>(
                $"""
                SELECT split_part(body ->> 'action', '.', 3) || ' ' || (body ->> 'actorId') FROM catalog.outbox_events
                WHERE body ->> 'subjectId' = '{id}' ORDER BY 1
                """));
    }

    [Fact]
    public async Task Each_state_allows_what_its_table_says_and_nothing_else()
    {
        var type = await server.AddAsync(TypeForm());
        var draft = await server.AddAsync(RuleForm(type));
        // A version that is not there yet, one that counts, and one that was taken back.
        var planned = await server.AddPublishedAsync(RuleForm(type, null, Tomorrow));
        var withdrawn = await server.AddPublishedAsync(RuleForm(type, null, Tomorrow.AddDays(1)));
        Assert.Equal("", await WithdrawAsync(withdrawn, 2));

        // The words of a version that is fixed come before the ones of an old form (C-08/AC-4).
        await Assert.AllAsync([planned, withdrawn], async id =>
        {
            Assert.Equal("catalog.fare_rule_fixed", await ChangeAsync(id, RuleForm(type, perKilometre: 1), 1));
            Assert.Equal("catalog.fare_rule_fixed", await ChangeAsync(id, RuleForm(type, perKilometre: 1), 2));
            Assert.Equal("catalog.fare_rule_fixed", await RemoveAsync(id, 2));
            Assert.Equal("catalog.fare_rule_fixed", await PublishAsync(id, "A-9", 2));
            Assert.Equal(20, (await server.RuleAsync(id)).Prices.PerKilometre);
        });
        Assert.Equal("catalog.fare_rule_fixed", await WithdrawAsync(withdrawn, 3));
        Assert.Equal("common.not_found", await WithdrawAsync(draft, 1));

        Assert.Equal("common.version_conflict", await ChangeAsync(draft, RuleForm(type, perKilometre: 1), 7));
        Assert.Equal("common.version_conflict", await PublishAsync(draft, "A-9", 7));
        Assert.Equal("", await ChangeAsync(draft, RuleForm(type, perKilometre: 1), 1));
        Assert.Equal("", await RemoveAsync(draft, 2));
        Assert.Equal(
            ["common.not_found", "common.not_found", "common.not_found", "common.not_found"],
            [await ChangeAsync(draft, RuleForm(type), 2), await RemoveAsync(draft, 2), await PublishAsync(draft, "A-9", 2), await WithdrawAsync(draft, 2)]);
    }

    [Fact]
    public async Task A_publication_needs_an_approval_and_a_start_in_the_future()
    {
        var type = await server.AddAsync(TypeForm());
        var none = await server.AddAsync(RuleForm(type));
        var start = Tomorrow;
        var draft = await server.AddAsync(RuleForm(type, null, start, "A-1"));

        Assert.Equal("approvalReference: required, effectiveFrom: required", await PublishAsync(none, " \u200f ", 1));
        // The field of the page counts, and not what the draft has. C-08/AC-2.
        Assert.Equal("approvalReference: required", await PublishAsync(draft, "", 1));
        Assert.Equal("approvalReference: out_of_range", await PublishAsync(draft, new('A', 101), 1));
        Assert.Equal(FareRuleState.Draft, (await server.RuleAsync(draft)).State);

        // At its start a version has started, and one second before it has not.
        server.Clock.Advance(start + Second - server.Clock.GetUtcNow());
        Assert.Equal("effectiveFrom: out_of_range", await PublishAsync(draft, "A-1", 1));
        server.Clock.Advance(-Second);
        Assert.Equal("effectiveFrom: out_of_range", await PublishAsync(draft, "A-1", 1));
        server.Clock.Advance(-Second);
        Assert.Equal("", await PublishAsync(draft, "A-1", 1));

        var published = await server.RuleAsync(draft);
        Assert.Equal((FareRuleState.Published, 1, (DateTimeOffset?)(start - Second)), (published.State, published.Number, published.PublishedAt));
        Assert.Equal((FareRuleStanding.Planned, "A-1", 2L), (published.Standing, published.ApprovalReference, published.RowVersion));
    }

    [Fact]
    public async Task A_version_is_withdrawn_before_its_start_with_a_reason_and_not_after_it()
    {
        var type = await server.AddAsync(TypeForm());
        var start = Tomorrow;
        var (first, second) = (await server.AddPublishedAsync(RuleForm(type, null, start)), await server.AddPublishedAsync(RuleForm(type, null, start.AddMinutes(1))));

        Assert.Equal("reason: required", await WithdrawAsync(first, 2, "  "));
        Assert.Equal("reason: out_of_range", await WithdrawAsync(first, 2, new('س', 501)));
        Assert.Equal("common.version_conflict", await WithdrawAsync(first, 1));
        server.Clock.Advance(start - Second - server.Clock.GetUtcNow());
        Assert.Equal("", await WithdrawAsync(first, 2, new('س', 500)));
        var withdrawn = await server.RuleAsync(first);
        Assert.Equal(
            (FareRuleState.Withdrawn, FareRuleStanding.Withdrawn, (DateTimeOffset?)(start - Second), new('س', 500), 1),
            (withdrawn.State, withdrawn.Standing, withdrawn.WithdrawnAt, withdrawn.WithdrawalReason, withdrawn.Number));

        server.Clock.Advance(TimeSpan.FromMinutes(1) + Second);
        Assert.Equal("catalog.fare_rule_started", await WithdrawAsync(second, 2));
        server.Clock.Advance(Second);
        Assert.Equal("catalog.fare_rule_started", await WithdrawAsync(second, 2));
        Assert.Equal(FareRuleStanding.InForce, (await server.RuleAsync(second)).Standing);
    }

    [Fact]
    public async Task One_start_belongs_to_one_published_version_of_a_series()
    {
        var (type, other) = (await server.AddAsync(TypeForm()), await server.AddAsync(TypeForm()));
        var zone = await server.AddAsync(ZoneForm(Square(37, 36)));
        var start = Tomorrow;
        Guid[] drafts =
        [
            await server.AddAsync(RuleForm(type, null, start)), await server.AddAsync(RuleForm(type, null, start)),
            await server.AddAsync(RuleForm(type, zone, start)), await server.AddAsync(RuleForm(type, zone, start)),
            await server.AddAsync(RuleForm(other, null, start)),
        ];

        Assert.Equal(
            ["", "catalog.fare_rule_start_taken", "", "catalog.fare_rule_start_taken", ""],
            [
                await PublishAsync(drafts[0], "A-1", 1), await PublishAsync(drafts[1], "A-1", 1), await PublishAsync(drafts[2], "A-1", 1),
                await PublishAsync(drafts[3], "A-1", 1), await PublishAsync(drafts[4], "A-1", 1),
            ]);
        // A version that was withdrawn is in nobody's way, and it keeps its number.
        Assert.Equal("", await WithdrawAsync(drafts[0], 2));
        Assert.Equal("", await PublishAsync(drafts[1], "A-1", 1));
        Assert.Equal([1, 2, 1, null, 1], await Task.WhenAll(drafts.Select(async id => (await server.RuleAsync(id)).Number)));
    }

    [Fact]
    public async Task Two_publications_at_one_moment_never_get_one_number_or_one_start()
    {
        var type = await server.AddAsync(TypeForm());
        for (var round = 0; round < 15; round++)
        {
            var start = Tomorrow.AddDays(round);
            var (one, two, later) = (
                await server.AddAsync(RuleForm(type, null, start)), await server.AddAsync(RuleForm(type, null, start)), await server.AddAsync(RuleForm(type, null, start.AddHours(1))));

            var answers = await RecordUseTests.TogetherAsync(
                () => PublishAsync(one, "A-1", 1), () => PublishAsync(two, "A-1", 1), () => PublishAsync(later, "A-1", 1));

            Assert.Equal(["", "", "catalog.fare_rule_start_taken"], answers.Order(StringComparer.Ordinal));
        }

        Assert.Equal(
            Enumerable.Range(1, 30),
            await server.QueryAsync<int>($"SELECT number FROM catalog.fare_rule_versions WHERE service_type_id = '{type}' AND number IS NOT NULL ORDER BY number"));
    }

    [Fact]
    public async Task The_database_refuses_a_second_start_and_a_second_number_too()
    {
        var type = await server.AddAsync(TypeForm());
        var id = await server.AddPublishedAsync(RuleForm(type, null, Tomorrow));

        Assert.Equal(
            ["ix_fare_rule_versions_service_type_id_zone_id_effective_from", "ix_fare_rule_versions_service_type_id_zone_id_number"],
            [await CopyAsync("effective_from", "99"), await CopyAsync("effective_from + interval '1 day'", "number")]);

        async Task<string?> CopyAsync(string start, string number) => (await Assert.ThrowsAsync<Npgsql.PostgresException>(() => server.ExecuteAsync(
            $"""
            INSERT INTO catalog.fare_rule_versions (id, service_type_id, zone_id, flag_fall, per_kilometre, per_minute, minimum_fare, rounding,
                currency, effective_from, state, number, created_at, updated_at, row_version)
            SELECT gen_random_uuid(), service_type_id, zone_id, 1, 1, 1, 1, 1, currency, {start}, state, {number}, created_at, updated_at, 1
            FROM catalog.fare_rule_versions WHERE id = '{id}'
            """))).ConstraintName;
    }

    [Fact]
    public async Task The_list_shows_the_newest_first_and_each_filter_shows_its_part()
    {
        var (type, other) = (await server.AddAsync(TypeForm("نوع ج", "Kind C")), await server.AddAsync(TypeForm()));
        var zone = await server.AddAsync(ZoneForm(Square(33, 38)));
        var start = Tomorrow;
        var versions = new Dictionary<FareRuleStanding, Guid>
        {
            [FareRuleStanding.Ended] = await server.AddPublishedAsync(RuleForm(type, null, start)),
        };
        await LaterAsync(FareRuleStanding.InForce, server.AddPublishedAsync, RuleForm(type, null, start.AddDays(1)));
        await LaterAsync(FareRuleStanding.Planned, server.AddPublishedAsync, RuleForm(type, null, start.AddDays(9)));
        await LaterAsync(FareRuleStanding.Withdrawn, server.AddPublishedAsync, RuleForm(type, null, start.AddDays(5)));
        await LaterAsync(FareRuleStanding.Draft, server.AddAsync, RuleForm(type));
        Assert.Equal("", await WithdrawAsync(versions[FareRuleStanding.Withdrawn], 2));
        server.Clock.Advance(TimeSpan.FromSeconds(1));
        var inZone = await server.AddAsync(RuleForm(type, zone));
        await server.AddAsync(RuleForm(other));
        server.Clock.Advance(start.AddDays(2) - server.Clock.GetUtcNow());

        Assert.Equal([inZone, .. versions.Values.Reverse()], Ids(await ListAsync(new(type))));
        Assert.Equal([inZone], Ids(await ListAsync(new(type, new(zone)))));
        Assert.Equal([.. versions.Values.Reverse()], Ids(await ListAsync(new(type, new(null)))));
        foreach (var (standing, id) in versions)
        {
            var row = Assert.Single((await ListAsync(new(type, new(null), standing))).Rows);
            // The database and the record say the same word.
            Assert.Equal((id, standing, new("نوع ج", "Kind C"), null), (row.Id, row.Standing, row.ServiceType, row.Zone));
        }

        Assert.Equal(start.AddDays(1), (await server.RuleAsync(versions[FareRuleStanding.Ended])).EffectiveUntil);
        Assert.Equal(start.AddDays(9), (await server.RuleAsync(versions[FareRuleStanding.InForce])).EffectiveUntil);
        await Assert.AllAsync([FareRuleStanding.Planned, FareRuleStanding.Withdrawn, FareRuleStanding.Draft], async standing =>
            Assert.Null((await server.RuleAsync(versions[standing])).EffectiveUntil));
        Assert.Empty((await ListAsync(new(Guid.NewGuid()))).Rows);
        var second = await server.CallAsync<IFareRules, ListPage<FareRuleView>>(rules => rules.ListAsync(Actor.System, new(type), new(2, 4), Cancellation));
        Assert.Equal((2, 6, 2, 2), (second.Rows.Count, second.Matching, second.Number, second.Pages));

        async Task LaterAsync(FareRuleStanding standing, Func<FareRuleForm, Task<Guid>> add, FareRuleForm form)
        {
            server.Clock.Advance(TimeSpan.FromSeconds(1));
            versions[standing] = await add(form);
        }

        static IEnumerable<Guid> Ids(ListPage<FareRuleView> page) => page.Rows.Select(row => row.Id);
    }

    [Fact]
    public async Task The_sample_trips_stand_beside_those_of_the_version_that_would_end()
    {
        var type = await server.AddAsync(TypeForm());
        var start = Tomorrow;
        var draft = await server.AddAsync(RuleForm(type, perKilometre: 30));

        Assert.Equal(
            new(null, [new(2_000, 360, Pounds(190), null), new(7_000, 1_080, Pounds(400), null), new(20_000, 2_400, Pounds(900), null)]),
            await CompareAsync(draft));

        await server.AddPublishedAsync(RuleForm(type, null, start));
        await server.AddPublishedAsync(RuleForm(type, null, start.AddDays(2), flagFall: 0));
        // Nothing is in force yet, and at a start of its own the first one will be.
        Assert.Null((await CompareAsync(draft)).FollowsNumber);
        await server.CallAsync<IFareRules>(rules => rules.ChangeAsync(Actor.System, draft, RuleForm(type, null, start.AddDays(1), perKilometre: 30), 1, Cancellation));
        Assert.Equal(
            new(1, [new(2_000, 360, Pounds(190), Pounds(170)), new(7_000, 1_080, Pounds(400), Pounds(330)), new(20_000, 2_400, Pounds(900), Pounds(700))]),
            await CompareAsync(draft));
        await server.CallAsync<IFareRules>(rules => rules.ChangeAsync(Actor.System, draft, RuleForm(type, null, start.AddDays(3), perKilometre: 30), 2, Cancellation));
        Assert.Equal((2, Pounds(150)), ((await CompareAsync(draft)).FollowsNumber, (await CompareAsync(draft)).Trips[0].OtherFare));

        async Task<Comparison> CompareAsync(Guid id)
        {
            var found = await server.CallAsync<IFareRules, FareComparison>(rules => rules.CompareAsync(Actor.System, id, Cancellation));
            return new(found.FollowsNumber, [.. found.Trips]);
        }

        static Money Pounds(decimal amount) => new(amount, "SYP");
    }

    [Fact]
    public async Task Every_call_asks_for_its_permission()
    {
        var type = await server.AddAsync(TypeForm());
        var id = await server.AddAsync(RuleForm(type));
        var (manage, publish) = (Without(Permissions.Catalog.FareRuleManage), Without(Permissions.Catalog.FareRulePublish));
        var blind = Without(Permissions.Catalog.ServiceTypeView, Permissions.Catalog.FareRuleManage, Permissions.Catalog.FareRulePublish);

        Assert.All(
            (string[])
            [
                await CallAsync(rules => rules.AddAsync(manage, RuleForm(type), Cancellation)),
                await CallAsync(rules => rules.ChangeAsync(manage, id, RuleForm(type), 1, Cancellation)),
                await CallAsync(rules => rules.RemoveAsync(manage, id, 1, Cancellation)),
                await CallAsync(rules => rules.PublishAsync(publish, id, "A-1", 1, Cancellation)),
                await CallAsync(rules => rules.WithdrawAsync(publish, id, "A-1", 1, Cancellation)),
                await CallAsync(rules => rules.ListAsync(blind, new(), All, Cancellation)),
                await CallAsync(rules => rules.GetAsync(blind, id, Cancellation)),
                await CallAsync(rules => rules.GetOfferAsync(blind, Cancellation)),
                await CallAsync(rules => rules.CompareAsync(blind, id, Cancellation)),
            ],
            refusal => Assert.Equal("common.permission_denied", refusal));
        foreach (var seer in (string[])[Permissions.Catalog.ServiceTypeView, Permissions.Catalog.FareRuleManage, Permissions.Catalog.FareRulePublish])
        {
            Assert.Equal("", await CallAsync(rules => rules.GetAsync(StaffWith(seer), id, Cancellation)));
        }

        Assert.Equal((FareRuleState.Draft, 1L), ((await server.RuleAsync(id)).State, (await server.RuleAsync(id)).RowVersion));
    }

    [Fact]
    public async Task The_offer_has_every_type_every_zone_and_the_two_settings()
    {
        var type = await server.AddAsync(TypeForm("نوع د", "Kind D", isActive: false));
        var zone = await server.AddAsync(ZoneForm(Square(35, 38), "منطقة د", isActive: false));
        await server.ChangeSettingAsync(CatalogSettings.FareRounding, "50");

        var offer = await server.CallAsync<IFareRules, FareRuleOffer>(rules => rules.GetOfferAsync(Actor.System, Cancellation));

        Assert.Equal((new RecordNames("نوع د", "Kind D"), false), (offer.ServiceTypes.Single(row => row.Id == type).Names, offer.ServiceTypes.Single(row => row.Id == type).IsActive));
        Assert.Equal(new("منطقة د", null), offer.Zones.Single(row => row.Id == zone).Names);
        Assert.Equal(("SYP", 50), (offer.Currency, offer.Rounding));
    }

    /// <summary>A comparison whose trips are compared one by one.</summary>
    private sealed record Comparison(int? FollowsNumber, SampleTrip[] Trips)
    {
        public bool Equals(Comparison? other) => other is not null && FollowsNumber == other.FollowsNumber && Trips.SequenceEqual(other.Trips);

        public override int GetHashCode() => HashCode.Combine(FollowsNumber, Trips.Length);
    }

    /// <summary>A square with a side of a tenth of a degree.</summary>
    internal static GeoPoint[] Square(double south, double west) =>
        [new(south, west), new(south, west + 0.1), new(south + 0.1, west + 0.1), new(south + 0.1, west)];

    private Task<ListPage<FareRuleView>> ListAsync(FareRuleFilter filter) =>
        server.CallAsync<IFareRules, ListPage<FareRuleView>>(rules => rules.ListAsync(Actor.System, filter, All, Cancellation));

    private Task<string> CallAsync(Func<IFareRules, Task> call) => server.RefusalAsync(call);

    private Task<string> AddAsync(FareRuleForm form) => CallAsync(rules => rules.AddAsync(Actor.System, form, Cancellation));

    private Task<string> ChangeAsync(Guid id, FareRuleForm form, long version) => CallAsync(rules => rules.ChangeAsync(Actor.System, id, form, version, Cancellation));

    private Task<string> RemoveAsync(Guid id, long version) => CallAsync(rules => rules.RemoveAsync(Actor.System, id, version, Cancellation));

    private Task<string> PublishAsync(Guid id, string? reference, long version) =>
        CallAsync(rules => rules.PublishAsync(Actor.System, id, reference, version, Cancellation));

    private Task<string> WithdrawAsync(Guid id, long version, string? reason = "خطأ") =>
        CallAsync(rules => rules.WithdrawAsync(Actor.System, id, reason, version, Cancellation));
}
