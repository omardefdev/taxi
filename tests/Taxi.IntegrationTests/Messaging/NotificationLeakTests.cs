using System.Net;
using Taxi.IntegrationTests.Catalog;
using Taxi.IntegrationTests.Dispatch;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Support;
using Taxi.IntegrationTests.Trips;
using Taxi.Modules.Dispatch.Application;
using Taxi.Modules.Messaging.Domain;
using Taxi.Shared.Catalog;
using Taxi.Shared.Messaging;
using Taxi.Shared.Staff;
using Taxi.Shared.Trips;

namespace Taxi.IntegrationTests.Messaging;

/// <summary>
/// AC-19-u: after every kind, with a push that is taken, one that is refused and one that is not answered, an SMS and a
/// change by staff, no text, no name, no number, no push token and no part of the key is where it does not belong.
/// </summary>
public sealed class NotificationLeakTests(DispatchServer fixture) : IClassFixture<DispatchServer>
{
    private const string RiderName = "Zqrider راكبة";
    private const string DriverFirstName = "Zqdriver";
    private const string DriverFamilyName = "Zqfamily سائق";
    private const string RiderToken = "zqphone-of-rider";
    private const string DriverToken = "zqphone-of-driver";
    private const string Written = "وصلت سيارة زقزوق إليك.";

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Nothing_of_a_notification_is_where_it_does_not_belong()
    {
        await using var fcm = await PlayedFcm.StartAsync();
        await using var host = await NoticeHost.StartAsync(fixture, configure: fcm.AddTo, playsPushes: false);
        var rider = await host.RiderAsync();
        Assert.Equal(HttpStatusCode.OK, (await rider.PatchAsync("/rider/profile", new { name = RiderName })).Status);
        var account = await host.AccountOfAsync(rider);
        await NoticeHost.BringTokenAsync(rider, RiderToken);
        await host.SetAsync("cfg.messaging.sms_events", "ntf.otp_code,ntf.account_deletion_code,ntf.trip_code_rider,ntf.driver_arrived_rider");
        await host.Search.CallAsync<INotificationTexts>(texts => texts.ChangeAsync(
            CatalogCalls.StaffWith(Permissions.Messaging.TemplateManage),
            NotificationKinds.DriverArrived.Key,
            new() { Arabic = Written, English = "Your car zqzq is here." },
            0,
            Cancellation));

        // A search without a driver.
        await host.Search.SearchAsync(account);
        await host.Search.AdvanceAsync(180);
        await host.Search.RoundAsync();
        await host.DeliverAsync();

        var driver = await host.DriverAsync();
        await host.Trips.QueryAsync<int>($"UPDATE identity.drivers SET name = '{DriverFirstName} {DriverFamilyName}' WHERE id = '{driver.Account}' RETURNING 1");
        await NoticeHost.BringTokenAsync(driver.User, DriverToken);

        // A ride: its pushes are taken, then one finds no phone and becomes an SMS, and one gets no answer.
        var trip = await host.Search.SearchAsync(account);
        await host.Search.RoundAsync();
        await host.DeliverAsync();
        await host.RoundAfterAsync(5);
        await host.AcceptAsync(trip, driver);
        await host.RoundAfterAsync(5);
        fcm.Reply = PlayedFcm.Refuse(404, "NOT_FOUND", "UNREGISTERED");
        await StepAsync(TripState.Arrived);
        await NoticeHost.BringTokenAsync(rider, RiderToken);
        await StepAsync(TripState.InProgress);
        fcm.Reply = PlayedMapService.Break();
        await StepAsync(TripState.AwaitingPayment);
        fcm.Reply = PlayedFcm.Refuse(400, "INVALID_ARGUMENT", namesField: true);
        await StepAsync(TripState.Completed);
        fcm.Reply = PlayedFcm.Taken;

        // One that its driver gives back, one that staff cancel, and one that waits for staff.
        trip = await host.AcceptedTripAsync(rider, driver);
        await host.GiveBackAsync(trip, driver);
        await host.CancelAsync(trip, TripActor.Rider(account), CancellationReason.RiderChangedMind);
        trip = await host.AcceptedTripAsync(rider, driver);
        await host.CancelAsync(trip, TripActor.Staff(Guid.NewGuid()), CancellationReason.AdminDuplicate);
        // The app of the rider is faster than his push.
        var read = await NoticeHost.TextsAsync(rider);
        await host.RoundAfterAsync(5);
        await TripRows.SearchAsync(host.Host, host.Now, mode: DispatchMode.Manual);
        await host.DeliverAsync();
        await host.Search.RoundAsync();
        await host.DeliverAsync();

        // The driver falls silent.
        await host.Search.SendAsync(driver);
        await host.Search.CallAsync<PresenceRound>(round => round.RunAsync(Cancellation));
        host.Clock.Advance(TimeSpan.FromSeconds(61));
        await host.Search.CallAsync<PresenceRound>(round => round.RunAsync(Cancellation));
        await host.DeliverAsync();
        await host.RoundAsync();
        await host.AssertNothingWaitsAsync();

        // Every kind that has a row, and each way that a push can go. A new kind has to come here too. The trip code has none.
        var rows = (await host.RowsAsync(account)).Concat(await host.RowsAsync(driver.Account)).ToList();
        Assert.Equal(
            NotificationKinds.All.Where(kind => kind.Reader is NotificationReader.Rider or NotificationReader.Driver && kind != NotificationKinds.TripCode).Select(kind => kind.Key).Order(StringComparer.Ordinal),
            rows.Select(row => row.Kind).Distinct().Order(StringComparer.Ordinal));
        foreach (var state in (PushState?[])[PushState.Taken, PushState.Impossible, PushState.Failed, PushState.Received])
        {
            Assert.True(rows.Exists(row => row.PushState == state), $"No push is {state}.");
        }

        Assert.Contains(rows, row => row.SmsAt is not null);
        var alert = Assert.Single(await host.MessagesAsync("TripNeedsAttention"));
        Assert.Contains("تحتاج إلى متابعة", alert.GetRawText(), StringComparison.Ordinal);
        Assert.Contains(read, text => text.Contains(DriverFirstName, StringComparison.Ordinal));

        var persons = (string[])[RiderName, DriverFirstName, DriverFamilyName, rider.Phone[4..], driver.User.Phone[4..], RiderToken, DriverToken];
        var texts = rows.SelectMany(row => (string?[])[row.TextArabic, row.TextEnglish, row.PushArabic, row.PushEnglish]).OfType<string>()
            .Concat(rider.Messages()).Concat(driver.User.Messages()).Distinct().ToList();
        var keys = (string[])
        [
            PlayedFcm.Project, PlayedFcm.KeyId, PlayedFcm.Email, "access-1", "PRIVATE KEY", .. fcm.KeyFile.Split("\\n")[1..4],
        ];
        Assert.Contains(texts, text => text == Written);
        Assert.Contains(texts, text => text.StartsWith("رمز التحقق: ", StringComparison.Ordinal));

        var lines = host.Trips.Catalog.Maps.Log.Lines;
        Assert.Contains(lines, line => line.Contains("INSERT INTO messaging.notifications", StringComparison.Ordinal));
        var events = new List<string>();
        foreach (var schema in await host.Trips.QueryAsync<string>("SELECT schemaname::text FROM pg_tables WHERE tablename = 'outbox_events'"))
        {
            events.AddRange(await host.Trips.QueryAsync<string>($"SELECT concat(type, ' ', body::text) FROM {schema}.outbox_events"));
        }

        // The texts of staff may stand in their own entry, and in it alone.
        var entries = events.Where(body => body.Contains("messaging.notification_text.changed", StringComparison.Ordinal)).ToList();
        Assert.Contains(Written, Assert.Single(entries), StringComparison.Ordinal);
        events.Remove(entries[0]);
        Assert.True(events.Count > 40, "There are not enough events to read.");
        AssertWithout("log", lines, [.. persons, .. texts, .. keys]);
        AssertWithout("events", events, [.. persons, .. texts, .. keys]);
        AssertWithout("entry", entries, [.. persons, .. texts.Where(text => text != Written && text != "Your car zqzq is here."), .. keys]);

        // Each column of the whole database that has one of them.
        Assert.Equal(["identity.push_tokens.value"], await ColumnsAsync(RiderToken));
        Assert.Equal(["identity.push_tokens.value"], await ColumnsAsync(DriverToken));
        Assert.Equal(["identity.riders.name"], await ColumnsAsync(RiderName));
        Assert.Equal(
            ["identity.drivers.name", "messaging.notifications.text_arabic", "messaging.notifications.text_english", "trips.trips.driver_first_name"],
            await ColumnsAsync(DriverFirstName));
        Assert.Equal(["identity.drivers.name"], await ColumnsAsync(DriverFamilyName));
        Assert.All(
            (await ColumnsAsync(rider.Phone[4..])).Concat(await ColumnsAsync(driver.User.Phone[4..])),
            column => Assert.StartsWith("identity.", column, StringComparison.Ordinal));
        foreach (var part in keys)
        {
            Assert.Empty(await ColumnsAsync(part));
        }

        // Nobody whom the push service sees has a name.
        Assert.True(fcm.Pushes.Count > 6, "There are not enough pushes to read.");
        var pushes = fcm.Pushes.Select(push => System.Text.RegularExpressions.Regex.Unescape(push.Message.GetRawText())).ToList();
        AssertWithout("pushes", pushes, [RiderName, DriverFirstName, DriverFamilyName, rider.Phone[4..], driver.User.Phone[4..], "33.05", "36.05"]);

        async Task StepAsync(TripState state)
        {
            host.PassSecond();
            await host.Trips.MoveAsync(trip, state, driver.Account);
            await host.DeliverAsync();
            await host.RoundAfterAsync(5);
        }

        async Task<List<string>> ColumnsAsync(string part)
        {
            var found = new List<string>();
            foreach (var table in await host.Trips.QueryAsync<string>(
                "SELECT concat(schemaname, '.', tablename) FROM pg_tables WHERE schemaname NOT IN ('pg_catalog', 'information_schema', 'public')"))
            {
                found.AddRange(await host.Trips.QueryAsync<string>(
                    $"SELECT DISTINCT concat('{table}.', field.key) FROM {table} AS kept, jsonb_each_text(to_jsonb(kept)) AS field WHERE strpos(field.value, '{part}') > 0"));
            }

            return [.. found.Order(StringComparer.Ordinal)];
        }
    }

    private static void AssertWithout(string name, IReadOnlyList<string> lines, IReadOnlyList<string> parts) => Assert.All(parts, part =>
        Assert.False(lines.Any(line => line.Contains(part, StringComparison.OrdinalIgnoreCase)), $"{name}: {part}"));
}
