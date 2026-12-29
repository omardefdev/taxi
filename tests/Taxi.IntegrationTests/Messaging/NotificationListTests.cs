using System.Net;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Dispatch;
using Taxi.IntegrationTests.Events;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Realtime;
using Taxi.IntegrationTests.Trips;
using Taxi.Modules.Messaging.Domain;
using Taxi.Shared.Catalog;
using Taxi.Shared.Requests;
using Taxi.Shared.Trips;

namespace Taxi.IntegrationTests.Messaging;

/// <summary>AC-19-g and AC-19-h: the lists of a rider and of a driver (PLAN-19 sections 3.5 and 3.6).</summary>
public sealed class NotificationListTests(DispatchServer fixture) : IClassFixture<DispatchServer>, IAsyncLifetime
{
    private NoticeHost _host = null!;

    public async ValueTask InitializeAsync() => _host = await NoticeHost.StartAsync(fixture);

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    [Theory]
    [InlineData("rider")]
    [InlineData("driver")]
    public async Task Three_pages_have_each_notification_once_also_when_a_new_one_comes_between(string app)
    {
        var (user, account, kind) = await UserAsync(app);
        var ids = (await _host.FillAsync(account, kind, 45)).Reverse().ToList();

        var first = await NoticeHost.ListAsync(user);
        var late = Assert.Single(await _host.FillAsync(account, kind, 1));
        var second = await NoticeHost.ListAsync(user, "?cursor=" + CursorOf(first));
        var third = await NoticeHost.ListAsync(user, "?cursor=" + CursorOf(second));

        Assert.Equal([20, 20, 5], new[] { first, second, third }.Select(page => IdsOf(page).Count));
        Assert.Equal(ids, new[] { first, second, third }.SelectMany(IdsOf));
        Assert.Null(CursorOf(third));
        Assert.Equal([45, 46, 46], new[] { first, second, third }.Select(UnreadOf));
        Assert.Equal([late, .. ids.Take(19)], IdsOf(await NoticeHost.ListAsync(user)));
        // A whole list that just fits has no next part.
        var all = await NoticeHost.ListAsync(user, "?limit=46");
        Assert.Equal((46, (string?)null), (IdsOf(all).Count, CursorOf(all)));
    }

    [Fact]
    public async Task An_item_has_its_text_in_the_language_of_the_request()
    {
        var rider = await _host.RiderAsync();
        var driver = await _host.DriverAsync();
        var trip = await _host.AcceptedTripAsync(rider, driver);
        var row = await _host.RowAsync(await _host.AccountOfAsync(rider));

        var arabic = Assert.Single((await NoticeHost.ListAsync(rider)).GetProperty("items").EnumerateArray());
        rider.Language = "en";
        var english = Assert.Single((await NoticeHost.ListAsync(rider)).GetProperty("items").EnumerateArray());

        Assert.Equal("قبِل السائق سامر حداد رحلتك، ويصل خلال 4 دقائق.", arabic.GetProperty("text").GetString());
        Assert.Equal("Your driver سامر حداد accepted your trip and arrives in 4 minutes.", english.GetProperty("text").GetString());
        Assert.Equal(["id", "isRead", "kind", "occurredAt", "text", "tripId"], english.EnumerateObject().Select(member => member.Name).Order(StringComparer.Ordinal));
        Assert.Equal(
            (row.Id, "ntf.trip_accepted_rider", trip, _host.Now, false),
            (english.GetProperty("id").GetGuid(), english.GetProperty("kind").GetString(), english.GetProperty("tripId").GetGuid(),
                english.GetProperty("occurredAt").GetDateTimeOffset(), english.GetProperty("isRead").GetBoolean()));
    }

    [Theory]
    [InlineData("rider")]
    [InlineData("driver")]
    public async Task Reading_up_to_one_leaves_a_newer_one_unread(string app)
    {
        var (user, account, kind) = await UserAsync(app);
        var ids = await _host.FillAsync(account, kind, 5);
        var read = NoticeHost.PathOf(user) + "/read";

        Assert.Equal("""{"unreadCount":2}""", (await user.PostAsync(read, new { upTo = ids[2] })).Text);
        var at = (await _host.RowsAsync(account))[0].ReadAt;
        Assert.Equal(_host.Now, at);
        Assert.Equal([false, false, true, true, true], ReadOf(await NoticeHost.ListAsync(user)));

        // An older one afterwards takes nothing back, and a second time changes no moment.
        _host.PassSecond();
        Assert.Equal("""{"unreadCount":2}""", (await user.PostAsync(read, new { upTo = ids[0] })).Text);
        Assert.Equal("""{"unreadCount":0}""", (await user.PostAsync(read, new { upTo = ids[4] })).Text);
        Assert.Equal([at, at, at, _host.Now, _host.Now], (await _host.RowsAsync(account)).Select(row => row.ReadAt));
        await _host.FillAsync(account, kind, 1);
        Assert.Equal(1, UnreadOf(await NoticeHost.ListAsync(user)));
    }

    [Fact]
    public async Task The_notification_of_somebody_else_does_not_exist()
    {
        var rider = await _host.RiderAsync();
        // A driver with the same phone number is another person for the server.
        var driver = await fixture.Apps.DriverAsync(rider.Phone);
        driver.Host = _host.Host;
        await driver.EnterAsync();
        var (other, account, kind) = await UserAsync("rider");
        var ofRider = Assert.Single(await _host.FillAsync(await _host.AccountOfAsync(rider), AccountKind.Rider, 1));
        var ofDriver = Assert.Single(await _host.FillAsync(await _host.AccountOfAsync(driver), AccountKind.Driver, 1));
        var ofOther = Assert.Single(await _host.FillAsync(account, kind, 1));

        foreach (var (user, id) in new[] { (rider, ofOther), (rider, ofDriver), (driver, ofRider), (other, ofRider), (rider, Guid.NewGuid()) })
        {
            Assert.Equal("404 common.not_found", AppUser.Short(await user.PostAsync(NoticeHost.PathOf(user) + "/read", new { upTo = id })));
        }

        Assert.Equal([ofRider], IdsOf(await NoticeHost.ListAsync(rider)));
        Assert.Equal([ofDriver], IdsOf(await NoticeHost.ListAsync(driver)));
        Assert.Equal(1, UnreadOf(await NoticeHost.ListAsync(rider)));
        // The place in the list of somebody else is only a moment. It shows nothing of him.
        var cursor = Taxi.Shared.Api.CursorRequest.Encode(ofOther);
        Assert.Equal([ofRider], IdsOf(await NoticeHost.ListAsync(rider, "?cursor=" + cursor)));
        Assert.Equal(["body: malformed"], (await rider.PostAsync("/rider/notifications/read", new { })).FieldErrors());
    }

    [Fact]
    public async Task Each_path_knows_its_own_kind_of_account_alone()
    {
        var (rider, driver) = (await _host.RiderAsync(), await _host.DriverAsync());
        Assert.Equal(("200", "404 common.not_found"), (await rider.TryAsync("/rider/notifications"), await rider.TryAsync("/driver/notifications")));
        Assert.Equal(("200", "404 common.not_found"), (await driver.User.TryAsync("/driver/notifications"), await driver.User.TryAsync("/rider/notifications")));

        var stranger = fixture.Apps.Rider();
        stranger.Host = _host.Host;
        foreach (var path in (string[])["/rider/notifications", "/driver/notifications"])
        {
            Assert.Equal("401 identity.session_expired", await stranger.TryAsync(path));
            Assert.Equal("401 identity.session_expired", AppUser.Short(await stranger.PostAsync(path + "/read", new { upTo = Guid.NewGuid() })));
        }

        await stranger.SignInAsync();
        Assert.Equal("403 identity.consent_required", await stranger.TryAsync("/rider/notifications"));
    }

    [Theory]
    [InlineData("?limit=0", "limit: out_of_range")]
    [InlineData("?limit=101", "limit: out_of_range")]
    [InlineData("?cursor=abc", "cursor: malformed")]
    [InlineData("?cursor=!!!!!!!!!!!!!!!!!!!!!!", "cursor: malformed")]
    [InlineData("?cursor=AAAAAAAAAAAAAAAAAAAAAB", "cursor: malformed")]
    [InlineData("?limit=0&cursor=2", "cursor: malformed, limit: out_of_range")]
    public async Task A_part_that_nobody_can_read_is_refused(string query, string errors)
    {
        var answer = await (await _host.RiderAsync()).AskAsync("/rider/notifications" + query);

        Assert.Equal("400 common.validation_failed", AppUser.Short(answer));
        Assert.Equal(errors, string.Join(", ", answer.FieldErrors().Order(StringComparer.Ordinal)));
    }

    /// <summary>What an app reads it has received, and only that. A reading without anything new writes nothing.</summary>
    [Fact]
    public async Task A_reading_receives_what_it_gives()
    {
        var rider = await _host.RiderAsync();
        var account = await _host.AccountOfAsync(rider);
        var driver = await _host.DriverAsync();
        var trip = await _host.AcceptedTripAsync(rider, driver);
        await _host.MoveAsync(trip, TripState.Arrived, driver);

        await NoticeHost.ListAsync(rider, "?limit=1");
        var rows = await _host.RowsAsync(account);
        Assert.Equal([PushState.Waiting, PushState.Received], rows.Select(row => row.PushState!.Value));
        Assert.Equal([null, _host.Now], rows.Select(row => row.ReceivedAt));
        Assert.All(rows, row => Assert.Null(row.ReadAt));

        _host.PassSecond();
        await NoticeHost.ListAsync(rider);
        var before = await VersionsAsync();
        _host.PassSecond();
        await NoticeHost.ListAsync(rider);
        Assert.Equal(before, await VersionsAsync());
        Assert.Equal([1, 2], (await _host.RowsAsync(account)).Select(row => (int)Math.Round((_host.Now - row.ReceivedAt!.Value).TotalSeconds)));

        Task<List<string>> VersionsAsync() => _host.Trips.QueryAsync<string>("SELECT xmin::text FROM messaging.notifications ORDER BY id");
    }

    [Fact]
    public async Task An_offer_stands_in_no_list_and_counts_nowhere()
    {
        var driver = await _host.DriverAsync();
        await _host.Search.SearchAsync();
        await _host.Search.RoundAsync();
        await _host.DeliverAsync();
        var row = await _host.RowAsync(driver.Account);

        var list = await NoticeHost.ListAsync(driver.User);

        Assert.Equal("ntf.offer_new_driver", row.Kind);
        Assert.Equal((0, 0), (IdsOf(list).Count, UnreadOf(list)));
        Assert.Equal("404 common.not_found", AppUser.Short(await driver.User.PostAsync("/driver/notifications/read", new { upTo = row.Id })));
    }

    /// <summary>F-12/AC-1 at the server, with a server that works by itself.</summary>
    [Fact]
    public async Task An_app_that_is_connected_hears_of_a_step_within_two_seconds()
    {
        await using var host = await TripHost.StartAsync(fixture.Apps);
        var (rider, driver) = (await host.RiderAsync(), await host.DriverAsync());
        var trip = await host.SearchAsync(rider);
        await using var channel = await ChannelClient.OfAsync(rider);
        await using var ofDriver = await ChannelClient.OfAsync(driver);
        var vehicle = await host.AddVehicleAsync();

        var watch = System.Diagnostics.Stopwatch.StartNew();
        await host.AcceptAsync(trip, await host.AccountOfAsync(driver), vehicle);
        await EventHost.WaitUntilAsync(() => News().Count > 0);
        watch.Stop();
        TestContext.Current.SendDiagnosticMessage($"NotificationCreated came after {watch.ElapsedMilliseconds} ms");

        Assert.InRange(watch.Elapsed, TimeSpan.Zero, TimeSpan.FromSeconds(2));
        var message = Assert.Single(News());
        var data = message.GetProperty("data");
        Assert.Equal(["kind", "notificationId", "tripId"], data.EnumerateObject().Select(member => member.Name).Order(StringComparer.Ordinal));
        Assert.Equal(("ntf.trip_accepted_rider", trip), (data.GetProperty("kind").GetString(), data.GetProperty("tripId").GetGuid()));
        var list = await NoticeHost.ListAsync(rider);
        Assert.Equal([data.GetProperty("notificationId").GetGuid()], IdsOf(list));
        Assert.Equal((1, false), (UnreadOf(list), Assert.Single(ReadOf(list))));
        Assert.DoesNotContain(ofDriver.Events, envelope => envelope.GetProperty("type").GetString() == "NotificationCreated");

        List<JsonElement> News() => [.. channel.Events.Where(envelope => envelope.GetProperty("type").GetString() == "NotificationCreated")];
    }

    private async Task<(AppUser User, Guid Account, AccountKind Kind)> UserAsync(string app)
    {
        var user = app == "rider" ? await _host.RiderAsync() : (await _host.DriverAsync()).User;
        return (user, await _host.AccountOfAsync(user), app == "rider" ? AccountKind.Rider : AccountKind.Driver);
    }

    private static IReadOnlyList<Guid> IdsOf(JsonElement page) =>
        [.. page.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("id").GetGuid())];

    private static IEnumerable<bool> ReadOf(JsonElement page) =>
        page.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("isRead").GetBoolean());

    private static string? CursorOf(JsonElement page) => page.GetProperty("nextCursor").GetString();

    private static int UnreadOf(JsonElement page) => page.GetProperty("unreadCount").GetInt32();
}
