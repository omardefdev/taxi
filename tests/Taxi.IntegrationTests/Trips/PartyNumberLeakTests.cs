using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Catalog;
using Taxi.IntegrationTests.Events;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Realtime;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Trips.Infrastructure;
using Taxi.Shared.Trips;
using static Taxi.IntegrationTests.Trips.TripHost;

namespace Taxi.IntegrationTests.Trips;

/// <summary>
/// AC-25-d: after both parties read the number of each other in every state and through every step, it is in no log line at
/// the finest level, in no event, in no message of the channel, in no kept answer, in no audit entry, in no answer of an
/// error and in no column outside the module Identity (PLAN-25 section 3.1).
/// </summary>
public sealed class PartyNumberLeakTests(IdentityServer server) : IClassFixture<IdentityServer>
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task The_number_of_a_party_is_in_the_answer_of_a_trip_and_nowhere_else()
    {
        // The SMS of a code goes out too, as on a server.
        await using var host = await StartAsync(
            server,
            builder => builder.ConfigureServices(services => services.Configure<CodeMessageOptions>(messages => messages.IsOn = true)));
        var (rider, driver, stranger) = (await host.RiderAsync(), await host.DriverAsync(), await host.RiderAsync());
        // The driver who takes the trip first and gives it back.
        var former = await host.DriverAsync();
        var vehicle = await host.AddVehicleAsync();
        var staff = CatalogCalls.Without();
        // Nine digits, as both forms of a number have them.
        string[] numbers = [rider.Phone[4..], driver.Phone[4..], former.Phone[4..]];
        var (refusals, seen) = (new List<string>(), new int[2]);
        await using var riderChannel = await ChannelClient.OfAsync(rider);
        await using var driverChannel = await ChannelClient.OfAsync(driver);

        var (estimate, key) = (await host.EstimateAsync(rider), Guid.NewGuid());
        var id = (await RequestAsync(rider, estimate, key)).Json.GetProperty("id").GetGuid();
        await ReadAsync(hasNumbers: false);
        await TakeAsync(former);
        Assert.Contains(numbers[2], (await rider.AskAsync($"{Address}/{id}")).Text, StringComparison.Ordinal);
        await host.GiveBackAsync(id, await host.AccountOfAsync(former));
        await ReadAsync(hasNumbers: false);
        await TakeAsync(driver);
        await ReadAsync(hasNumbers: true);
        await RefusedAsync(StepAsync(driver, id, "arrive"));
        await host.SendPlaceAsync(driver, FromPickup(10));
        await DoneAsync(StepAsync(driver, id, "arrive"));
        await ReadAsync(hasNumbers: true);
        await host.CallAsync<IStaffTrips>(trips => trips.OpenCodeAsync(staff, id, Cancellation));
        await host.CallAsync<IStaffTrips>(trips => trips.RenewCodeAsync(staff, id, Cancellation));
        await RefusedAsync(StepAsync(driver, id, "start", new { code = ChosenDigits.OtherThan(await host.CodeOfAsync(id)) }));
        await host.AdvanceAsync(TimeSpan.FromMinutes(10), driver, rider, stranger);
        await DoneAsync(StepAsync(driver, id, "no-show"));
        await DoneAsync(StepAsync(driver, id, "start", new { code = await host.CodeOfAsync(id) }));
        await ReadAsync(hasNumbers: true);
        await RefusedAsync(StepAsync(rider, id, "cancel", new { reason = "rider_changed_mind" }));
        await host.SendPlaceAsync(driver, FromPickup(20));
        var fare = (await DoneAsync(StepAsync(driver, id, "end"))).Json.GetProperty("finalFare").GetProperty("total").GetProperty("amount").GetString();
        await ReadAsync(hasNumbers: true);
        await RefusedAsync(stranger.AskAsync($"{Address}/{id}"));
        var payment = Guid.NewGuid();
        await DoneAsync(PayAsync());
        await DoneAsync(PayAsync());
        await DoneAsync(StepAsync(rider, id, "rating", new { stars = 4 }));
        await ReadAsync(hasNumbers: false);
        Assert.Equal(HttpStatusCode.Created, (await RequestAsync(rider, estimate, key)).Status);
        // A second trip, which staff cancel while the driver holds it.
        id = await host.SearchAsync(rider);
        await TakeAsync(driver);
        await ReadAsync(hasNumbers: true);
        await host.CallAsync<IStaffTrips>(trips => trips.CancelAsync(staff, id, CancellationReason.AdminSafety, null, Cancellation));
        await ReadAsync(hasNumbers: false);
        await EventHost.WaitUntilAsync(async () => Assert.Single(await host.QueryAsync<long>(
            """
            SELECT (SELECT count(*) FROM trips.outbox_events WHERE handled_at IS NULL) + (SELECT count(*) FROM messaging.outbox_events WHERE handled_at IS NULL)
                + (SELECT count(*) FROM trips.trip_codes WHERE sms IN ('Waiting', 'Sending'))
            """)) == 0);
        await EventHost.WaitUntilAsync(() => IsLast(riderChannel) && IsLast(driverChannel));

        // Both read it, so there was something to leak. The search finds a number where it belongs.
        Assert.All(seen, count => Assert.True(count >= 10, "The parties read too few numbers."));
        Assert.Equal(4, refusals.Count);
        var columns = new List<string>();
        foreach (var table in await host.QueryAsync<string>(
            "SELECT concat(schemaname, '.', tablename) FROM pg_tables WHERE schemaname NOT IN ('pg_catalog', 'information_schema', 'public')"))
        {
            columns.AddRange(await host.QueryAsync<string>(
                $"SELECT DISTINCT concat('{table}.', field.key) FROM {table} AS row, jsonb_each_text(to_jsonb(row)) AS field WHERE field.value ~ '{string.Join('|', numbers)}'"));
        }

        Assert.Contains("identity.riders.phone", columns);
        Assert.Contains("identity.drivers.phone", columns);
        Assert.DoesNotContain(columns, column => !column.StartsWith("identity.", StringComparison.Ordinal));
        var places = new Dictionary<string, IReadOnlyList<string>>
        {
            ["log"] = host.Catalog.Maps.Log.Lines,
            ["events"] = await host.QueryAsync<string>("SELECT body::text FROM trips.outbox_events"),
            ["messages"] = await host.QueryAsync<string>("SELECT body::text FROM messaging.outbox_events"),
            ["channel"] = [.. riderChannel.All.Concat(driverChannel.All).Select(message => message.GetRawText())],
            ["kept answers"] = await host.QueryAsync<string>("SELECT body FROM trips.kept_answers"),
            ["audit entries"] = await host.QueryAsync<string>("SELECT entry::text FROM support.audit_entries AS entry WHERE action LIKE 'trips.%'"),
            ["errors"] = refusals,
        };
        Assert.All(places, place => Assert.True(place.Value.Count > 1, $"Nothing to read: {place.Key}"));
        Assert.Contains(places["log"], line => line.Contains("FROM trips.trips", StringComparison.Ordinal));
        // The output of a test is a log too, so it names the place and not what stands there.
        Assert.All(places, place => Assert.False(
            place.Value.Any(text => numbers.Any(number => text.Contains(number, StringComparison.Ordinal))), place.Key));

        async Task TakeAsync(AppUser user) =>
            Assert.Equal(AcceptOutcome.Done, await host.AcceptAsync(id, await host.AccountOfAsync(user), vehicle));

        Task<Answer> PayAsync() => driver.PostOnceAsync(
            $"{Address}/{id}/cash-payment", payment, new { received = new { amount = fare, currency = "SYP" } });

        async Task ReadAsync(bool hasNumbers)
        {
            foreach (var (reader, other) in new[] { (rider, 1), (driver, 0) })
            {
                foreach (var path in (string[])[$"{Address}/{id}", $"{Address}/current", Address])
                {
                    var found = (await reader.AskAsync(path)).Text.Contains(numbers[other], StringComparison.Ordinal);
                    Assert.Equal(hasNumbers && path != Address, found);
                    seen[other] += found ? 1 : 0;
                }
            }
        }

        static bool IsLast(ChannelClient channel) => channel.Events.Any(heard =>
            heard.GetProperty("type").GetString() == "TripStatusChanged" && heard.GetProperty("data").GetProperty("state").GetString() == "Cancelled");

        async Task<Answer> DoneAsync(Task<Answer> step)
        {
            var answer = await step;
            Assert.True(answer.Status == HttpStatusCode.OK, answer.Text);
            return answer;
        }

        async Task RefusedAsync(Task<Answer> step)
        {
            var answer = await step;
            Assert.True((int)answer.Status >= 400, answer.Text);
            refusals.Add(answer.Text);
        }
    }
}
