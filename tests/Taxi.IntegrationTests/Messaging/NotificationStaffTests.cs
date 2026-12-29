using System.Net.Http.Json;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Panel;
using Taxi.IntegrationTests.Staff;
using Taxi.IntegrationTests.Support;

namespace Taxi.IntegrationTests.Messaging;

/// <summary>The cells of staff of AC-19-g and AC-19-m: a session of the panel opens no path of an app.</summary>
public sealed class NotificationStaffTests(StaffServer server) : IClassFixture<StaffServer>
{
    [Theory]
    [InlineData("GET", "/rider/notifications")]
    [InlineData("GET", "/driver/notifications")]
    [InlineData("POST", "/rider/notifications/read")]
    [InlineData("POST", "/driver/notifications/read")]
    [InlineData("PUT", "/devices/current/push-token")]
    [InlineData("DELETE", "/devices/current/push-token")]
    public async Task A_staff_member_is_nobody_here(string method, string path)
    {
        var session = await server.SignInAsync(await server.JoinAsync("SystemAdmin"));
        using var browser = Browser.Of(server.Host, session!.Value);
        Assert.Equal(200, (await browser.GetAsync("/admin")).Status);
        using var client = server.Host.CreateClient();
        using var body = method is "POST" or "PUT" ? JsonContent.Create(new { upTo = Guid.NewGuid(), service = "Fcm", token = "a" }) : null;

        var answer = await client.SendAsync(
            new(method), "/api/v1" + path, body,
            [.. Http.RiderApp, ("Cookie", browser.Cookies.GetCookieHeader(new("https://localhost/admin")))]);

        Assert.Equal("401 identity.session_expired", AppUser.Short(answer));
    }
}
