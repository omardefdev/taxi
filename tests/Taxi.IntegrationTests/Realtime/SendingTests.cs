using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Events;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Panel;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Identity.Application;
using Taxi.Modules.Identity.Domain;
using Taxi.Shared.Realtime;
using Taxi.Shared.Requests;
using Taxi.Shared.Staff;

namespace Taxi.IntegrationTests.Realtime;

/// <summary>The two ways of sending: with a change, and at once (AC-08-e, AC-08-f).</summary>
public sealed class SendingTests(RealtimeServer server) : IClassFixture<RealtimeServer>
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    private IdentityServer Apps => server.Apps;

    // With a change

    [Theory]
    [InlineData("rider")]
    [InlineData("driver")]
    public async Task A_message_with_a_change_reaches_every_connection_of_the_account_and_no_other_one(string app)
    {
        var user = await UserAsync(app);
        var other = await UserAsync(app);
        await using var first = await ChannelClient.OfAsync(user);
        await using var second = await ChannelClient.OfAsync(user);
        await using var ofOther = await ChannelClient.OfAsync(other);
        var trip = Guid.NewGuid();

        await ChangeAsync(await ReceiverOfAsync(user), RealtimeSubject.Trip(trip, 7), new ProbeNews("yours"));
        await first.WaitForAsync("yours");
        await second.WaitForAsync("yours");
        await ChangeAsync(await ReceiverOfAsync(other), RealtimeSubject.Trip(trip, 8), new ProbeNews("of the other"));
        await ofOther.WaitForAsync("of the other");

        Assert.Equal(["of the other"], ofOther.Notes);
        Assert.Equal(["yours"], first.Notes);
        var envelope = Assert.Single(first.Events);
        Assert.Equal(
            ["eventId", "type", "version", "occurredAt", "tripId", "sequence", "data"],
            envelope.EnumerateObject().Select(member => member.Name));
        Assert.Equal(7, envelope.GetProperty("eventId").GetGuid().Version);
        Assert.Equal(("ProbeNews", 3), (envelope.GetProperty("type").GetString(), envelope.GetProperty("version").GetInt32()));
        Assert.EndsWith("Z", envelope.GetProperty("occurredAt").GetString(), StringComparison.Ordinal);
        Assert.Equal((trip, 7L), (envelope.GetProperty("tripId").GetGuid(), envelope.GetProperty("sequence").GetInt64()));
        Assert.Equal("""{"note":"yours"}""", envelope.GetProperty("data").GetRawText());
    }

    [Fact]
    public async Task A_rider_and_a_driver_with_one_identifier_would_still_be_two_receivers()
    {
        var driver = await UserAsync("driver");
        await using var channel = await ChannelClient.OfAsync(driver);
        var account = await Apps.AccountOfAsync(driver);

        await RealtimeServer.SendNowAsync(Apps.Host, RealtimeReceiver.Rider(account), new ProbeNews("for a rider"));
        await RealtimeServer.SendNowAsync(Apps.Host, RealtimeReceiver.Driver(account), new ProbeNews("for the driver"));

        await channel.WaitForAsync("for the driver");
        Assert.Equal(["for the driver"], channel.Notes);
    }

    [Fact]
    public async Task A_message_exists_exactly_when_its_change_exists()
    {
        var rider = await UserAsync("rider");
        await using var channel = await ChannelClient.OfAsync(rider);
        var receiver = await ReceiverOfAsync(rider);
        var kept = Guid.NewGuid();
        var lost = Guid.NewGuid();

        await ChangeAsync(receiver, RealtimeSubject.Record("probe", kept, 1), new ProbeNews("kept"), device: kept);
        await Assert.ThrowsAsync<NotSupportedException>(() => ChangeAsync(
            receiver, RealtimeSubject.Record("probe", lost, 1), new ProbeNews("lost"), device: lost, () => throw new NotSupportedException()));
        // The database refuses a second device with the same identifier.
        await Assert.ThrowsAsync<DbUpdateException>(() => ChangeAsync(
            receiver, RealtimeSubject.Record("probe", lost, 1), new ProbeNews("refused"), device: kept));
        await ChangeAsync(receiver, RealtimeSubject.Record("probe", kept, 2), new ProbeNews("last"));

        await channel.WaitForAsync("last");
        Assert.Equal(["kept", "last"], channel.Notes);
        Assert.Equal([1L], await DevicesAsync(kept));
        Assert.Equal([0L], await DevicesAsync(lost));
        Assert.Equal(["1", "2"], await Apps.QueryAsync<string>($"SELECT sequence::text {MessagesAbout(kept)} ORDER BY sequence"));
        Assert.Empty(await Apps.QueryAsync<string>($"SELECT sequence::text {MessagesAbout(lost)}"));
    }

    [Fact]
    public async Task Messages_of_one_key_arrive_in_their_order()
    {
        var rider = await UserAsync("rider");
        await using var channel = await ChannelClient.OfAsync(rider);
        var receiver = await ReceiverOfAsync(rider);
        var trip = Guid.NewGuid();

        // One save, with the last one first.
        await CallAsync(async services =>
        {
            var sender = services.GetRequiredService<IRealtimeSender>();
            for (var number = 20; number > 0; number--)
            {
                sender.SendWithChange(receiver, RealtimeSubject.Trip(trip, number), new ProbeNews($"{number}"));
            }

            await Task.CompletedTask;
        });

        await channel.WaitForAsync("20");
        Assert.Equal(Enumerable.Range(1, 20).Select(number => $"{number}"), channel.Notes);
    }

    [Fact]
    public async Task A_second_delivery_has_the_same_identifier()
    {
        var rider = await UserAsync("rider");
        await using var channel = await ChannelClient.OfAsync(rider);
        var trip = Guid.NewGuid();
        await ChangeAsync(await ReceiverOfAsync(rider), RealtimeSubject.Trip(trip, 1), new ProbeNews("again"));
        await WaitForDeliveryAsync(trip);

        // As after a server that ended before it could note the first one. The dispatcher looks again by itself.
        await Apps.QueryAsync<Guid>(
            $"UPDATE identity.outbox_events SET handled_at = NULL, completed_handlers = array[]::text[] WHERE ordering_key = 'trip {trip}' RETURNING id");

        await EventHost.WaitUntilAsync(() => channel.Events.Count == 2);
        Assert.Single(channel.Events.Select(envelope => envelope.GetRawText()).Distinct());
        Assert.Equal(
            await Apps.QueryAsync<Guid>($"SELECT id FROM identity.outbox_events WHERE ordering_key = 'trip {trip}'"),
            channel.Events.Select(envelope => envelope.GetProperty("eventId").GetGuid()).Distinct());
    }

    [Fact]
    public async Task A_receiver_without_a_connection_is_no_failure()
    {
        var rider = await UserAsync("rider");
        var trip = Guid.NewGuid();
        await ChangeAsync(await ReceiverOfAsync(rider), RealtimeSubject.Trip(trip, 1), new ProbeNews("to nobody"));

        await WaitForDeliveryAsync(trip);

        Assert.Equal([0], await Apps.QueryAsync<int>($"SELECT attempts FROM identity.outbox_events WHERE ordering_key = 'trip {trip}'"));
        // It is not kept for the next connection. The app reads the state when it connects.
        await using var channel = await ChannelClient.OfAsync(rider);
        await RealtimeServer.SendNowAsync(Apps.Host, await ReceiverOfAsync(rider), new ProbeNews("later"));
        await channel.WaitForAsync("later");
        Assert.Equal(["later"], channel.Notes);
    }

    [Fact]
    public async Task Staff_receive_a_message_with_a_change_only_with_the_permission()
    {
        var staff = server.Staff;
        await using var ofAuditor = await ChannelClient.OfAsync(staff.Host, await BrowserAsync("Auditor"));
        await using var ofAdministrator = await ChannelClient.OfAsync(staff.Host, await BrowserAsync("SystemAdmin"));

        await staff.CallAsync<IChannelTest>(service => service.SendAsync(
            RealtimeReceiver.StaffWith(Permissions.Identity.RoleManage), "for administrators", Cancellation));
        await ofAdministrator.WaitForAsync("for administrators");
        await staff.CallAsync<IChannelTest>(service => service.SendAsync(
            RealtimeReceiver.StaffWith(Permissions.Support.AuditView), "for auditors", Cancellation));

        await ofAuditor.WaitForAsync("for auditors");
        await ofAdministrator.WaitForAsync("for auditors");
        Assert.Equal(["for auditors"], ofAuditor.Notes);
        Assert.Equal(["for administrators", "for auditors"], ofAdministrator.Notes);
    }

    // At once

    [Fact]
    public async Task A_message_at_once_reaches_the_open_connections_and_leaves_no_row()
    {
        var rider = await UserAsync("rider");
        await using var first = await ChannelClient.OfAsync(rider);
        await using var second = await ChannelClient.OfAsync(rider);
        var code = $"code-{Guid.NewGuid():N}";
        var rows = await RowsAsync();

        await RealtimeServer.SendNowAsync(Apps.Host, await ReceiverOfAsync(rider), new ProbeSecret(code), sequence: 5);

        await EventHost.WaitUntilAsync(() => first.Events.Count == 1 && second.Events.Count == 1);
        var envelope = Assert.Single(first.Events);
        Assert.Equal($$"""{"code":"{{code}}"}""", envelope.GetProperty("data").GetRawText());
        Assert.Equal((JsonValueKind.Null, 5L), (envelope.GetProperty("tripId").ValueKind, envelope.GetProperty("sequence").GetInt64()));
        Assert.Equal(envelope.GetRawText(), Assert.Single(second.Events).GetRawText());
        Assert.Equal(rows, await RowsAsync());
    }

    [Fact]
    public async Task A_secret_never_goes_through_the_outbox()
    {
        var receiver = RealtimeReceiver.Rider(Guid.NewGuid());

        var refusal = await Assert.ThrowsAsync<InvalidOperationException>(
            () => ChangeAsync(receiver, RealtimeSubject.Trip(Guid.NewGuid(), 1), new ProbeSecret("1234")));

        Assert.Equal("ProbeSecret holds a secret, and an event is stored. Send it at once.", refusal.Message);
    }

    // Mistakes in the code

    [Fact]
    public async Task An_event_goes_only_where_a_client_knows_it()
    {
        var subject = RealtimeSubject.Trip(Guid.NewGuid(), 1);

        await Assert.ThrowsAsync<InvalidOperationException>(() => ChangeAsync(RealtimeReceiver.Rider(Guid.NewGuid()), subject, new ForgottenNews()));
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => RealtimeServer.SendNowAsync(Apps.Host, RealtimeReceiver.Driver(Guid.NewGuid()), new ProbeSecret("1234")));
        Assert.Throws<ArgumentException>(() => RealtimeReceiver.StaffWith("perm.nothing"));
    }

    private async Task<AppUser> UserAsync(string app) =>
        await (app == "rider" ? Apps.Rider() : await Apps.DriverAsync()).EnterAsync();

    private async Task<Browser> BrowserAsync(string role) =>
        Browser.Of(server.Staff.Host, (await server.Staff.SignInAsync(await server.Staff.JoinAsync(role)))!.Value);

    private async Task<RealtimeReceiver> ReceiverOfAsync(AppUser user)
    {
        var account = await Apps.AccountOfAsync(user);
        return user.IsRider ? RealtimeReceiver.Rider(account) : RealtimeReceiver.Driver(account);
    }

    /// <summary>A change of the module Identity with its message: a new device of somebody.</summary>
    private Task ChangeAsync<T>(RealtimeReceiver receiver, RealtimeSubject subject, T data, Guid? device = null, Action? last = null)
        where T : IRealtimeEvent => CallAsync(services =>
        {
            services.GetRequiredService<ISessionStore>().Add(
                Device.Create(AccountKind.Rider, Owner, device ?? Guid.NewGuid(), Apps.Clock.GetUtcNow()));
            services.GetRequiredService<IRealtimeSender>().SendWithChange(receiver, subject, data);
            last?.Invoke();
            return Task.CompletedTask;
        });

    private static readonly Guid Owner = Guid.NewGuid();

    /// <summary>One step of the module, in one transaction.</summary>
    private async Task CallAsync(Func<IServiceProvider, Task> step)
    {
        await using var scope = Apps.Host.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IUnitOfWork>().RunAsync<bool>(
            null,
            async () =>
            {
                await step(scope.ServiceProvider);
                return true;
            },
            Cancellation);
    }

    private Task<List<long>> DevicesAsync(Guid device) =>
        Apps.QueryAsync<long>($"SELECT count(*) FROM identity.devices WHERE app_device_id = '{device}'");

    private static string MessagesAbout(Guid record) =>
        $"FROM identity.outbox_events WHERE type = 'identity.realtime_message.sent.v1' AND ordering_key = 'probe {record}'";

    private Task WaitForDeliveryAsync(Guid trip) => EventHost.WaitUntilAsync(async () =>
        await Apps.QueryAsync<bool>($"SELECT handled_at IS NOT NULL FROM identity.outbox_events WHERE ordering_key = 'trip {trip}'") is [true]);

    /// <summary>The number of rows of every table of every module.</summary>
    private async Task<List<string>> RowsAsync()
    {
        var tables = await Apps.QueryAsync<string>(
            "SELECT table_schema || '.' || table_name FROM information_schema.tables WHERE table_schema IN ('identity', 'messaging', 'admin', 'support') ORDER BY 1");
        Assert.Contains("messaging.outbox_events", tables);
        var rows = new List<string>();
        foreach (var table in tables)
        {
            rows.Add($"{table} {Assert.Single(await Apps.QueryAsync<long>($"SELECT count(*) FROM {table}"))}");
        }

        return rows;
    }
}
