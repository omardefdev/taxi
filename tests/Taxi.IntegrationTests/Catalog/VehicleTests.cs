using Taxi.IntegrationTests.Staff;
using Taxi.Shared.Catalog;
using Taxi.Shared.Primitives;
using Taxi.Shared.Staff;
using static Taxi.IntegrationTests.Catalog.CatalogCalls;

namespace Taxi.IntegrationTests.Catalog;

/// <summary>AC-14-g, and AC-14-l for a vehicle type and a vehicle. Every test begins with empty tables.</summary>
public sealed class VehicleTests(StaffServer server) : IClassFixture<StaffServer>, IAsyncLifetime
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        await server.ExecuteAsync("DELETE FROM catalog.vehicles");
        await server.ExecuteAsync("DELETE FROM catalog.vehicle_types");
        await server.ExecuteAsync("DELETE FROM catalog.service_types");
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Each_change_of_a_vehicle_type_has_its_entry()
    {
        var sara = StaffWith(Permissions.Catalog.VehicleManage);
        var id = await server.CallAsync<IVehicleTypes, Guid>(types => types.AddAsync(sara, SeatsForm(4, "سيدان", "Sedan"), Cancellation));
        await ChangeAsync(id, SeatsForm(5, "سيدان", "Saloon"), 1, sara);
        await ChangeAsync(id, SeatsForm(5, "سيدان", "Saloon"), 2, sara);

        var stored = await server.CallAsync<IVehicleTypes, VehicleTypeView>(types => types.GetAsync(sara, id, Cancellation));
        Assert.Equal((new("سيدان", "Saloon"), 5, 0, 2L), (stored.Names, stored.Seats, stored.Vehicles, stored.RowVersion));
        Assert.Equal("common.version_conflict", await server.RefusalAsync<IVehicleTypes>(types => types.RemoveAsync(sara, id, 1, Cancellation)));
        await server.CallAsync<IVehicleTypes>(types => types.RemoveAsync(sara, id, 2, Cancellation));
        Assert.Equal(
            [
                "catalog.vehicle_type.added name_arabic=>سيدان name_english=>Sedan seats=>4",
                "catalog.vehicle_type.changed name_english=Sedan>Saloon seats=4>5",
                "catalog.vehicle_type.removed name_arabic=سيدان> name_english=Saloon> seats=5>",
            ],
            await server.EntriesAsync(id));
    }

    [Fact]
    public async Task Each_limit_of_a_vehicle_type_holds_at_both_of_its_ends()
    {
        await server.AddAsync(SeatsForm(1, "س", "s"));
        await server.AddAsync(SeatsForm(60, new('س', 60), new('s', 60)));

        Assert.Equal("nameArabic: out_of_range, nameEnglish: out_of_range, seats: out_of_range", await AddAsync(SeatsForm(0, new('س', 61), new('s', 61))));
        Assert.Equal("seats: out_of_range", await AddAsync(SeatsForm(61)));
        Assert.Equal("nameArabic: required, nameEnglish: required, seats: required", await AddAsync(SeatsForm(null, "", " ")));
        Assert.Equal("catalog.name_taken", await AddAsync(SeatsForm(4, " س ")));
        Assert.Equal("catalog.name_taken", await AddAsync(SeatsForm(4, null, "S")));
    }

    [Fact]
    public async Task Each_change_of_a_vehicle_is_stored_and_has_its_entry()
    {
        var sara = StaffWith(Permissions.Catalog.VehicleManage);
        var (sedan, economy) = await TypesAsync();
        var bus = await server.AddAsync(SeatsForm(12, "حافلة", "Bus"));
        var id = await server.CallAsync<IVehicles, Guid>(vehicles => vehicles.AddAsync(
            sara, VehicleForm(sedan, economy, " دمشق  ١٢٣-۴۵۶ \u200F", VehicleColour.Silver, "  رقم ٧ "), Cancellation));

        var added = await server.VehicleAsync(id);
        Assert.Equal(("دمشق 123-456", VehicleColour.Silver, "رقم ٧", true, 1L), (added.Plate, added.Colour, added.Mark, added.IsActive, added.RowVersion));
        Assert.Equal((new(sedan, new("سيدان", "Sedan"), 4, true), new(economy, new("اقتصادي", "Economy"), 4, true)), (added.VehicleType, added.ServiceType));

        await ChangeAsync(id, VehicleForm(bus, economy, "دمشق 123-456", VehicleColour.Gold, " "), 1, sara);
        await ChangeAsync(id, VehicleForm(bus, economy, "دمشق ١٢٣-٤٥٦", VehicleColour.Gold), 2, sara);
        await server.CallAsync<IVehicles>(vehicles => vehicles.SwitchAsync(sara, id, isActive: false, 2, Cancellation));
        Assert.Equal("common.version_conflict", await server.RefusalAsync<IVehicles>(vehicles => vehicles.SwitchAsync(sara, id, isActive: true, 2, Cancellation)));
        await server.CallAsync<IVehicles>(vehicles => vehicles.RemoveAsync(sara, id, 3, Cancellation));

        Assert.Equal("common.not_found", await server.RefusalAsync<IVehicles>(vehicles => vehicles.GetAsync(sara, id, Cancellation)));
        Assert.Equal(
            [
                "catalog.vehicle.added plate=>دمشق 123-456 vehicle_type=>سيدان colour=>Silver service_type=>اقتصادي mark=>رقم ٧ active=>true",
                "catalog.vehicle.changed active=true>false",
                "catalog.vehicle.changed vehicle_type=سيدان>حافلة colour=Silver>Gold mark=رقم ٧>",
                "catalog.vehicle.removed plate=دمشق 123-456> vehicle_type=حافلة> colour=Gold> service_type=اقتصادي> active=false>",
            ],
            await server.EntriesAsync(id));
    }

    [Fact]
    public async Task Each_limit_of_a_vehicle_holds_at_both_of_its_ends()
    {
        var (sedan, economy) = await TypesAsync();
        await server.AddAsync(VehicleForm(sedan, economy, "1", mark: new('م', 50)));
        await server.AddAsync(VehicleForm(sedan, economy, new('9', 20)));

        Assert.Equal("mark: out_of_range, plate: out_of_range", await AddAsync(VehicleForm(sedan, economy, new('9', 21), mark: new('م', 51))));
        Assert.Equal(
            "colour: required, plate: required, serviceType: required, vehicleType: required",
            await AddAsync(VehicleForm(null, null, " ", colour: null)));
        Assert.Equal("colour: unknown_value, plate: malformed", await AddAsync(VehicleForm(sedan, economy, "- / -", (VehicleColour)12)));
        Assert.Equal("serviceType: unknown_value, vehicleType: unknown_value", await AddAsync(VehicleForm(economy, sedan)));
        Assert.Equal([2L], await server.QueryAsync<long>("SELECT count(*) FROM catalog.vehicles"));
    }

    [Fact]
    public async Task No_service_type_takes_more_passengers_than_its_vehicles_have_seats()
    {
        var (sedan, economy) = await TypesAsync();
        var small = await server.AddAsync(SeatsForm(3));
        var large = await server.AddAsync(TypeForm(capacity: 5));
        var id = await server.AddAsync(VehicleForm(sedan, economy));
        await server.AddAsync(VehicleForm(sedan, economy, isActive: false));

        // A vehicle is saved.
        Assert.Equal("catalog.capacity_above_seats 1", await AddAsync(VehicleForm(small, economy)));
        Assert.Equal("catalog.capacity_above_seats 1", await server.RefusalAsync<IVehicles>(
            vehicles => vehicles.ChangeAsync(Actor.System, id, VehicleForm(sedan, large), 1, Cancellation)));
        // The capacity goes up. A vehicle that is switched off keeps its type, so it counts too.
        Assert.Equal("catalog.capacity_above_seats 2", await server.RefusalAsync<IServiceTypes>(
            types => types.ChangeAsync(Actor.System, economy, TypeForm("اقتصادي", "Economy", 5), 1, Cancellation)));
        // The seats go down.
        Assert.Equal("catalog.capacity_above_seats 2", await server.RefusalAsync<IVehicleTypes>(
            types => types.ChangeAsync(Actor.System, sedan, SeatsForm(3, "سيدان", "Sedan"), 1, Cancellation)));

        // As many as there are seats is right, on each way.
        await server.CallAsync<IServiceTypes>(types => types.ChangeAsync(Actor.System, economy, TypeForm("اقتصادي", "Economy", 3), 1, Cancellation));
        await ChangeAsync(sedan, SeatsForm(3, "سيدان", "Sedan"), 1, Actor.System);
        await server.AddAsync(VehicleForm(small, economy));
        Assert.Equal((3, 3), ((await server.TypeAsync(economy)).Capacity, (await server.VehicleAsync(id)).VehicleType.Places));
    }

    [Fact]
    public async Task Among_the_active_vehicles_a_plate_stands_once()
    {
        var (sedan, economy) = await TypesAsync();
        var first = await server.AddAsync(VehicleForm(sedan, economy, "12-345 A"));
        var second = await server.AddAsync(VehicleForm(sedan, economy, "١٢٣٤٥ a", isActive: false));

        Assert.All(
            [
                await AddAsync(VehicleForm(sedan, economy, "١٢٣٤٥a")),
                await AddAsync(VehicleForm(sedan, economy, "12 345/A")),
                await server.RefusalAsync<IVehicles>(vehicles => vehicles.SwitchAsync(Actor.System, second, isActive: true, 1, Cancellation)),
                await server.RefusalAsync<IVehicles>(
                    vehicles => vehicles.ChangeAsync(Actor.System, second, VehicleForm(sedan, economy, "12345A"), 1, Cancellation)),
            ],
            refusal => Assert.Equal("catalog.plate_taken", refusal));

        // It is free again when its vehicle is switched off, and the other way round.
        await server.CallAsync<IVehicles>(vehicles => vehicles.SwitchAsync(Actor.System, first, isActive: false, 1, Cancellation));
        await server.CallAsync<IVehicles>(vehicles => vehicles.SwitchAsync(Actor.System, second, isActive: true, 1, Cancellation));
        Assert.Equal("catalog.plate_taken", await server.RefusalAsync<IVehicles>(
            vehicles => vehicles.SwitchAsync(Actor.System, first, isActive: true, 2, Cancellation)));
        await ChangeAsync(second, VehicleForm(sedan, economy, "12-346 A"), 2, Actor.System);
        await server.CallAsync<IVehicles>(vehicles => vehicles.SwitchAsync(Actor.System, first, isActive: true, 2, Cancellation));
    }

    [Fact]
    public async Task The_list_has_its_filters_and_the_newest_first()
    {
        var (sedan, economy) = await TypesAsync();
        server.Clock.Advance(TimeSpan.FromSeconds(1));
        var bus = await server.AddAsync(SeatsForm(12));
        var group = await server.AddAsync(TypeForm(capacity: 8));
        var first = await server.AddAsync(VehicleForm(sedan, economy, "12-345 A", mark: "سيارة 50%"));
        server.Clock.Advance(TimeSpan.FromSeconds(1));
        var second = await server.AddAsync(VehicleForm(bus, group, "77-123 B", mark: "الخط الأوّل"));
        server.Clock.Advance(TimeSpan.FromSeconds(1));
        var third = await server.AddAsync(VehicleForm(bus, economy, "99-000 C", isActive: false));

        Assert.Equal([third, second, first], await ListAsync(new()));
        Assert.Equal([third, first], await ListAsync(new(ServiceTypeId: economy)));
        Assert.Equal([third, second], await ListAsync(new(VehicleTypeId: bus)));
        Assert.Equal([third], await ListAsync(new(ServiceTypeId: economy, VehicleTypeId: bus)));
        Assert.Equal([second, first], await ListAsync(new(IsActive: true)));
        // A part of the plate, in every form that a person writes, and a part of the mark.
        Assert.Equal([second, first], await ListAsync(new("١٢٣")));
        Assert.Equal([first], await ListAsync(new(" 123 45a")));
        Assert.Equal([second], await ListAsync(new("الاول")));
        // Signs that a pattern would read, and signs that a plate leaves out, are themselves.
        Assert.Equal([first], await ListAsync(new("%")));
        Assert.Empty(await ListAsync(new("12%")));
        Assert.Empty(await ListAsync(new("_")));
        Assert.Empty(await ListAsync(new("-")));
        Assert.Equal([], await ListAsync(new(ServiceTypeId: Guid.NewGuid())));

        var types = await server.CallAsync<IVehicleTypes, ListPage<VehicleTypeView>>(service => service.ListAsync(Actor.System, null, All, Cancellation));
        Assert.Equal([(bus, 2), (sedan, 1)], types.Rows.Select(type => (type.Id, type.Vehicles)));
        Assert.Equal((2, 1), ((await server.TypeAsync(economy)).Vehicles, (await server.TypeAsync(group)).Vehicles));
        Assert.Equal([sedan], (await server.CallAsync<IVehicleTypes, ListPage<VehicleTypeView>>(
            service => service.ListAsync(Actor.System, "سيدان", All, Cancellation))).Rows.Where(type => type.Vehicles == 1).Select(type => type.Id));
    }

    [Fact]
    public async Task Another_module_finds_a_vehicle_by_its_identifier_or_by_the_begin_of_its_plate()
    {
        var (sedan, economy) = await TypesAsync();
        var first = await server.AddAsync(VehicleForm(sedan, economy, "12-345 A", VehicleColour.Blue, "رقم 7"));
        var second = await server.AddAsync(VehicleForm(sedan, economy, "12-34"));
        var off = await server.AddAsync(VehicleForm(sedan, economy, "12-3", isActive: false));
        await server.AddAsync(VehicleForm(sedan, economy, "912-345"));

        Assert.Equal(
            new(first, "12-345 A", new("سيدان", "Sedan"), 4, VehicleColour.Blue, "رقم 7", economy, IsActive: true),
            await server.CallAsync<IVehicles, VehicleInfo?>(vehicles => vehicles.FindAsync(first, Cancellation)));
        Assert.False((await server.CallAsync<IVehicles, VehicleInfo?>(vehicles => vehicles.FindAsync(off, Cancellation)))!.IsActive);
        Assert.Null(await server.CallAsync<IVehicles, VehicleInfo?>(vehicles => vehicles.FindAsync(sedan, Cancellation)));

        Assert.Equal([second, first], await ByPlateAsync("١٢ 3", 10));
        Assert.Equal([second], await ByPlateAsync("12", 1));
        Assert.Equal([first], await ByPlateAsync("12345a", 10));
        Assert.All(["", " ", "%", "1%", "345"], text => Assert.Empty(ByPlateAsync(text, 10).GetAwaiter().GetResult()));
    }

    [Fact]
    public async Task Nobody_without_a_permission_sees_or_changes_a_vehicle()
    {
        var (sedan, economy) = await TypesAsync();
        var id = await server.AddAsync(VehicleForm(sedan, economy));
        var blind = Without(Permissions.Catalog.ServiceTypeView, Permissions.Catalog.VehicleManage);
        var viewer = Without(Permissions.Catalog.VehicleManage);

        Assert.All(
            [
                await server.RefusalAsync<IVehicles>(vehicles => vehicles.ListAsync(blind, new(), All, Cancellation)),
                await server.RefusalAsync<IVehicles>(vehicles => vehicles.GetAsync(blind, id, Cancellation)),
                await server.RefusalAsync<IVehicles>(vehicles => vehicles.AddAsync(viewer, VehicleForm(sedan, economy), Cancellation)),
                await server.RefusalAsync<IVehicles>(vehicles => vehicles.ChangeAsync(viewer, id, VehicleForm(sedan, economy), 1, Cancellation)),
                await server.RefusalAsync<IVehicles>(vehicles => vehicles.SwitchAsync(viewer, id, isActive: false, 1, Cancellation)),
                await server.RefusalAsync<IVehicles>(vehicles => vehicles.RemoveAsync(viewer, id, 1, Cancellation)),
                await server.RefusalAsync<IVehicleTypes>(types => types.ListAsync(blind, null, All, Cancellation)),
                await server.RefusalAsync<IVehicleTypes>(types => types.ListChoicesAsync(blind, Cancellation)),
                await server.RefusalAsync<IVehicleTypes>(types => types.GetAsync(blind, sedan, Cancellation)),
                await server.RefusalAsync<IVehicleTypes>(types => types.AddAsync(viewer, SeatsForm(), Cancellation)),
                await server.RefusalAsync<IVehicleTypes>(types => types.ChangeAsync(viewer, sedan, SeatsForm(), 1, Cancellation)),
                await server.RefusalAsync<IVehicleTypes>(types => types.RemoveAsync(viewer, sedan, 1, Cancellation)),
            ],
            refusal => Assert.Equal("common.permission_denied", refusal));
        foreach (var actor in (Actor[])[viewer, StaffWith(Permissions.Catalog.VehicleManage)])
        {
            Assert.Equal("", await server.RefusalAsync<IVehicles>(vehicles => vehicles.GetAsync(actor, id, Cancellation)));
            Assert.Equal("", await server.RefusalAsync<IVehicleTypes>(types => types.ListChoicesAsync(actor, Cancellation)));
        }
    }

    private async Task<(Guid VehicleType, Guid ServiceType)> TypesAsync() =>
        (await server.AddAsync(SeatsForm(4, "سيدان", "Sedan")), await server.AddAsync(TypeForm("اقتصادي", "Economy")));

    private Task ChangeAsync(Guid id, VehicleTypeForm form, long rowVersion, Actor actor) =>
        server.CallAsync<IVehicleTypes>(types => types.ChangeAsync(actor, id, form, rowVersion, Cancellation));

    private Task ChangeAsync(Guid id, VehicleForm form, long rowVersion, Actor actor) =>
        server.CallAsync<IVehicles>(vehicles => vehicles.ChangeAsync(actor, id, form, rowVersion, Cancellation));

    private Task<string> AddAsync(VehicleTypeForm form) => server.RefusalAsync<IVehicleTypes>(types => types.AddAsync(Actor.System, form, Cancellation));

    private Task<string> AddAsync(VehicleForm form) => server.RefusalAsync<IVehicles>(vehicles => vehicles.AddAsync(Actor.System, form, Cancellation));

    private async Task<IEnumerable<Guid>> ListAsync(VehicleFilter filter) => (await server.CallAsync<IVehicles, ListPage<VehicleView>>(
        vehicles => vehicles.ListAsync(Actor.System, filter, All, Cancellation))).Rows.Select(vehicle => vehicle.Id);

    private async Task<IEnumerable<Guid>> ByPlateAsync(string text, int most) => (await server.CallAsync<IVehicles, IReadOnlyList<VehicleInfo>>(
        vehicles => vehicles.ListByPlateAsync(text, most, Cancellation))).Select(vehicle => vehicle.Id);
}
