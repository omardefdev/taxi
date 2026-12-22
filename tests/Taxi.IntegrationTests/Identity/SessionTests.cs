using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Identity.Application;
using Taxi.Shared.Identity;
using Taxi.Shared.Requests;

namespace Taxi.IntegrationTests.Identity;

/// <summary>Tokens, devices and the end of a session: AC-05-h and AC-05-i.</summary>
public sealed class SessionTests(IdentityServer server) : IClassFixture<IdentityServer>
{
    private const string Ended = "401 identity.session_expired";
    private const string RiderPath = "/rider/caller";
    private const string DriverPath = "/driver/caller";

    // Tokens (AC-05-h)

    [Fact]
    public async Task An_access_token_ends_after_its_lifetime_and_a_refresh_gives_a_new_one_without_a_code()
    {
        var rider = await server.Rider().EnterAsync();
        Assert.Equal("200", await rider.TryAsync(RiderPath));

        server.Clock.Advance(TimeSpan.FromMinutes(16));
        Assert.Equal(Ended, await rider.TryAsync(RiderPath));

        var renewed = await rider.RefreshAsync();
        Assert.Equal("200", AppUser.Short(renewed));
        Assert.Equal(("900", "2592000"), (renewed.Member("accessTokenEndsInSeconds"), renewed.Member("refreshTokenEndsInSeconds")));
        Assert.Equal("200", await rider.TryAsync(RiderPath));
        Assert.Single(rider.Messages());
    }

    [Fact]
    public async Task An_access_token_says_who_and_until_when_and_nothing_of_the_person()
    {
        var rider = await server.Rider().EnterAsync();
        var issued = server.Clock.GetUtcNow().ToUnixTimeSeconds();

        var parts = rider.AccessToken.Split('.');
        var header = JsonDocument.Parse(Base64Url.DecodeFromChars(parts[0])).RootElement;
        var content = JsonDocument.Parse(Base64Url.DecodeFromChars(parts[1])).RootElement;

        Assert.Equal("HS256", header.GetProperty("alg").GetString());
        Assert.Equal(["did", "exp", "iat", "kind", "sid", "sub"], content.EnumerateObject().Select(claim => claim.Name).Order(StringComparer.Ordinal));
        Assert.Equal((issued, issued + 900), (content.GetProperty("iat").GetInt64(), content.GetProperty("exp").GetInt64()));
        var session = await SessionOf(rider);
        Assert.Equal(
            [session.AccountId, "Rider", session.Id, session.DeviceId],
            ((string[])["sub", "kind", "sid", "did"]).Select(name => content.GetProperty(name).GetString()));
    }

    [Fact]
    public async Task A_refresh_that_is_repeated_at_once_gives_the_same_tokens()
    {
        var rider = await server.Rider().EnterAsync();
        var lost = rider.RefreshToken;
        await rider.RefreshAsync();
        var (access, refresh) = (rider.AccessToken, rider.RefreshToken);

        server.Clock.Advance(TimeSpan.FromSeconds(60));
        var again = await rider.RefreshAsync(lost);

        Assert.Equal((access, refresh), (again.Member("accessToken"), again.Member("refreshToken")));
        Assert.Equal("840", again.Member("accessTokenEndsInSeconds"));
        Assert.Equal("200", await rider.TryAsync(RiderPath));
        Assert.Equal("200", AppUser.Short(await rider.RefreshAsync()));
    }

    [Fact]
    public async Task Refreshes_at_the_same_moment_all_get_the_same_tokens()
    {
        var rider = await server.Rider().EnterAsync();
        var token = rider.RefreshToken;

        var answers = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => rider.RefreshAsync(token)));

        Assert.All(answers, answer => Assert.Equal("200", AppUser.Short(answer)));
        Assert.Single(answers.Select(answer => answer.Member("refreshToken")).Distinct());
        Assert.Single(answers.Select(answer => answer.Member("accessToken")).Distinct());
    }

    [Theory]
    [InlineData(1, 61)]
    [InlineData(2, 0)]
    public async Task An_old_refresh_token_ends_the_session(int refreshes, int seconds)
    {
        var rider = await server.Rider().EnterAsync();
        var stolen = rider.RefreshToken;
        for (var count = 0; count < refreshes; count++)
        {
            await rider.RefreshAsync();
        }

        server.Clock.Advance(TimeSpan.FromSeconds(seconds));

        Assert.Equal(Ended, AppUser.Short(await rider.RefreshAsync(stolen)));
        Assert.Equal(Ended, await rider.TryAsync(RiderPath));
        Assert.Equal(Ended, AppUser.Short(await rider.RefreshAsync()));
        Assert.Equal([nameof(SessionEndReason.TokenReused)], await ReasonsAsync(rider));
    }

    [Fact]
    public async Task A_session_lives_for_thirty_days_from_the_last_refresh()
    {
        var rider = await server.Rider().EnterAsync();

        server.Clock.Advance(TimeSpan.FromDays(30) - TimeSpan.FromSeconds(1));
        Assert.Equal("200", AppUser.Short(await rider.RefreshAsync()));
        server.Clock.Advance(TimeSpan.FromDays(30) - TimeSpan.FromSeconds(1));
        Assert.Equal("200", AppUser.Short(await rider.RefreshAsync()));
        server.Clock.Advance(TimeSpan.FromDays(30));

        Assert.Equal(Ended, AppUser.Short(await rider.RefreshAsync()));
    }

    [Theory]
    [InlineData("short")]
    [InlineData("invented")]
    [InlineData("changed")]
    [InlineData("access")]
    public async Task A_token_that_the_server_never_gave_changes_nothing(string kind)
    {
        var rider = await server.Rider().EnterAsync();
        var bytes = Base64Url.DecodeFromChars(rider.RefreshToken);
        if (kind == "invented")
        {
            // The right session, and the rest by chance.
            RandomNumberGenerator.Fill(bytes.AsSpan(16));
        }

        bytes[^1] ^= 1;
        var token = kind switch
        {
            "short" => "abc",
            "access" => rider.AccessToken,
            _ => Base64Url.EncodeToString(bytes),
        };

        Assert.Equal(Ended, AppUser.Short(await rider.RefreshAsync(token)));
        Assert.Equal("200", await rider.TryAsync(RiderPath));
        Assert.Equal("200", AppUser.Short(await rider.RefreshAsync()));
    }

    [Fact]
    public async Task A_refresh_needs_the_token_and_the_device()
    {
        Assert.Equal(
            ["deviceId: required", "refreshToken: required"],
            (await server.Rider().PostAsync("/auth/token/refresh", new { })).FieldErrors());
    }

    // Devices (AC-05-i)

    [Fact]
    public async Task A_refresh_token_works_only_with_its_device_and_its_app()
    {
        var rider = await server.Rider().EnterAsync();
        var inDriverApp = new AppUser(server, "driver", rider.Phone, "ar") { DeviceId = rider.DeviceId };

        Assert.Equal(Ended, AppUser.Short(await rider.RefreshAsync(rider.RefreshToken, Guid.NewGuid())));
        Assert.Equal(Ended, AppUser.Short(await inDriverApp.RefreshAsync(rider.RefreshToken)));

        Assert.Equal("200", await rider.TryAsync(RiderPath));
        Assert.Equal("200", AppUser.Short(await rider.RefreshAsync()));
    }

    [Fact]
    public async Task An_old_token_from_another_device_ends_the_session_even_at_once()
    {
        var rider = await server.Rider().EnterAsync();
        var stolen = rider.RefreshToken;
        await rider.RefreshAsync();

        Assert.Equal(Ended, AppUser.Short(await rider.RefreshAsync(stolen, Guid.NewGuid())));
        Assert.Equal(Ended, await rider.TryAsync(RiderPath));
    }

    [Fact]
    public async Task A_rider_uses_two_devices_and_signs_out_of_one()
    {
        var first = await server.Rider().EnterAsync();
        var second = await first.OnAnotherDevice().EnterAsync();
        Assert.Equal(["200", "200"], new[] { await first.TryAsync(RiderPath), await second.TryAsync(RiderPath) });

        Assert.Equal("204", AppUser.Short(await second.SignOutAsync()));

        Assert.Equal(Ended, await second.TryAsync(RiderPath));
        Assert.Equal(Ended, AppUser.Short(await second.RefreshAsync()));
        Assert.Equal(Ended, AppUser.Short(await second.SignOutAsync()));
        Assert.Equal("200", await first.TryAsync(RiderPath));
        Assert.Equal("200", AppUser.Short(await first.RefreshAsync()));
    }

    [Fact]
    public async Task A_second_device_of_a_driver_ends_the_first_session()
    {
        var first = await (await server.DriverAsync()).EnterAsync();
        var second = await first.OnAnotherDevice().EnterAsync();

        Assert.Equal(Ended, await first.TryAsync(DriverPath));
        Assert.Equal(Ended, AppUser.Short(await first.RefreshAsync()));
        Assert.Equal("200", await second.TryAsync(DriverPath));
        Assert.Equal([nameof(SessionEndReason.AnotherDevice)], await ReasonsAsync(first));
    }

    [Fact]
    public async Task A_driver_with_an_open_trip_keeps_the_first_device_until_the_trip_is_over()
    {
        var first = await (await server.DriverAsync()).EnterAsync();
        var account = Guid.Parse((await SessionOf(first)).AccountId);
        server.Trips.Open(account);
        server.Clock.Advance(TimeSpan.FromSeconds(1));

        var second = await first.OnAnotherDevice().EnterAsync();

        Assert.Equal(["200", "200"], new[] { await first.TryAsync(DriverPath), await second.TryAsync(DriverPath) });
        Assert.Equal("200", AppUser.Short(await first.RefreshAsync()));

        server.Trips.Close(account);

        Assert.Equal("200", AppUser.Short(await second.RefreshAsync()));
        Assert.Equal(Ended, AppUser.Short(await first.RefreshAsync()));
        Assert.Equal(Ended, await first.TryAsync(DriverPath));
        Assert.Equal("200", await second.TryAsync(DriverPath));
    }

    [Fact]
    public async Task A_second_sign_in_on_the_same_device_ends_the_first_session()
    {
        var rider = await server.Rider().EnterAsync();
        var (access, refresh) = (rider.AccessToken, rider.RefreshToken);

        await rider.SignInAsync();

        Assert.Equal(Ended, AppUser.Short(await rider.AskAsync(RiderPath, access)));
        Assert.Equal(Ended, AppUser.Short(await rider.RefreshAsync(refresh)));
        Assert.Equal("200", await rider.TryAsync(RiderPath));
        Assert.Equal([nameof(SessionEndReason.SignedInAgain)], await ReasonsAsync(rider));
        Assert.Equal([1L], await server.QueryAsync<long>(
            $"SELECT count(*) FROM identity.devices WHERE app_device_id = '{rider.DeviceId}'"));
    }

    // Blocked accounts

    [Theory]
    [InlineData("rider", "Blocked")]
    [InlineData("driver", "Suspended")]
    public async Task A_blocked_account_loses_its_sessions_and_gets_no_new_one(string app, string state)
    {
        var user = await (app == "rider" ? server.Rider() : await server.DriverAsync()).EnterAsync();
        var path = $"/{app}/caller";
        var account = Guid.Parse((await SessionOf(user)).AccountId);
        await server.QueryAsync<Guid>($"UPDATE identity.{app}s SET state = '{state}' WHERE id = '{account}' RETURNING id");

        await using (var scope = server.Host.Services.CreateAsyncScope())
        {
            var sessions = scope.ServiceProvider.GetRequiredService<Sessions>();
            var kind = app == "rider" ? AccountKind.Rider : AccountKind.Driver;
            await scope.ServiceProvider.GetRequiredService<IUnitOfWork>().RunAsync<bool>(
                null,
                async () =>
                {
                    await sessions.EndAllAsync(kind, account, SessionEndReason.AccountBlocked, TestContext.Current.CancellationToken);
                    return true;
                },
                TestContext.Current.CancellationToken);
        }

        Assert.Equal(Ended, await user.TryAsync(path));
        var code = await user.NewCodeAsync();
        Assert.Equal("403 identity.account_blocked", AppUser.Short(await user.VerifyAsync(code)));
        Assert.Equal("409 identity.code_expired", AppUser.Short(await user.VerifyAsync(code)));
        Assert.Equal([nameof(SessionEndReason.AccountBlocked)], await ReasonsAsync(user));
        Assert.Equal([0L], await server.QueryAsync<long>(
            $"SELECT count(*) FROM identity.sessions WHERE account_id = '{account}' AND ended_at IS NULL"));
    }

    // The signing key

    [Fact]
    public async Task A_second_key_keeps_the_sessions_while_the_key_is_changed()
    {
        var newKey = TaxiHost.NewSigningKey();
        var rider = await server.Rider().EnterAsync();
        var waiting = server.Rider();
        var code = await waiting.NewCodeAsync();
        var replaced = rider.RefreshToken;
        await rider.RefreshAsync();
        await using var changing = server.Start(builder => builder
            .UseSetting("Identity:SigningKeys:Current", newKey)
            .UseSetting("Identity:SigningKeys:Previous", TaxiHost.SigningKey));
        await using var changed = server.Start(builder => builder.UseSetting("Identity:SigningKeys:Current", newKey));

        // Only the server that still knows the old key accepts what was made with it.
        (rider.Host, waiting.Host) = (changed, changed);
        Assert.Equal(Ended, await rider.TryAsync(RiderPath));
        Assert.Equal("422 identity.code_wrong", AppUser.Short(await waiting.VerifyAsync(code)));
        (rider.Host, waiting.Host) = (changing, changing);
        Assert.Equal("200", await rider.TryAsync(RiderPath));
        Assert.Equal("200", AppUser.Short(await waiting.VerifyAsync(code)));
        Assert.Equal(rider.RefreshToken, (await rider.RefreshAsync(replaced)).Member("refreshToken"));

        // The session goes on with the new key alone.
        Assert.Equal("200", AppUser.Short(await rider.RefreshAsync()));
        rider.Host = changed;
        Assert.Equal("200", await rider.TryAsync(RiderPath));
        Assert.Equal("200", AppUser.Short(await rider.RefreshAsync()));
    }

    private async Task<(string Id, string AccountId, string DeviceId)> SessionOf(AppUser user)
    {
        var row = Assert.Single(await server.QueryAsync<string>(
            $"""
            SELECT concat_ws(' ', session.id, session.account_id, session.device_id)
            FROM identity.sessions session JOIN identity.devices device ON device.id = session.device_id
            WHERE device.app_device_id = '{user.DeviceId}' AND session.ended_at IS NULL
            """)).Split(' ');
        return (row[0], row[1], row[2]);
    }

    private Task<List<string>> ReasonsAsync(AppUser user) => server.QueryAsync<string>(
        $"""
        SELECT session.end_reason
        FROM identity.sessions session JOIN identity.devices device ON device.id = session.device_id
        WHERE device.app_device_id = '{user.DeviceId}' AND session.ended_at IS NOT NULL
        """);
}
