using Taxi.IntegrationTests.Catalog;
using Taxi.IntegrationTests.Panel;
using Taxi.IntegrationTests.Support;
using Taxi.Shared.Catalog;
using Taxi.Shared.Identity;
using Taxi.Shared.Requests;
using Taxi.Shared.Staff;

namespace Taxi.IntegrationTests.Identity;

/// <summary>The vehicle of a driver, and the command that sets it until PLAN-33 (AC-18-q).</summary>
public sealed class DriverVehicleTests(PanelServer server) : IClassFixture<PanelServer>
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task The_vehicles_of_a_list_of_drivers_come_in_one_answer()
    {
        var (first, second, without) = (await AddDriverAsync(), await AddDriverAsync(), await AddDriverAsync());
        var (one, other) = (await AddVehicleAsync(), await AddVehicleAsync());
        await SetAsync(first.Id, one.Id);
        // Until PLAN-33 nothing keeps two drivers from one vehicle.
        await SetAsync(second.Id, one.Id);

        Assert.Equal(
            new Dictionary<Guid, Guid> { [first.Id] = one.Id, [second.Id] = one.Id },
            await FindAsync(first.Id, without.Id, second.Id, Guid.NewGuid()));
        Assert.Empty(await FindAsync(without.Id));
        Assert.Empty(await FindAsync());

        await SetAsync(first.Id, other.Id);
        await SetAsync(second.Id, null);

        Assert.Equal(new Dictionary<Guid, Guid> { [first.Id] = other.Id }, await FindAsync(first.Id, second.Id));
        Assert.Equal(
            [
                $"identity.driver.vehicle_changed vehicle=>{one.Id}",
                $"identity.driver.vehicle_changed vehicle={one.Id}>{other.Id}",
            ],
            (await EntriesAsync(first.Id)).OrderBy(entry => entry.Length));
    }

    [Fact]
    public async Task The_same_vehicle_again_is_no_change()
    {
        var (driver, vehicle) = (await AddDriverAsync(), await AddVehicleAsync());

        await SetAsync(driver.Id, vehicle.Id);
        await SetAsync(driver.Id, vehicle.Id);

        Assert.Single(await EntriesAsync(driver.Id));
    }

    [Fact]
    public async Task An_unknown_driver_an_unknown_vehicle_and_a_missing_permission_are_refused()
    {
        var (driver, vehicle) = (await AddDriverAsync(), await AddVehicleAsync());

        Assert.Equal("common.not_found", await RefusalAsync(Actor.System, Guid.NewGuid(), vehicle.Id));
        Assert.Equal("vehicle: unknown_value", await RefusalAsync(Actor.System, driver.Id, Guid.NewGuid()));
        Assert.Equal(
            "common.permission_denied", await RefusalAsync(CatalogCalls.Without(Permissions.Identity.DriverManage), driver.Id, vehicle.Id));
        Assert.Empty(await FindAsync(driver.Id));
        Assert.Empty(await EntriesAsync(driver.Id));

        Assert.Equal("", await RefusalAsync(CatalogCalls.StaffWith(Permissions.Identity.DriverManage), driver.Id, vehicle.Id));
    }

    [Fact]
    public async Task Many_vehicles_come_in_one_answer_with_their_service_type()
    {
        var (active, off) = (await AddVehicleAsync(), await AddVehicleAsync(isActive: false));

        var found = await server.Staff.CallAsync<IVehicles, IReadOnlyDictionary<Guid, VehicleInfo>>(
            vehicles => vehicles.FindAsync([active.Id, off.Id, Guid.NewGuid()], Cancellation));

        Assert.Equal(new HashSet<Guid> { active.Id, off.Id }, found.Keys.ToHashSet());
        Assert.Equal((true, false), (found[active.Id].IsActive, found[off.Id].IsActive));
        Assert.Equal(await server.Staff.CallAsync<IVehicles, VehicleInfo?>(vehicles => vehicles.FindAsync(active.Id, Cancellation)), found[active.Id]);
    }

    // The command

    [Fact]
    public async Task The_command_sets_a_vehicle_by_its_plate_and_takes_it_away()
    {
        var (driver, number) = (await AddDriverAsync(), CatalogCalls.NewNumber());
        var vehicle = await AddVehicleAsync($"دمشق {number}");

        // The number as a person writes it, and the plate with another sign between its parts.
        Assert.Equal(
            (0, $"The driver {driver.Id} works with the vehicle دمشق {number} now.", ""),
            await CommandAsync("Staging", "0" + driver.Phone[4..], "دمشق", "-", number));
        Assert.Equal(new Dictionary<Guid, Guid> { [driver.Id] = vehicle.Id }, await FindAsync(driver.Id));

        Assert.Equal((0, $"The driver {driver.Id} has no vehicle now.", ""), await CommandAsync("Staging", driver.Phone, "none"));
        Assert.Empty(await FindAsync(driver.Id));
    }

    [Fact]
    public async Task The_command_refuses_and_says_why()
    {
        var (driver, off) = (await AddDriverAsync(), await AddVehicleAsync(isActive: false));
        var vehicle = await AddVehicleAsync();

        var answers = await Task.WhenAll(
            CommandAsync("Staging", IdentityServer.NewPhone(), vehicle.Plate),
            CommandAsync("Staging", driver.Phone, "X 0000000"),
            CommandAsync("Staging", driver.Phone, off.Plate),
            CommandAsync("Staging", driver.Phone),
            CommandAsync("Production", driver.Phone, vehicle.Plate));

        Assert.Equal(
            [
                (1, "", "No driver has this number."), (1, "", "No active vehicle has this plate."), (1, "", "No active vehicle has this plate."),
                (1, "", "Usage: set-vehicle <phone number> <plate>|none"), (1, "", "set-vehicle is refused in Production."),
            ],
            answers);
        Assert.Empty(await FindAsync(driver.Id));
    }

    // The deletion

    [Fact]
    public async Task A_vehicle_that_a_driver_has_is_not_deleted_until_the_command_took_it_away()
    {
        var (driver, vehicle) = (await AddDriverAsync(), await AddVehicleAsync());
        await SetAsync(driver.Id, vehicle.Id);
        var address = $"/admin/vehicles/{vehicle.Id}/delete";
        var (_, browser) = await server.SignInAsync("OperationsSupervisor");
        using (browser)
        {
            await browser.OpenAsync(address);
            var page = await browser.SendAsync(address);
            Assert.Equal((409, "السجل مستخدم لا يمكن حذف سجل يستخدمه النظام. يعمل بها سائق."), (page.Status, page.Refusal));

            await browser.SendAsync("/admin/language", ("language", "en"));
            await browser.OpenAsync(address);
            Assert.EndsWith("A driver works with it.", (await browser.SendAsync(address)).Refusal, StringComparison.Ordinal);

            Assert.Equal(0, (await CommandAsync("Staging", driver.Phone, "none")).ExitCode);
            await browser.OpenAsync(address);
            Assert.Equal(303, (await browser.SendAndStayAsync(address)).Status);
        }
    }

    private async Task<(Guid Id, string Phone)> AddDriverAsync()
    {
        var phone = IdentityServer.NewPhone();
        return (await server.Staff.CallAsync<IDriverAccounts, Guid>(
            accounts => accounts.CreateAsync(phone, "سامر حداد", Language.Arabic, Cancellation)), phone);
    }

    private async Task<(Guid Id, string Plate)> AddVehicleAsync(string? plate = null, bool isActive = true)
    {
        var form = CatalogCalls.VehicleForm(
            await server.Staff.AddAsync(CatalogCalls.SeatsForm()), await server.Staff.AddAsync(CatalogCalls.TypeForm()), plate, isActive: isActive);
        return (await server.Staff.AddAsync(form), form.Plate!);
    }

    private Task SetAsync(Guid driver, Guid? vehicle) =>
        server.Staff.CallAsync<IDriverVehicles>(vehicles => vehicles.SetAsync(Actor.System, driver, vehicle, Cancellation));

    private Task<string> RefusalAsync(Actor actor, Guid driver, Guid? vehicle) =>
        server.Staff.RefusalAsync<IDriverVehicles>(vehicles => vehicles.SetAsync(actor, driver, vehicle, Cancellation));

    private Task<IReadOnlyDictionary<Guid, Guid>> FindAsync(params Guid[] drivers) =>
        server.Staff.CallAsync<IDriverVehicles, IReadOnlyDictionary<Guid, Guid>>(vehicles => vehicles.FindAsync(drivers, Cancellation));

    private Task<List<string>> EntriesAsync(Guid driver) => server.Staff.RecordedAsync(driver.ToString());

    private async Task<(int ExitCode, string Output, string Errors)> CommandAsync(string environment, params string[] words)
    {
        var (exitCode, output, errors) = await HostProcess.RunAsync(
            ["set-vehicle", .. words, "--environment", environment, "--ConnectionStrings:Taxi=" + server.Staff.Connection]);
        return (exitCode, output.Trim(), errors.Trim());
    }
}
