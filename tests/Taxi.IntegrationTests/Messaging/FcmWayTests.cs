using System.Text.Json;
using Taxi.IntegrationTests.Dispatch;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Messaging.Domain;
using Taxi.Shared.Trips;

namespace Taxi.IntegrationTests.Messaging;

/// <summary>AC-19-l: the whole way from a step of a trip to what the played FCM service got.</summary>
public sealed class FcmWayTests(DispatchServer fixture) : IClassFixture<DispatchServer>
{
    [Fact]
    public async Task What_a_push_service_gets_names_nobody_and_holds_no_place()
    {
        await using var fcm = await PlayedFcm.StartAsync();
        await using var host = await NoticeHost.StartAsync(fixture, configure: fcm.AddTo, playsPushes: false);
        var (rider, driver) = (await host.RiderAsync(), await host.DriverAsync());
        await NoticeHost.BringTokenAsync(rider, "fid-of-rider");
        await NoticeHost.BringTokenAsync(driver.User, "fid-of-driver");

        // Nobody reads anything: an offer, every step of a ride, a trip that staff cancel, and a driver who falls silent.
        var trip = await host.Search.SearchAsync(await host.AccountOfAsync(rider));
        await host.Search.RoundAsync();
        await host.DeliverAsync();
        await host.RoundAfterAsync(5);
        await host.AcceptAsync(trip, driver);
        await host.MoveAsync(trip, TripState.Completed, driver);
        await host.RoundAfterAsync(5);
        var second = await host.AcceptedTripAsync(rider, driver);
        await host.CancelAsync(second, TripActor.Staff(Guid.NewGuid()), CancellationReason.AdminRiderNoShow);
        await host.RoundAfterAsync(5);

        var got = fcm.Pushes.Select(push => push.Message.GetProperty("message")).ToList();
        Assert.Equal(
            [
                "fid-of-driver ntf.offer_new_driver", "fid-of-driver ntf.trip_cancelled_driver", "fid-of-rider ntf.driver_arrived_rider",
                "fid-of-rider ntf.trip_accepted_rider", "fid-of-rider ntf.trip_accepted_rider", "fid-of-rider ntf.trip_cancelled_rider",
                "fid-of-rider ntf.trip_completed_rider", "fid-of-rider ntf.trip_ended_rider",
            ],
            got.Select(message => $"{message.GetProperty("fid").GetString()} {message.GetProperty("data").GetProperty("kind").GetString()}")
                .Order(StringComparer.Ordinal));
        Assert.Single(fcm.Tokens);
        // The first name of the driver stands in the list, and in no push. The whole name stands nowhere.
        Assert.Contains(await NoticeHost.TextsAsync(rider), text => text.Contains("سامر", StringComparison.Ordinal));
        Assert.DoesNotContain(await NoticeHost.TextsAsync(rider), text => text.Contains("حداد", StringComparison.Ordinal));
        foreach (var part in (string[])["سامر", "ليلى", rider.Phone[4..], driver.User.Phone[4..], "33.05", "36.05", "123456", driver.Account.ToString()])
        {
            Assert.DoesNotContain(got, message => Unescaped(message).Contains(part, StringComparison.Ordinal));
        }

        Assert.All(await host.RowsAsync(await host.AccountOfAsync(rider)), row => Assert.Contains(row.PushState, new PushState?[] { PushState.Taken, null }));
    }

    private static string Unescaped(JsonElement message) => System.Text.RegularExpressions.Regex.Unescape(message.GetRawText());
}
