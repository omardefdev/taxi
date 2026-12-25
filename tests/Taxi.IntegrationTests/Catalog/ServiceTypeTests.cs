using Taxi.IntegrationTests.Staff;
using Taxi.Shared.Catalog;
using Taxi.Shared.Errors;
using Taxi.Shared.Primitives;
using Taxi.Shared.Staff;

namespace Taxi.IntegrationTests.Catalog;

/// <summary>AC-14-f, and AC-14-l for a service type. Every test begins with an empty table.</summary>
public sealed class ServiceTypeTests(StaffServer server) : IClassFixture<StaffServer>, IAsyncLifetime
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await server.ExecuteAsync("DELETE FROM catalog.service_types");

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Each_change_is_stored_and_has_an_entry_with_the_changed_fields_alone()
    {
        var sara = CatalogCalls.StaffWith(Permissions.Catalog.ServiceTypeManage);
        var id = await server.CallAsync<IServiceTypes, Guid>(types => types.AddAsync(
            sara, CatalogCalls.TypeForm("  عائلية \u200F كبيرة ", " Family\tXL ", 6, 20, DispatchMode.Sequential), Cancellation));

        var added = await server.TypeAsync(id);
        Assert.Equal(
            (new("عائلية كبيرة", "Family XL"), 6, 20, DispatchMode.Sequential, true, 0, false, 1L),
            (added.Names, added.Capacity, added.Order, added.Mode, added.IsActive, added.Vehicles, added.HasFareRule, added.RowVersion));

        await ChangeAsync(sara, id, 1, CatalogCalls.TypeForm("عائلية كبيرة", "Family", 7, 20, DispatchMode.Manual));
        // The same again is no change, and it keeps the version.
        await ChangeAsync(sara, id, 2, CatalogCalls.TypeForm("عائلية كبيرة", " Family", 7, 20, DispatchMode.Manual));
        await server.CallAsync<IServiceTypes>(types => types.SwitchAsync(sara, id, isActive: false, 2, Cancellation));
        await server.CallAsync<IServiceTypes>(types => types.SwitchAsync(sara, id, isActive: false, 3, Cancellation));
        var changed = await server.TypeAsync(id);
        Assert.Equal((new("عائلية كبيرة", "Family"), 7, false, 3L), (changed.Names, changed.Capacity, changed.IsActive, changed.RowVersion));

        await server.CallAsync<IServiceTypes>(types => types.RemoveAsync(sara, id, 3, Cancellation));
        Assert.Equal("common.not_found", await server.RefusalAsync<IServiceTypes>(types => types.GetAsync(sara, id, Cancellation)));
        Assert.Equal(
            [
                "catalog.service_type.added name_arabic=>عائلية كبيرة name_english=>Family XL capacity=>6 order=>20 dispatch_mode=>Sequential active=>true",
                "catalog.service_type.changed active=true>false",
                "catalog.service_type.changed name_english=Family XL>Family capacity=6>7 dispatch_mode=Sequential>Manual",
                "catalog.service_type.removed name_arabic=عائلية كبيرة> name_english=Family> capacity=7> order=20> dispatch_mode=Manual> active=false>",
            ],
            await server.EntriesAsync(id));
    }

    [Fact]
    public async Task A_stale_save_changes_nothing()
    {
        var id = await server.AddAsync(CatalogCalls.TypeForm("سريع", "Fast"));
        await ChangeAsync(Actor.System, id, 1, CatalogCalls.TypeForm("سريع", "Faster"));

        string[] refusals =
        [
            await server.RefusalAsync<IServiceTypes>(types => types.ChangeAsync(Actor.System, id, CatalogCalls.TypeForm(), 1, Cancellation)),
            await server.RefusalAsync<IServiceTypes>(types => types.SwitchAsync(Actor.System, id, isActive: false, 1, Cancellation)),
            await server.RefusalAsync<IServiceTypes>(types => types.RemoveAsync(Actor.System, id, 1, Cancellation)),
            // Not even one that would change nothing: the sender has not seen the newer values.
            await server.RefusalAsync<IServiceTypes>(types => types.ChangeAsync(Actor.System, id, CatalogCalls.TypeForm("سريع", "Faster"), 1, Cancellation)),
        ];

        Assert.All(refusals, refusal => Assert.Equal("common.version_conflict", refusal));
        var stored = await server.TypeAsync(id);
        Assert.Equal(("Faster", true, 2L), (stored.Names.English, stored.IsActive, stored.RowVersion));
        Assert.Equal("common.not_found", await server.RefusalAsync<IServiceTypes>(
            types => types.ChangeAsync(Actor.System, Guid.NewGuid(), CatalogCalls.TypeForm(), 1, Cancellation)));
    }

    [Fact]
    public async Task Each_limit_holds_at_both_of_its_ends()
    {
        string longest = new('س', 60), english = new('s', 60);
        await server.AddAsync(CatalogCalls.TypeForm("س", "s", 1, 1));
        await server.AddAsync(CatalogCalls.TypeForm(longest, english, 60, 999));

        Assert.Equal(
            "capacity: out_of_range, nameArabic: out_of_range, nameEnglish: out_of_range, order: out_of_range",
            await AddAsync(CatalogCalls.TypeForm(longest + "س", english + "s", 0, 0)));
        Assert.Equal("capacity: out_of_range, order: out_of_range", await AddAsync(CatalogCalls.TypeForm(capacity: 61, order: 1000)));
        Assert.Equal(
            "capacity: required, mode: required, nameArabic: required, nameEnglish: required, order: required",
            await AddAsync(CatalogCalls.TypeForm(" ", "\u200E", null, null, null)));
        Assert.Equal("mode: unknown_value", await AddAsync(CatalogCalls.TypeForm(mode: (DispatchMode)3)));
        Assert.Equal("nameArabic: malformed", await AddAsync(CatalogCalls.TypeForm("سريع\0")));
        Assert.Equal([2L], await server.QueryAsync<long>("SELECT count(*) FROM catalog.service_types"));
    }

    [Fact]
    public async Task A_name_stands_once_in_each_language()
    {
        var id = await server.AddAsync(CatalogCalls.TypeForm("العائليّة ٢", "Family 2"));
        var other = await server.AddAsync(CatalogCalls.TypeForm("Family 2", "العائلية 2"));

        Assert.Equal("catalog.name_taken", await AddAsync(CatalogCalls.TypeForm("العائليه 2")));
        Assert.Equal("catalog.name_taken", await AddAsync(CatalogCalls.TypeForm(null, " FAMILY  ٢")));
        Assert.Equal("catalog.name_taken", await server.RefusalAsync<IServiceTypes>(
            types => types.ChangeAsync(Actor.System, other, CatalogCalls.TypeForm("سريع", "family 2"), 1, Cancellation)));
        Assert.Equal("", await AddAsync(CatalogCalls.TypeForm("العائلية 2+", "Family 2+")));
        // Its own name is in nobody's way, and a deleted type frees its name.
        await ChangeAsync(Actor.System, id, 1, CatalogCalls.TypeForm("العائلية 2", "FAMILY 2"));
        await server.CallAsync<IServiceTypes>(types => types.RemoveAsync(Actor.System, id, 2, Cancellation));
        await server.AddAsync(CatalogCalls.TypeForm("العائلية 2", "Family 2"));
    }

    [Fact]
    public async Task The_list_has_its_order_its_filters_and_its_pages()
    {
        var third = await server.AddAsync(CatalogCalls.TypeForm("ثالث", "Third 50%", order: 30));
        server.Clock.Advance(TimeSpan.FromSeconds(1));
        var first = await server.AddAsync(CatalogCalls.TypeForm("أوّل", "First", order: 5));
        server.Clock.Advance(TimeSpan.FromSeconds(1));
        // The same place as the third one, and younger.
        var fourth = await server.AddAsync(CatalogCalls.TypeForm("رابع", "Fourth", order: 30, isActive: false));

        Assert.Equal([first, third, fourth], await ListAsync(new()));
        Assert.Equal([first, third], await ListAsync(new(IsActive: true)));
        Assert.Equal([fourth], await ListAsync(new(IsActive: false)));
        Assert.Equal([first], await ListAsync(new("  اول ")));
        Assert.Equal([third], await ListAsync(new("HIRD")));
        // A sign that a pattern would read is itself.
        Assert.Equal([third], await ListAsync(new("٥٠%")));
        Assert.Equal([third], await ListAsync(new("%")));
        Assert.Empty(await ListAsync(new("_")));
        Assert.Empty(await ListAsync(new("\\")));
        Assert.Empty(await ListAsync(new("%", IsActive: false)));

        var page = await server.CallAsync<IServiceTypes, ListPage<ServiceTypeView>>(
            types => types.ListAsync(Actor.System, new(), new(2, 2), Cancellation));
        Assert.Equal((fourth, 3, 2, 2, true), (Assert.Single(page.Rows).Id, page.Matching, page.Number, page.Pages, page.HasRecords));
        Assert.Equal([first, third], (await server.CallAsync<IServiceTypes, IReadOnlyList<ServiceTypeInfo>>(
            types => types.ListActiveAsync(Cancellation))).Select(type => type.Id));
        Assert.Equal([first, third, fourth], (await server.CallAsync<IServiceTypes, IReadOnlyList<RecordChoice>>(
            types => types.ListChoicesAsync(Actor.System, Cancellation))).Select(type => type.Id));
    }

    [Fact]
    public async Task Another_module_gets_one_type_with_what_a_trip_copies()
    {
        var id = await server.AddAsync(CatalogCalls.TypeForm("مدير", "Business", 3, mode: DispatchMode.Manual, isActive: false));

        Assert.Equal(
            new(id, new("مدير", "Business"), 3, DispatchMode.Manual, IsActive: false),
            await server.CallAsync<IServiceTypes, ServiceTypeInfo?>(types => types.FindAsync(id, Cancellation)));
        Assert.Null(await server.CallAsync<IServiceTypes, ServiceTypeInfo?>(types => types.FindAsync(Guid.NewGuid(), Cancellation)));
    }

    [Fact]
    public async Task Nobody_without_a_permission_sees_or_changes_a_type()
    {
        var id = await server.AddAsync(CatalogCalls.TypeForm());
        var blind = CatalogCalls.Without(Permissions.Catalog.ServiceTypeView, Permissions.Catalog.ServiceTypeManage, Permissions.Catalog.VehicleManage);
        var viewer = CatalogCalls.Without(Permissions.Catalog.ServiceTypeManage);

        Assert.All(
            [
                await server.RefusalAsync<IServiceTypes>(types => types.ListAsync(blind, new(), CatalogCalls.All, Cancellation)),
                await server.RefusalAsync<IServiceTypes>(types => types.ListChoicesAsync(blind, Cancellation)),
                await server.RefusalAsync<IServiceTypes>(types => types.GetAsync(blind, id, Cancellation)),
                await server.RefusalAsync<IServiceTypes>(types => types.AddAsync(viewer, CatalogCalls.TypeForm(), Cancellation)),
                await server.RefusalAsync<IServiceTypes>(types => types.ChangeAsync(viewer, id, CatalogCalls.TypeForm(), 1, Cancellation)),
                await server.RefusalAsync<IServiceTypes>(types => types.SwitchAsync(viewer, id, isActive: false, 1, Cancellation)),
                await server.RefusalAsync<IServiceTypes>(types => types.RemoveAsync(viewer, id, 1, Cancellation)),
            ],
            refusal => Assert.Equal("common.permission_denied", refusal));
        Assert.All(
            (Actor[])[viewer, CatalogCalls.StaffWith(Permissions.Catalog.ServiceTypeManage), CatalogCalls.StaffWith(Permissions.Catalog.ServiceTypeView)],
            actor => Assert.Equal("", server.RefusalAsync<IServiceTypes>(types => types.GetAsync(actor, id, Cancellation)).GetAwaiter().GetResult()));
        Assert.Equal("", await server.RefusalAsync<IServiceTypes>(
            types => types.ListChoicesAsync(CatalogCalls.StaffWith(Permissions.Catalog.VehicleManage), Cancellation)));
    }

    [Fact]
    public async Task A_refused_change_is_not_saved_by_the_next_one()
    {
        var id = await server.AddAsync(CatalogCalls.TypeForm("أول", "One"));
        await server.AddAsync(CatalogCalls.TypeForm("ثان", "Two"));

        // One scope, as a page has it: a refusal, a look, and another change.
        await server.CallAsync<IServiceTypes>(async types =>
        {
            await Assert.ThrowsAsync<AppException>(
                () => types.ChangeAsync(Actor.System, id, CatalogCalls.TypeForm("جديد", "Two", 9), 1, Cancellation));
            Assert.Equal(("أول", 4), (await types.GetAsync(Actor.System, id, Cancellation)) is var seen ? (seen.Names.Arabic, seen.Capacity) : default);
            await types.SwitchAsync(Actor.System, id, isActive: false, 1, Cancellation);
        });

        var stored = await server.TypeAsync(id);
        Assert.Equal(("أول", 4, false, 2L), (stored.Names.Arabic, stored.Capacity, stored.IsActive, stored.RowVersion));
        Assert.Equal(2, (await server.EntriesAsync(id)).Count);
    }

    private Task ChangeAsync(Actor actor, Guid id, long rowVersion, ServiceTypeForm form) =>
        server.CallAsync<IServiceTypes>(types => types.ChangeAsync(actor, id, form, rowVersion, Cancellation));

    private Task<string> AddAsync(ServiceTypeForm form) => server.RefusalAsync<IServiceTypes>(types => types.AddAsync(Actor.System, form, Cancellation));

    private async Task<IEnumerable<Guid>> ListAsync(RecordFilter filter) =>
        (await server.CallAsync<IServiceTypes, ListPage<ServiceTypeView>>(
            types => types.ListAsync(Actor.System, filter, CatalogCalls.All, Cancellation))).Rows.Select(type => type.Id);
}
