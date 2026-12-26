using System.Net;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Support;
using Taxi.Shared.Primitives;

namespace Taxi.IntegrationTests.Catalog;

/// <summary>
/// AC-15-t: after an estimate with success and with every kind of failure, no place and no part of the route is
/// in a line of the log, at its finest level.
/// </summary>
public sealed class EstimateLeakTests(IdentityServer server) : IClassFixture<IdentityServer>
{
    /// <summary>Digits and letters that nothing else has. A log could round a number, so the first digits are enough.</summary>
    private static readonly string[] Planted = ["33.0574", "36.0613", "33.2174", "36.0813", "91.8712", "057483", "061357", "217483", "081357", "uxi|", "qaqedA", "zmrdh"];

    [Fact]
    public async Task After_every_kind_of_request_no_place_is_in_the_log()
    {
        await using var host = await EstimateHost.StartAsync(server, host => host.UseKestrel(0));
        await host.AddRuleAsync(await host.AddTypeAsync());
        var rider = await host.RiderAsync();
        var (pickup, dropoff) = (new GeoPoint(33.057483, 36.061357), new GeoPoint(33.217483, 36.081357));
        var answers = new List<string>();

        await AskAsync(new { pickup, dropoff });
        await AskAsync(new { pickup = dropoff, dropoff = pickup });
        foreach (var reply in (Microsoft.AspNetCore.Http.RequestDelegate[])
        [
            PlayedMapService.Recorded("no-route.json", HttpStatusCode.BadRequest),
            PlayedMapService.Body(HttpStatusCode.BadRequest, "zmrdh 36.061357,33.057483"),
            PlayedMapService.Body(HttpStatusCode.OK, """{"code":"Ok","routes":"zmrdh 33.057483"}"""),
            PlayedMapService.Break(),
        ])
        {
            host.Maps.Routes.Reply = reply;
            await AskAsync(new { pickup, dropoff });
        }

        await AskAsync(new { pickup, dropoff = pickup });
        await AskAsync(new { pickup = new { lat = 91.871236, lng = 36.061357 }, dropoff });
        await AskAsync(new { pickup = "zmrdh 33.057483", dropoff });
        rider = host.Stranger();
        await AskAsync(new { pickup, dropoff });

        Assert.Equal(
            [
                "200", "422 catalog.outside_service_area", "422 catalog.route_not_found", "503 common.temporarily_unavailable", "503 common.temporarily_unavailable",
                "503 common.temporarily_unavailable", "400 common.validation_failed", "400 common.validation_failed", "400 common.validation_failed", "401 identity.session_expired",
            ],
            answers);
        var lines = host.Maps.Log.Lines;
        Assert.Equal(answers.Count, lines.Count(line => line.Contains("RequestLogMiddleware", StringComparison.Ordinal)
            && line.Contains("POST /api/v1/catalog/estimates", StringComparison.Ordinal)));
        Assert.Contains(lines, line => line.Contains("INSERT INTO catalog.estimated_routes", StringComparison.Ordinal));
        // The output of a test is a log too, so it names the planted part and not the line.
        Assert.All(Planted, part => Assert.False(lines.Any(line => line.Contains(part, StringComparison.OrdinalIgnoreCase)), part));
        // The search sees what is there: the route service got both places, and the database has them.
        Assert.Contains(host.Maps.Routes.Questions, question => question.Contains("36.061357,33.057483;36.081357,33.217483", StringComparison.Ordinal));
        Assert.Equal(["POINT(36.061357 33.057483)"], await server.QueryAsync<string>("SELECT ST_AsText(pickup) FROM catalog.estimated_routes"));

        async Task AskAsync(object body) => answers.Add(AppUser.Short(await rider.PostAsync(EstimateHost.Address, body)));
    }
}
