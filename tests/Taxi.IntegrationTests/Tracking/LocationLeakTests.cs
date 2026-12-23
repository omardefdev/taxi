using System.Text.Json.Nodes;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Tracking.Api;

namespace Taxi.IntegrationTests.Tracking;

/// <summary>
/// AC-09-q on the side of the server: after batches that were stored, known, wrong, too large and
/// unreadable, no part of a point is in a line of the log, at its finest level.
/// </summary>
public sealed class LocationLeakTests(IdentityServer server) : IClassFixture<IdentityServer>
{
    /// <summary>Digits that nothing else has. A log could round a number, so the first digits are enough.</summary>
    private static readonly string[] Planted = ["34.8712", "36.9184", "91.8712", "13.3713", "162.342", "48151"];

    [Fact]
    public async Task After_every_kind_of_batch_no_part_of_a_point_is_in_the_log()
    {
        var log = new CapturedLog();
        await using var host = server.Start(log.AddTo);
        host.UseKestrel(0);
        var driver = await (await server.DriverAsync()).EnterAsync();
        var rider = await server.Rider().EnterAsync();
        driver.Host = rider.Host = host;
        var right = Points.BatchOf(server.Clock.GetUtcNow(), [Point(34.871236)]);

        Assert.Equal("1 0", await driver.SendAndCountAsync(right));
        Assert.Equal("0 1", await driver.SendAndCountAsync(right));
        Assert.Equal("404 common.not_found", AppUser.Short(await rider.SendAsync(right)));
        Assert.Equal("400 common.validation_failed", AppUser.Short(
            await driver.SendAsync(Points.BatchOf(server.Clock.GetUtcNow(), [Point(91.871236)]))));
        var wrong = Point(34.871236);
        wrong["directionDegrees"] = 36_918.4;
        Assert.Equal("400 common.validation_failed", AppUser.Short(await driver.SendAsync(Points.BatchOf(server.Clock.GetUtcNow(), [wrong]))));
        // The whole batch as a text in the place of its points, and one that is too large.
        Assert.Equal("400 common.validation_failed", AppUser.Short(
            await driver.SendAsync(new JsonObject { ["sentAt"] = right.ToJsonString(), ["points"] = right.ToJsonString() })));
        right["more"] = new string(' ', LocationEndpoints.LargestBody);
        Assert.Equal("413 common.payload_too_large", AppUser.Short(await driver.SendAsync(right)));

        Assert.Equal(7, log.Lines.Count(line => line.Contains("RequestLogMiddleware", StringComparison.Ordinal)
            && line.Contains("POST /api/v1/driver/locations ", StringComparison.Ordinal)));
        Assert.Contains(log.Lines, line => line.Contains("INSERT INTO tracking.location_pings", StringComparison.Ordinal));
        // The output of a test is a log too, so it names the planted part and not the line.
        Assert.All(Planted, part => Assert.False(log.Lines.Any(line => line.Contains(part, StringComparison.Ordinal)), part));
        // The search sees what is there.
        Assert.Contains("34.871236", Assert.Single(await server.QueryAsync<string>("SELECT ST_AsText(place) FROM tracking.location_pings")), StringComparison.Ordinal);
    }

    private static JsonObject Point(double latitude)
    {
        var point = Points.Point(new DateTimeOffset(2027, 3, 1, 20, 0, 0, TimeSpan.Zero));
        point["place"] = new JsonObject { ["lat"] = latitude, ["lng"] = 36.918452 };
        point["accuracyMetres"] = 48_151;
        point["speedMetresPerSecond"] = 13.371337;
        point["directionDegrees"] = 162.342;
        return point;
    }
}
