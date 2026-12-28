using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Identity.Application;
using Taxi.Shared.Errors;
using Taxi.Shared.Identity;
using Taxi.Shared.Requests;

namespace Taxi.IntegrationTests.Identity;

/// <summary>AC-19-m: where the push token of a device stands, and when it goes (PLAN-19 section 3.9).</summary>
public sealed class PushTokenTests(IdentityServer server) : IClassFixture<IdentityServer>
{
    private const string Path = "/devices/current/push-token";

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    // What an app brings

    [Fact]
    public async Task Each_phone_of_a_rider_has_its_own_and_the_newest_one_counts()
    {
        var first = await server.Rider().EnterAsync();
        var second = await first.OnAnotherDevice().EnterAsync();
        await BringAsync(first, "first");
        await BringAsync(second, "second");
        Assert.Equal(["first", "second"], await TokensAsync(first));

        await BringAsync(first, "first-new");
        await BringAsync(first, "first-new");
        Assert.Equal(["first-new", "second"], await TokensAsync(first));

        // The other tokens of a session change, and this one stays.
        Assert.Equal("200", AppUser.Short(await first.RefreshAsync()));
        Assert.Equal("204", AppUser.Short(await second.DeleteAsync(Path)));
        Assert.Equal("204", AppUser.Short(await second.DeleteAsync(Path)));
        Assert.Equal(["first-new"], await TokensAsync(first));
    }

    [Theory]
    [InlineData("", "token: required")]
    [InlineData("has space", "token: malformed")]
    [InlineData("line\n", "token: malformed")]
    [InlineData("رمز", "token: malformed")]
    [InlineData("<b>", "token: malformed")]
    public async Task A_text_that_is_no_push_token_is_refused(string token, string error)
    {
        var rider = await server.Rider().EnterAsync();

        Assert.Equal([error], (await rider.PutAsync(Path, new { service = "Fcm", token })).FieldErrors());
        Assert.Empty(await TokensAsync(rider));
    }

    [Fact]
    public async Task The_length_and_the_service_are_checked()
    {
        var rider = await server.Rider().EnterAsync();

        Assert.Equal(["token: out_of_range"], (await rider.PutAsync(Path, new { service = "Fcm", token = new string('a', 513) })).FieldErrors());
        Assert.Equal(HttpStatusCode.BadRequest, (await rider.PutAsync(Path, new { service = "Pigeon", token = "a" })).Status);
        Assert.Equal(["body: malformed"], (await rider.PutAsync(Path, new { token = "a" })).FieldErrors());
        Assert.Empty(await TokensAsync(rider));

        var longest = new string('a', 400) + "0_-.~+/=:" + new string('z', 103);
        await BringAsync(rider, longest);
        Assert.Equal([longest], await TokensAsync(rider));
    }

    [Fact]
    public async Task Only_an_app_with_a_session_brings_one()
    {
        var stranger = server.Rider();
        Assert.Equal("401 identity.session_expired", AppUser.Short(await stranger.PutAsync(Path, new { service = "Fcm", token = "a" })));
        Assert.Equal("401 identity.session_expired", AppUser.Short(await stranger.DeleteAsync(Path)));

        await stranger.SignInAsync();
        Assert.Equal("403 identity.consent_required", AppUser.Short(await stranger.PutAsync(Path, new { service = "Fcm", token = "a" })));

        var driver = await (await server.DriverAsync()).EnterAsync();
        await BringAsync(driver, "of-the-driver");
        Assert.Equal(["of-the-driver"], await TokensAsync(driver));
    }

    // Whose it is

    [Fact]
    public async Task A_phone_that_a_second_account_uses_belongs_to_the_second_one_alone()
    {
        var before = await server.Rider().EnterAsync();
        await BringAsync(before, "one-phone");
        var after = server.Rider();
        var other = await new AppUser(server, "rider", after.Phone, "ar") { DeviceId = before.DeviceId }.EnterAsync();

        await BringAsync(other, "one-phone");

        Assert.Empty(await TokensAsync(before));
        Assert.Equal(["one-phone"], await TokensAsync(other));

        // The one before still has his session, and takes his phone back.
        await BringAsync(before, "one-phone");
        Assert.Equal(["one-phone"], await TokensAsync(before));
        Assert.Empty(await TokensAsync(other));
    }

    /// <summary>In each round two apps bring one value at one moment, and then each brings the value of the other one.</summary>
    [Fact]
    public async Task Two_devices_that_bring_one_push_token_leave_it_with_one_of_them()
    {
        var (one, two) = (await server.Rider().EnterAsync(), await server.Rider().EnterAsync());
        for (var round = 0; round < 100; round++)
        {
            var value = $"shared-{round}";
            await Task.WhenAll(BringAsync(one, value), BringAsync(two, value));
            Assert.Equal([value], (await TokensAsync(one)).Concat(await TokensAsync(two)));

            await Task.WhenAll(BringAsync(one, $"a-{round}"), BringAsync(two, $"b-{round}"));
            await Task.WhenAll(BringAsync(one, $"b-{round}"), BringAsync(two, $"a-{round}"));
            Assert.Equal((await TokensAsync(one)).Concat(await TokensAsync(two)).Distinct(), (await TokensAsync(one)).Concat(await TokensAsync(two)));
        }
    }

    // When it goes

    [Theory]
    [InlineData(nameof(SessionEndReason.SignedOut))]
    [InlineData(nameof(SessionEndReason.SignedInAgain))]
    [InlineData(nameof(SessionEndReason.AnotherDevice))]
    [InlineData(nameof(SessionEndReason.TokenReused))]
    [InlineData(nameof(SessionEndReason.AccountBlocked))]
    public async Task Every_end_of_a_session_takes_it_away(string reason)
    {
        var driver = await (await server.DriverAsync()).EnterAsync();
        var account = await server.AccountOfAsync(driver);
        await BringAsync(driver, $"until-{reason}");
        var old = driver.RefreshToken;
        switch (Enum.Parse<SessionEndReason>(reason))
        {
            case SessionEndReason.SignedOut:
                await driver.SignOutAsync();
                break;
            case SessionEndReason.SignedInAgain:
                await driver.SignInAsync();
                break;
            case SessionEndReason.AnotherDevice:
                await driver.OnAnotherDevice().EnterAsync();
                break;
            case SessionEndReason.TokenReused:
                await driver.RefreshAsync();
                await driver.RefreshAsync(old, Guid.NewGuid());
                break;
            case SessionEndReason.AccountBlocked:
                await server.BlockAsync(driver);
                break;
        }

        Assert.Equal([reason], await server.QueryAsync<string>(
            $"SELECT end_reason FROM identity.sessions WHERE account_id = '{account}' AND ended_at IS NOT NULL"));
        // Not only out of the answer: the row is gone.
        Assert.Equal([0L], await server.QueryAsync<long>($"SELECT count(*) FROM identity.push_tokens WHERE value = 'until-{reason}'"));
    }

    /// <summary>The request came through the door while the session was open, and the end of the session was faster.</summary>
    [Fact]
    public async Task A_push_token_that_comes_with_the_end_of_its_session_is_refused()
    {
        var rider = await server.Rider().EnterAsync();
        var account = await server.AccountOfAsync(rider);
        var session = Assert.Single(await server.QueryAsync<string>(
            $"UPDATE identity.sessions SET ended_at = '{server.Clock.GetUtcNow():O}', end_reason = 'SignedOut' WHERE account_id = '{account}' RETURNING id || ' ' || device_id")).Split(' ');
        var caller = new Caller(account, AccountKind.Rider, Guid.Parse(session[0]), Guid.Parse(session[1]));

        await using var scope = server.Host.Services.CreateAsyncScope();
        var refusal = await Assert.ThrowsAsync<AppException>(() => scope.ServiceProvider.GetRequiredService<PushTokens>()
            .StoreAsync(caller, PushServiceName.Fcm, "too-late", Cancellation));

        Assert.Equal("identity.session_expired", refusal.Error.Code);
        Assert.Equal([0L], await server.QueryAsync<long>("SELECT count(*) FROM identity.push_tokens WHERE value = 'too-late'"));
    }

    [Fact]
    public async Task A_session_whose_time_is_over_gets_no_push()
    {
        var rider = await server.Rider().EnterAsync();
        await BringAsync(rider, "forgotten-phone");
        var days = Assert.Single(await server.QueryAsync<double>(
            $"SELECT extract(epoch FROM refresh_token_expires_at - '{server.Clock.GetUtcNow():O}'::timestamptz)::float8 / 86400 FROM identity.sessions WHERE account_id = '{await server.AccountOfAsync(rider)}'"));

        server.Clock.Advance(TimeSpan.FromDays(days) - TimeSpan.FromMinutes(1));
        Assert.Equal(["forgotten-phone"], await TokensAsync(rider));
        server.Clock.Advance(TimeSpan.FromMinutes(1));
        Assert.Empty(await TokensAsync(rider));
    }

    // What the module Messaging asks

    [Fact]
    public async Task A_push_token_that_is_gone_is_forgotten_unless_the_phone_has_a_new_one()
    {
        var rider = await server.Rider().EnterAsync();
        await BringAsync(rider, "gone-1");
        var gone = Assert.Single(await AddressesAsync(rider));
        await BringAsync(rider, "gone-2");

        await AskAsync(async contacts =>
        {
            await contacts.ForgetAsync(gone, Cancellation);
            return true;
        });
        Assert.Equal(["gone-2"], await TokensAsync(rider));

        gone = Assert.Single(await AddressesAsync(rider));
        await AskAsync(async contacts =>
        {
            await contacts.ForgetAsync(gone, Cancellation);
            return true;
        });
        Assert.Empty(await TokensAsync(rider));
    }

    [Fact]
    public async Task The_contact_of_an_account_has_its_name_its_number_and_its_language()
    {
        var rider = await server.Rider(language: "en").EnterAsync();
        var driver = await (await server.DriverAsync()).EnterAsync();

        Assert.Equal(("ليلى حداد", rider.Phone, Language.English), await ContactAsync(rider));
        Assert.Equal(("سامر حداد", driver.Phone, Language.Arabic), await ContactAsync(driver));
        // The number of a rider is none of a driver, and nobody has an invented one.
        var account = await server.AccountOfAsync(rider);
        Assert.Null(await AskAsync(contacts => contacts.FindAsync(AccountKind.Driver, account, Cancellation)));
        Assert.Null(await AskAsync(contacts => contacts.FindAsync(AccountKind.Rider, Guid.NewGuid(), Cancellation)));
    }

    [Fact]
    public async Task No_answer_of_the_interface_has_one()
    {
        var rider = await server.Rider().EnterAsync();
        var answers = new List<Answer>
        {
            await rider.PutAsync(Path, new { service = "Fcm", token = "kept-to-itself" }),
            await rider.PutAsync(Path, new { service = "Fcm", token = "kept-to-itself " }),
            await rider.PutAsync(Path, new { service = "None", token = "kept-to-itself" }),
            await rider.AskAsync("/rider/profile"),
            await rider.RefreshAsync(),
            await rider.SignInAsync(),
            await rider.DeleteAsync(Path),
        };

        Assert.Equal([204, 400, 400, 200, 200, 200, 204], answers.Select(answer => (int)answer.Status));
        Assert.All(answers, answer => Assert.DoesNotContain("kept-to-itself", answer.Text + answer.Headers, StringComparison.Ordinal));
    }

    private static async Task BringAsync(AppUser user, string token) =>
        Assert.Equal("204", AppUser.Short(await user.PutAsync(Path, new { service = "Fcm", token })));

    private async Task<IEnumerable<string>> TokensAsync(AppUser user) =>
        (await AddressesAsync(user)).Select(address => address.Token).Order(StringComparer.Ordinal);

    private async Task<IReadOnlyList<PushAddress>> AddressesAsync(AppUser user)
    {
        var account = await server.AccountOfAsync(user);
        return await AskAsync(contacts => contacts.ListPushAddressesAsync(KindOf(user), account, Cancellation));
    }

    private async Task<(string?, string, Language)> ContactAsync(AppUser user)
    {
        var account = await server.AccountOfAsync(user);
        var contact = await AskAsync(contacts => contacts.FindAsync(KindOf(user), account, Cancellation));
        return (contact!.Name, contact.Phone.Value, contact.Language);
    }

    private static AccountKind KindOf(AppUser user) => user.IsRider ? AccountKind.Rider : AccountKind.Driver;

    private async Task<T> AskAsync<T>(Func<IAccountContacts, Task<T>> ask)
    {
        await using var scope = server.Host.Services.CreateAsyncScope();
        return await ask(scope.ServiceProvider.GetRequiredService<IAccountContacts>());
    }
}
