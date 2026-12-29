using Microsoft.Extensions.DependencyInjection;
using Taxi.Host;
using Taxi.IntegrationTests.Catalog;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Support;
using Taxi.Shared.Primitives;

namespace Taxi.IntegrationTests.Trips;

/// <summary>PLAN-20 section 3.15: the command <c>trial-catalog</c>, which makes what the trial of a whole trip needs.</summary>
public sealed class TrialCatalogTests(IdentityServer server) : IClassFixture<IdentityServer>
{
    private static readonly GeoPoint Uncovered = new(35.05, 38.05);
    private static readonly GeoPoint Elsewhere = new(35.55, 38.55);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_rider_gets_an_estimate_while_the_records_are_on()
    {
        await using var host = await EstimateHost.StartAsync(server);
        var (rider, driver) = (await host.RiderAsync("en"), await server.AccountOfAsync(await host.DriverAsync()));
        Assert.Equal("422 catalog.outside_service_area", await AskAsync(rider));

        var records = await SwitchOnAsync(host, driver, Uncovered);

        // A zone, a vehicle type, a service type, a vehicle and a version, and the driver has the vehicle.
        Assert.Equal(5, records.Made);
        Assert.InRange(records.CountsFrom - host.Clock.GetUtcNow(), TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(65));
        Assert.Equal(0, records.CountsFrom.UtcTicks % TimeSpan.TicksPerMinute);
        Assert.Equal(
            ["TRIAL-1 true"],
            await server.QueryAsync<string>(
                $"SELECT concat_ws(' ', plate, is_active::text) FROM catalog.vehicles WHERE id = (SELECT vehicle_id FROM identity.drivers WHERE id = '{driver}')"));
        // The version does not count yet.
        Assert.Equal("200", await AskAsync(rider));

        host.Clock.Advance(records.CountsFrom - host.Clock.GetUtcNow());
        // 100 for the start, 20 for each of 10 kilometres and 5 for each of 16 minutes.
        Assert.Equal("200 Trial trip 380.00 SYP", await AskAsync(rider));

        // Again, and with another driver: nothing new, and nothing to wait for.
        var other = await server.AccountOfAsync(await host.DriverAsync());
        Assert.Equal(records with { Made = 0 }, await SwitchOnAsync(host, other, Uncovered));
        Assert.Equal([1L], await server.QueryAsync<long>($"SELECT count(DISTINCT vehicle_id) FROM identity.drivers WHERE id IN ('{driver}', '{other}')"));

        Assert.Equal(3, await SwitchOffAsync(host));
        Assert.Equal("422 catalog.outside_service_area", await AskAsync(rider));
        Assert.Equal(0, await SwitchOffAsync(host));

        // The next trial begins somewhere else. The zone goes with it, and the version still counts.
        Assert.Equal(records with { Made = 3 }, await SwitchOnAsync(host, driver, Elsewhere));
        Assert.Equal("200 Trial trip 380.00 SYP", await AskAsync(rider, Elsewhere));
        Assert.Equal("422 catalog.outside_service_area", await AskAsync(rider));
        Assert.Equal((2, 1, 1, 1, 1), (
            await host.CountAsync("zones"), await host.CountAsync("vehicle_types"), await host.CountAsync("service_types"),
            await host.CountAsync("vehicles"), await host.CountAsync("fare_rule_versions")));
    }

    [Fact]
    public async Task A_zone_of_the_company_is_enough_and_stays_on()
    {
        await using var host = await EstimateHost.StartAsync(server);
        var (rider, driver) = (await host.RiderAsync("en"), await server.AccountOfAsync(await host.DriverAsync()));

        var records = await SwitchOnAsync(host, driver, EstimateHost.Pickup);

        Assert.Equal((4, 1), (records.Made, await host.CountAsync("zones")));
        host.Clock.Advance(records.CountsFrom - host.Clock.GetUtcNow());
        Assert.Equal("200 Trial trip 380.00 SYP", await AskAsync(rider, EstimateHost.Pickup));
        Assert.Equal(2, await SwitchOffAsync(host));
        // The pickup point is still in the service area, which offers nothing.
        Assert.Equal("200", await AskAsync(rider, EstimateHost.Pickup));
    }

    /// <summary>The last seconds of a minute are too short to publish a version that counts from the next one on.</summary>
    [Fact]
    public async Task There_is_always_time_to_publish()
    {
        await using var host = await EstimateHost.StartAsync(server);
        var driver = await server.AccountOfAsync(await host.DriverAsync());
        var minute = host.NextMinute();
        host.Clock.Advance(minute - TimeSpan.FromSeconds(4) - host.Clock.GetUtcNow());

        Assert.Equal(minute.AddMinutes(1), (await SwitchOnAsync(host, driver, Uncovered)).CountsFrom);
    }

    /// <summary>The command itself, in a process of its own.</summary>
    [Fact]
    public async Task The_command_says_what_it_did_and_why_it_refuses()
    {
        await using var host = await EstimateHost.StartAsync(server);
        var driver = await host.DriverAsync();
        string[] on = [driver.Phone, "35.05", "38.05"];

        var (code, output, errors) = await CommandAsync("Staging", on);
        Assert.Equal((0, ""), (code, errors));
        Assert.Matches(@"^New or switched on records of the trial: 5\. The fare rule counts from \d{4}-\d\d-\d\dT\d\d:\d\d:00Z on\.$", output);
        // The number as a person writes it.
        Assert.Equal((0, output.Replace(": 5.", ": 0.", StringComparison.Ordinal), ""), await CommandAsync("Staging", "0" + driver.Phone[4..], "35.05", "38.05"));
        Assert.Equal((0, "Records of the trial that were on: 3. All of them are off now.", ""), await CommandAsync("Staging", "off"));
        Assert.Equal((0, "Records of the trial that were on: 0. All of them are off now.", ""), await CommandAsync("Staging", "off"));

        var refusals = await Task.WhenAll(
            CommandAsync("Staging", IdentityServer.NewPhone(), "35.05", "38.05"),
            CommandAsync("Production", on),
            CommandAsync("Production", "off"));
        Assert.Equal(
            [(1, "", "No driver has this number."), (1, "", "trial-catalog is refused in Production."), (1, "", "trial-catalog is refused in Production.")],
            refusals);
        foreach (var words in (string[][])[[], ["on"], [driver.Phone], [driver.Phone, "35.05"], [driver.Phone, "91", "38.05"], [driver.Phone, "35,05", "38.05"], [.. on, "more"]])
        {
            var (exitCode, said, why) = await CommandAsync("Staging", words);
            Assert.Equal((1, ""), (exitCode, said));
            Assert.StartsWith("Usage: trial-catalog <phone number of a driver> <latitude> <longitude>", why, StringComparison.Ordinal);
        }

        // Nothing of it was done.
        Assert.Equal([0L], await server.QueryAsync<long>("SELECT count(*) FROM catalog.service_types WHERE is_active"));
    }

    private static async Task<string> AskAsync(AppUser rider, GeoPoint? pickup = null)
    {
        var answer = await EstimateHost.AskAsync(rider, pickup ?? Uncovered);
        return string.Join(' ', (string[])
        [
            AppUser.Short(answer),
            .. answer.Status != System.Net.HttpStatusCode.OK ? [] : answer.Json.GetProperty("items").EnumerateArray().Select(item =>
                $"{item.GetProperty("name")} {item.GetProperty("fare").GetProperty("amount")} {item.GetProperty("fare").GetProperty("currency")}"),
        ]);
    }

    private static Task<TrialRecords> SwitchOnAsync(EstimateHost host, Guid driver, GeoPoint pickup) =>
        CallAsync(host, trial => trial.SwitchOnAsync(driver, pickup, Cancellation));

    private static Task<int> SwitchOffAsync(EstimateHost host) => CallAsync(host, trial => trial.SwitchOffAsync(Cancellation));

    private static async Task<T> CallAsync<T>(EstimateHost host, Func<TrialCatalog, Task<T>> call)
    {
        await using var scope = host.Host.Services.CreateAsyncScope();
        return await call(ActivatorUtilities.CreateInstance<TrialCatalog>(scope.ServiceProvider));
    }

    private async Task<(int ExitCode, string Output, string Errors)> CommandAsync(string environment, params string[] words)
    {
        var (exitCode, output, errors) = await HostProcess.RunAsync(
            ["trial-catalog", .. words, "--environment", environment, "--ConnectionStrings:Taxi=" + server.Connection]);
        return (exitCode, output.Trim(), errors.Trim());
    }
}
