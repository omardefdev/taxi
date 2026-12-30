using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Taxi.IntegrationTests.Support;

namespace Taxi.IntegrationTests.Identity;

/// <summary>Who is calling: AC-05-j, AC-05-k, and the gate of AC-05-e.</summary>
public sealed class CallerTests(IdentityServer server) : IClassFixture<IdentityServer>
{
    private const string Refused = "401 identity.session_expired";
    private const string NotFound = "404 common.not_found";
    private const string Unfinished = "403 identity.consent_required";

    // An ended session on another server (AC-05-j)

    [Fact]
    public async Task A_session_that_one_server_ended_is_refused_by_every_other_one_at_once()
    {
        await using var other = server.Start();
        var rider = await server.Rider().EnterAsync();
        var elsewhere = new AppUser(server, "rider", rider.Phone, "ar") { Host = other };
        Assert.Equal("200", AppUser.Short(await elsewhere.AskAsync("/rider/caller", rider.AccessToken)));

        await rider.SignOutAsync();

        Assert.Equal(Refused, await rider.TryAsync("/rider/caller"));
        Assert.Equal(Refused, AppUser.Short(await elsewhere.AskAsync("/rider/caller", rider.AccessToken)));
    }

    // Tokens that are none (AC-05-k)

    [Theory]
    [InlineData("none")]
    [InlineData("no token")]
    [InlineData("changed content")]
    [InlineData("changed signature")]
    [InlineData("unsigned")]
    [InlineData("another key")]
    [InlineData("refresh token")]
    public async Task Without_a_token_of_this_server_the_answer_is_the_same_401(string kind)
    {
        var rider = await server.Rider().EnterAsync();
        var parts = rider.AccessToken.Split('.');
        var token = kind switch
        {
            "none" => "",
            "no token" => "abc.def.ghi",
            // Another account in the claims, with the signature of the first one.
            "changed content" => $"{parts[0]}.{Text(Read(parts[1]).Replace("Rider", "Driver", StringComparison.Ordinal))}.{parts[2]}",
            "changed signature" => $"{parts[0]}.{parts[1]}.{Text("0123456789abcdef0123456789abcdef")}",
            "unsigned" => $"{Text("""{"alg":"none","typ":"JWT"}""")}.{parts[1]}.",
            "another key" => $"{parts[0]}.{parts[1]}.{Sign($"{parts[0]}.{parts[1]}")}",
            _ => rider.RefreshToken,
        };

        var answer = await server.Rider().AskAsync("/rider/caller", token);

        Assert.Equal(Refused, AppUser.Short(answer));
        Assert.Equal("Bearer", answer.Headers.WwwAuthenticate.ToString());
    }

    [Fact]
    public async Task A_server_with_another_signing_key_refuses_the_token()
    {
        await using var other = server.Start(builder => builder.UseSetting("Identity:SigningKeys:Current", TaxiHost.NewKey()));
        var rider = await server.Rider().EnterAsync();

        rider.Host = other;

        Assert.Equal(Refused, await rider.TryAsync("/rider/caller"));
    }

    // Whose path it is (AC-05-k)

    [Theory]
    [InlineData("/rider/caller", "200", NotFound)]
    [InlineData("/rider/profile", "200", NotFound)]
    [InlineData("/driver/caller", NotFound, "200")]
    [InlineData("/driver/profile", NotFound, "200")]
    [InlineData("/catalog/for-riders", "200", NotFound)]
    [InlineData("/catalog/for-drivers", NotFound, "200")]
    [InlineData("/trips/caller", "200", "200")]
    public async Task A_path_of_one_app_does_not_exist_for_the_other(string path, string forRider, string forDriver)
    {
        var rider = await server.Rider().EnterAsync();
        var driver = await (await server.DriverAsync()).EnterAsync();

        Assert.Equal((forRider, forDriver), (await rider.TryAsync(path), await driver.TryAsync(path)));
        Assert.Equal(Refused, await server.Rider().TryAsync(path));
    }

    [Theory]
    [InlineData("/public/caller", "200")]
    [InlineData("/webhooks/caller", "200")]
    [InlineData("/auth/caller", "200")]
    [InlineData("/public/with-session", Refused)]
    [InlineData("/nothing", NotFound)]
    public async Task Only_a_path_that_exists_and_needs_a_session_looks_at_the_token(string path, string expected)
    {
        Assert.Equal(expected, AppUser.Short(await server.Rider().AskAsync(path, "abc")));
    }

    [Fact]
    public async Task The_caller_is_the_account_the_kind_the_session_and_the_device()
    {
        var driver = await (await server.DriverAsync()).EnterAsync();

        var caller = (await driver.AskAsync("/trips/caller")).Json.GetProperty("caller");

        Assert.Equal("Driver", caller.GetProperty("kind").GetString());
        Assert.Equal(
            await server.QueryAsync<string>(
                $"""
                SELECT concat_ws(' ', driver.id, session.id, device.id)
                FROM identity.drivers driver
                JOIN identity.devices device ON device.account_id = driver.id
                JOIN identity.sessions session ON session.device_id = device.id
                WHERE driver.phone = '{driver.Phone}'
                """),
            [string.Join(' ', ((string[])["accountId", "sessionId", "deviceId"]).Select(name => caller.GetProperty(name).GetString()))]);
        Assert.Equal("""{"caller":null}""", (await driver.AskAsync("/public/caller")).Text);
    }

    // The gate of the registration (AC-05-e)

    [Fact]
    public async Task Before_the_registration_only_its_own_paths_are_open()
    {
        var rider = server.Rider();
        await rider.SignInAsync();

        Assert.Equal(
            [Unfinished, Unfinished, Unfinished, "200", "200"],
            [
                await rider.TryAsync("/rider/caller"), await rider.TryAsync("/trips/caller"), await rider.TryAsync("/catalog/for-riders"),
                await rider.TryAsync("/rider/profile"), await rider.TryAsync("/catalog/open"),
            ]);
        Assert.Equal(NotFound, await rider.TryAsync("/driver/caller"));

        await rider.PostAsync("/rider/registration", new { name = "ليلى حداد" });
        await rider.AcceptAsync("Terms");
        Assert.Equal(Unfinished, await rider.TryAsync("/rider/caller"));
        await rider.AcceptAsync("PrivacyPolicy");

        Assert.Equal("200", await rider.TryAsync("/rider/caller"));
    }

    [Fact]
    public async Task A_rider_who_has_not_registered_can_sign_out()
    {
        var rider = server.Rider();
        await rider.SignInAsync();

        Assert.Equal("204", AppUser.Short(await rider.SignOutAsync()));
        Assert.Equal(Refused, await rider.TryAsync("/rider/profile"));
    }

    private static string Text(string content) => Base64Url.EncodeToString(Encoding.UTF8.GetBytes(content));

    private static string Read(string part) => Encoding.UTF8.GetString(Base64Url.DecodeFromChars(part));

    private static string Sign(string content) =>
        Base64Url.EncodeToString(HMACSHA256.HashData(RandomNumberGenerator.GetBytes(32), Encoding.ASCII.GetBytes(content)));
}
