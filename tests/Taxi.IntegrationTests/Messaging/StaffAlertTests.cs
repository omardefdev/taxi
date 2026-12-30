using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Events;
using Taxi.IntegrationTests.Panel;
using Taxi.IntegrationTests.Realtime;
using Taxi.IntegrationTests.Staff;
using Taxi.IntegrationTests.Support;
using Taxi.IntegrationTests.Trips;
using Taxi.Modules.Dispatch.Application;
using Taxi.Modules.Identity.Application;
using Taxi.Modules.Trips.Application;
using Taxi.Modules.Trips.Domain;
using Taxi.Modules.Trips.Infrastructure;
using Taxi.Shared.Catalog;
using Taxi.Shared.Errors;
using Taxi.Shared.Events;
using Taxi.Shared.Messaging;
using Taxi.Shared.Staff;
using Taxi.Shared.Trips;

namespace Taxi.IntegrationTests.Messaging;

/// <summary>AC-19-p: who hears that a trip needs somebody, and what the alert says (PLAN-19 section 3.13).</summary>
public sealed class StaffAlertTests(StaffServer server) : IClassFixture<StaffServer>
{
    private const string Alert = "TripNeedsAttention";

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    private TaxiHost Host => server.Host;

    /// <summary>C-02/AC-6 and F-09/AC-5 at the message, and the other five reasons.</summary>
    [Fact]
    public async Task Each_reason_reaches_the_two_roles_that_assign_trips_once_and_nobody_else()
    {
        // The clock moves by 32 minutes here. After 30 without a request the server ends a session, and its look, which comes
        // every ten seconds of real time, closes the connection: on a slow computer before the last alert.
        await server.ChangeSettingAsync(AuthSettings.StaffIdleMinutes, "120");
        var channels = new Dictionary<string, ChannelClient>(StringComparer.Ordinal);
        try
        {
            foreach (var (role, _) in RoleTable.Roles)
            {
                var session = await server.SignInAsync(await server.JoinAsync(role));
                channels.Add(role, await ChannelClient.OfAsync(Host, Browser.Of(Host, session!.Value)));
            }

            var may = channels.Keys.Where(role => RoleTable.Of(role).Contains(Permissions.Dispatch.TripAssign)).ToList();
            Assert.Equal(2, may.Count);

            var expected = new List<string>
            {
                await TellAsync(await ManualAsync(), TripAlertReason.AssignmentNeeded, "بانتظار إسناد سائق", "it waits for a driver to be assigned"),
                await TellAsync(await NoShowAsync(), TripAlertReason.RiderNoShow, "أبلغ السائق أن الزبون لم يحضر", "the driver reported that the rider did not show up"),
                await TellAsync(await UnpaidAsync(), TripAlertReason.PaymentNotConfirmed, "لم يؤكد السائق استلام النقد", "the driver did not confirm the cash"),
                await TellAsync(await SilentAsync(), TripAlertReason.SignalLost, "انقطع موقع السائق", "the location of the driver is lost"),
                await TellAsync(await LockedAsync(), TripAlertReason.CodeLocked, "رمز الرحلة مقفل ويلزم رمز جديد", "the trip code is locked and a new one is needed"),
                await TellAsync(await EndedAsync(TripAttention.FareDifference), TripAlertReason.FareDifference, "الأجرة النهائية بعيدة عن التقديرية", "the final fare is far from the estimated fare"),
                await TellAsync(await EndedAsync(TripAttention.NoUsablePoints), TripAlertReason.NoUsablePoints, "لا نقاط موقع صالحة للرحلة", "it has no usable location points"),
            };
            await EventHost.WaitUntilAsync(() => may.TrueForAll(role => AlertsOf(channels[role]).Count >= expected.Count));

            // Every event comes once more, and the inbox knows it.
            await server.QueryAsync<int>(
                "UPDATE trips.outbox_events SET handled_at = NULL, completed_handlers = ARRAY[]::text[] WHERE type = 'trips.trip.attention_needed.v1' RETURNING 1");
            await server.QueryAsync<int>(
                "UPDATE dispatch.outbox_events SET handled_at = NULL, completed_handlers = ARRAY[]::text[] WHERE type = 'dispatch.trip.assignment_needed.v1' RETURNING 1");
            await UntilHandledAsync();

            foreach (var (role, channel) in channels)
            {
                // A connection that is closed would hear nothing either.
                Assert.True(channel.IsOpen);
                Assert.Equal(may.Contains(role) ? expected : [], AlertsOf(channel).Select(Write));
            }

            // Nothing of it is kept but the messages that went out.
            Assert.Equal([0L], await server.QueryAsync<long>("SELECT count(*) FROM messaging.notifications WHERE kind LIKE '%attention%'"));
            Assert.Equal([7L], await server.QueryAsync<long>(
                $"SELECT count(*) FROM messaging.outbox_events JOIN trips.trips trip ON trip.id::text = body -> 'data' ->> 'tripId' WHERE body ->> 'type' = '{Alert}'"));
        }
        finally
        {
            foreach (var channel in channels.Values)
            {
                await channel.DisposeAsync();
            }
        }
    }

    [Fact]
    public async Task An_alert_without_the_number_of_its_trip_says_the_rest()
    {
        // No trip has this number, so nobody can say it.
        var trip = Guid.NewGuid();
        await server.CallAsync<IServiceProvider>(async services =>
        {
            services.GetRequiredService<IEventPublisher>().Publish(new TripAttentionNeeded(trip, TripAttention.SignalLost), trip.ToString(), 1);
            await services.GetRequiredService<TripsDbContext>().SaveChangesAsync(Cancellation);
        });
        await UntilHandledAsync();

        var data = JsonDocument.Parse(Assert.Single(await server.QueryAsync<string>(
            $"SELECT (body -> 'data')::text FROM messaging.outbox_events WHERE body ->> 'type' = '{Alert}' AND body -> 'data' ->> 'tripId' = '{trip}'"))).RootElement;

        Assert.Equal(JsonValueKind.Null, data.GetProperty("tripNumber").ValueKind);
        Assert.Equal("الرحلة تحتاج إلى متابعة: انقطع موقع السائق.", data.GetProperty("text").GetProperty("arabic").GetString());
        Assert.Equal("Trip needs attention: the location of the driver is lost.", data.GetProperty("text").GetProperty("english").GetString());
    }

    /// <summary>The alert as it should be, in one line.</summary>
    private async Task<string> TellAsync(Guid trip, TripAlertReason reason, string arabic, string english)
    {
        await EventHost.WaitUntilAsync(async () => (await server.QueryAsync<long>(
            $"SELECT count(*) FROM messaging.outbox_events WHERE body ->> 'type' = '{Alert}' AND body -> 'data' ->> 'tripId' = '{trip}'"))[0] == 1);
        var number = Assert.Single(await server.QueryAsync<long>($"SELECT number FROM trips.trips WHERE id = '{trip}'"));
        return $"{trip} {number} {reason} الرحلة {number} تحتاج إلى متابعة: {arabic}. Trip {number} needs attention: {english}.";
    }

    private async Task<Guid> ManualAsync()
    {
        var trip = await TripRows.SearchAsync(Host, server.Clock.GetUtcNow(), mode: DispatchMode.Manual);
        await EventHost.WaitUntilAsync(async () =>
            (await server.QueryAsync<long>($"SELECT count(*) FROM dispatch.searches WHERE trip_id = '{trip}'"))[0] == 1);
        await server.CallAsync<SearchRound>(round => round.RunAsync(Cancellation));
        return trip;
    }

    private async Task<Guid> NoShowAsync()
    {
        var (trip, driver) = await TripAsync(TripState.Arrived);
        server.Clock.Advance(TimeSpan.FromMinutes(10));
        await TripRows.TakeAsync(Host, trip, new ReportNoShowAct { Actor = TripActor.Driver(driver), At = server.Clock.GetUtcNow() });
        // It is over, so that no later round finds its driver silent.
        await TripRows.TakeAsync(Host, trip, new CancelAct
        {
            Actor = TripActor.Staff(Guid.NewGuid()),
            At = server.Clock.GetUtcNow(),
            Reason = CancellationReason.AdminRiderNoShow,
        });
        return trip;
    }

    private async Task<Guid> UnpaidAsync()
    {
        var (trip, _) = await TripAsync(TripState.AwaitingPayment);
        server.Clock.Advance(TimeSpan.FromMinutes(16));
        await server.CallAsync<LatePayments>(round => round.RunAsync(Cancellation));
        return trip;
    }

    private async Task<Guid> SilentAsync()
    {
        var (trip, _) = await TripAsync(TripState.Accepted);
        server.Clock.Advance(TimeSpan.FromMinutes(6));
        await server.CallAsync<LostSignals>(round => round.RunAsync(Cancellation));
        return trip;
    }

    private async Task<Guid> LockedAsync()
    {
        var (trip, driver) = await TripAsync(TripState.Arrived);
        // A code that nobody can read is locked for the first who types one.
        await server.QueryAsync<int>($"UPDATE trips.trip_codes SET sealed = 'Q2ZESjg' WHERE trip_id = '{trip}' RETURNING 1");
        await Assert.ThrowsAsync<AppException>(() => server.CallAsync<TripRide>(ride => ride.StartAsync(TripActor.Driver(driver), trip, "1234", Cancellation)));
        return trip;
    }

    /// <summary>A trip with this reason, which then goes on. A handler that fails on the reason would hold back its completion.</summary>
    private async Task<Guid> EndedAsync(TripAttention reason)
    {
        var (trip, driver) = await TripAsync(TripState.AwaitingPayment);
        var version = (await TripRows.ReadAsync(Host, trip)).RowVersion;
        await server.CallAsync<IServiceProvider>(async services =>
        {
            services.GetRequiredService<IEventPublisher>().Publish(new TripAttentionNeeded(trip, reason), trip.ToString(), version);
            await services.GetRequiredService<TripsDbContext>().SaveChangesAsync(Cancellation);
        });
        await TripRows.TakeAsync(Host, trip, new CompleteAct
        {
            Actor = TripActor.Driver(driver),
            At = server.Clock.GetUtcNow(),
            Cash = new(TripRows.Fare.Total),
        });
        return trip;
    }

    private async Task<(Guid Trip, Guid Driver)> TripAsync(TripState target)
    {
        var (driver, now) = (Guid.NewGuid(), server.Clock.GetUtcNow());
        var actor = TripActor.Driver(driver);
        var trip = await TripRows.SearchAsync(Host, now);
        await TripRows.TakeAsync(Host, trip, TripRows.Accept(driver, now));
        if (target != TripState.Accepted)
        {
            await TripRows.TakeAsync(Host, trip, new ArriveAct { Actor = actor, At = now, Place = new(33.05, 36.05) });
        }

        if (target == TripState.AwaitingPayment)
        {
            await TripRows.TakeAsync(Host, trip, new StartAct { Actor = actor, At = now, IsCodeRight = true });
            await TripRows.TakeAsync(Host, trip, new EndAct { Actor = actor, At = now, Fare = TripRows.Fare });
        }

        return (trip, driver);
    }

    private Task UntilHandledAsync() => EventHost.WaitUntilAsync(async () => Assert.Single(await server.QueryAsync<long>(
        "SELECT (SELECT count(*) FROM trips.outbox_events WHERE handled_at IS NULL) + (SELECT count(*) FROM dispatch.outbox_events WHERE handled_at IS NULL) + (SELECT count(*) FROM messaging.outbox_events WHERE handled_at IS NULL)")) == 0);

    /// <summary>Every member of an alert in one line, and a failure when there is another one.</summary>
    private static string Write(JsonElement alert)
    {
        var (data, text) = (alert.GetProperty("data"), alert.GetProperty("data").GetProperty("text"));
        Assert.Equal((4, 2), (data.EnumerateObject().Count(), text.EnumerateObject().Count()));
        return $"{data.GetProperty("tripId")} {data.GetProperty("tripNumber")} {data.GetProperty("reason")} {text.GetProperty("arabic")} {text.GetProperty("english")}";
    }

    private static IReadOnlyList<JsonElement> AlertsOf(ChannelClient channel) =>
        [.. channel.Events.Where(heard => heard.GetProperty("type").GetString() == Alert)];
}
