using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Identity.Application.Secrets;
using Taxi.Modules.Messaging.Application;
using Taxi.Shared.Settings;

namespace Taxi.IntegrationTests.Identity;

/// <summary>The code that deletes an account, and what it shares with the code of a sign-in (PLAN-22 section 3.7): AC-22-f, AC-22-k and AC-22-l.</summary>
public sealed class DeletionCodeTests(IdentityServer server, PostgresServer postgres) : IClassFixture<IdentityServer>
{
    private const string Expired = "409 identity.code_expired";
    private const string Limited = "429 common.rate_limited";

    [Theory]
    [InlineData("ar", @"^رمز حذف حسابك: \d{6}\. صالح لمدة دقيقتين\. لا تشاركه مع أحد\.$")]
    [InlineData("en", @"^Code to delete your account: \d{6}\. Valid for 2 minutes\. Do not share it\.$")]
    public async Task The_message_says_what_the_code_does(string language, string text)
    {
        var rider = await server.Rider(language: language).EnterAsync();

        var answer = await rider.RequestDeletionCodeAsync();
        Assert.Equal("""{"codeEndsInSeconds":120,"newCodeInSeconds":0}""", answer.Text);
        Assert.Matches(text, rider.Messages()[0]);
        // The same answer and the same message without the session. It is the third message of the window.
        answer = await rider.RequestDeletionCodeAsync("0" + rider.Phone[4..]);
        Assert.Equal("""{"codeEndsInSeconds":120,"newCodeInSeconds":600}""", answer.Text);
        Assert.Matches(text, rider.Messages()[0]);
        Assert.Equal(
            ["AccountDeletion Rider", "AccountDeletion Rider", "SignIn Rider"],
            await server.QueryAsync<string>($"SELECT concat_ws(' ', purpose, account_kind) FROM identity.verification_codes WHERE phone = '{rider.Phone}' ORDER BY 1"));
    }

    [Fact]
    public async Task Every_message_to_a_number_counts_for_its_limit_whatever_it_was_for()
    {
        var rider = await server.Rider().EnterAsync();
        server.Clock.Advance(TimeSpan.FromMinutes(1));
        await rider.NewDeletionCodeAsync();
        server.Clock.Advance(TimeSpan.FromMinutes(1));
        await rider.NewDeletionCodeAsync(rider.Phone);

        // The first message leaves the window of 10 minutes 8 minutes from now.
        foreach (var refused in new[] { await rider.RequestCodeAsync(), await rider.RequestDeletionCodeAsync(), await rider.RequestDeletionCodeAsync(rider.Phone) })
        {
            Assert.Equal((Limited, 480), (AppUser.Short(refused), refused.PauseSeconds));
        }

        server.Clock.Advance(TimeSpan.FromMinutes(8));
        await rider.NewDeletionCodeAsync(rider.Phone);
        var last = await rider.RequestCodeAsync();
        Assert.Equal((Limited, 60), (AppUser.Short(last), last.PauseSeconds));
    }

    [Fact]
    public async Task A_new_code_of_either_purpose_ends_the_open_one()
    {
        var rider = await server.Rider().EnterAsync();
        var deletion = await rider.NewDeletionCodeAsync();
        var signIn = await rider.NewCodeAsync();
        Assert.Equal(Expired, AppUser.Short(await rider.DeleteAccountAsync(deletion)));
        Assert.Equal("200", AppUser.Short(await rider.VerifyAsync(signIn)));

        var other = server.Rider();
        signIn = await other.NewCodeAsync();
        await other.RequestDeletionCodeAsync(other.Phone);
        Assert.Equal(Expired, AppUser.Short(await other.VerifyAsync(signIn)));
    }

    [Fact]
    public async Task A_code_serves_only_what_it_was_sent_for_and_is_not_used_up_elsewhere()
    {
        var rider = await server.Rider().EnterAsync();
        var signIn = await rider.NewCodeAsync();
        // More tries than a code has.
        for (var turn = 0; turn < 6; turn++)
        {
            Assert.Equal(Expired, AppUser.Short(await rider.DeleteAccountAsync(signIn, turn % 2 == 0 ? null : rider.Phone)));
        }

        Assert.Equal("200", AppUser.Short(await rider.VerifyAsync(signIn)));

        var deletion = await rider.NewDeletionCodeAsync();
        for (var turn = 0; turn < 6; turn++)
        {
            Assert.Equal(Expired, AppUser.Short(await rider.VerifyAsync(deletion)));
        }

        Assert.Equal("200", await rider.TryAsync("/rider/caller"));
        Assert.Equal("204", AppUser.Short(await rider.DeleteAccountAsync(deletion)));
    }

    [Fact]
    public async Task A_number_without_a_rider_gets_the_same_answer_and_no_message()
    {
        var (known, stranger) = (await server.Rider().EnterAsync(), server.Rider());
        server.Clock.Advance(TimeSpan.FromMinutes(11));

        for (var turn = 0; turn < 4; turn++)
        {
            var (first, second) = (await known.RequestDeletionCodeAsync(known.Phone), await stranger.RequestDeletionCodeAsync(stranger.Phone));
            Assert.Equal(
                (first.Status, WithoutTrace(first.Text), first.PauseSeconds),
                (second.Status, WithoutTrace(second.Text), second.PauseSeconds));
        }

        Assert.Equal((4, 0), (known.Messages().Count, stranger.Messages().Count));
        Assert.Equal([3L], await server.QueryAsync<long>($"SELECT count(*) FROM identity.verification_codes WHERE phone = '{stranger.Phone}'"));

        // Whoever guesses the code learns nothing and deletes nothing.
        var hashes = server.Host.Services.GetRequiredService<CodeHashes>();
        var code = Assert.Single(await server.QueryAsync<Guid>($"SELECT id FROM identity.verification_codes WHERE phone = '{stranger.Phone}' AND ended_at IS NULL"));
        await server.ExecuteAsync($"UPDATE identity.verification_codes SET code_hash = '\\x{Convert.ToHexString(hashes.Of(code, "123456"))}' WHERE id = '{code}'");
        Assert.Equal("422 identity.code_wrong", AppUser.Short(await stranger.DeleteAccountAsync("654321", stranger.Phone)));
        Assert.Equal(Expired, AppUser.Short(await stranger.DeleteAccountAsync("123456", stranger.Phone)));
        Assert.Empty(await server.QueryAsync<Guid>($"SELECT id FROM identity.riders WHERE phone = '{stranger.Phone}'"));

        static string WithoutTrace(string text) => System.Text.RegularExpressions.Regex.Replace(text, "\"traceId\":\"[0-9a-f]+\"", "");
    }

    [Theory]
    [InlineData("+963114123456", "phone: malformed")]
    [InlineData("+14155550100", "phone: malformed")]
    [InlineData("", "phone: required")]
    public async Task A_number_that_may_not_sign_in_is_refused_at_its_field(string typed, string error)
    {
        var rider = server.Rider();

        Assert.Equal([error], (await rider.RequestDeletionCodeAsync(typed)).FieldErrors());
        Assert.Equal([error, "code: malformed"], (await rider.DeleteAccountAsync("12", typed)).FieldErrors().Order(StringComparer.Ordinal).Reverse());
    }

    [Fact]
    public async Task For_the_app_of_a_driver_none_of_the_paths_exists()
    {
        var driver = await (await server.DriverAsync()).EnterAsync();
        // The same person has a rider account too.
        var rider = await server.Rider(driver.Phone).EnterAsync();

        foreach (var phone in new[] { null, driver.Phone })
        {
            Assert.Equal("404 common.not_found", AppUser.Short(await driver.RequestDeletionCodeAsync(phone)));
            Assert.Equal("404 common.not_found", AppUser.Short(await driver.DeleteAccountAsync("123456", phone)));
        }

        // The deletion of the rider leaves the driver as he was.
        server.Clock.Advance(TimeSpan.FromMinutes(11));
        await driver.RefreshAsync();
        await rider.DeleteAccountAsync(byNumber: true);
        Assert.Equal("200", await driver.TryAsync("/driver/caller"));
        Assert.Equal("Active", (await driver.SignInAsync()).Member("accountState"));
        Assert.Equal([driver.Phone], await server.QueryAsync<string>($"SELECT phone FROM identity.drivers WHERE phone = '{driver.Phone}'"));
    }

    [Fact]
    public async Task The_code_goes_out_also_where_the_setting_was_stored_before_the_kind_existed()
    {
        await using var own = new IdentityServer(postgres);
        await own.InitializeAsync();
        await own.Host.SetAsync("cfg.messaging.sms_events", "ntf.otp_code,ntf.account_deletion_code,ntf.driver_arrived_rider");
        await own.ExecuteAsync("UPDATE admin.settings SET value = 'ntf.otp_code,ntf.driver_arrived_rider' WHERE key = 'cfg.messaging.sms_events'");
        // As after a release: this server has read nothing yet.
        await using var released = own.Start();
        var rider = own.Rider();
        rider.Host = released;
        await rider.EnterAsync();

        await rider.DeleteAccountAsync();
        // What staff chose holds, with the new kind beside it, and the row is as it was.
        Assert.Equal(
            ["ntf.otp_code", "ntf.driver_arrived_rider", "ntf.account_deletion_code"],
            await released.Services.GetRequiredService<ISettings>().GetAsync(MessagingSettings.SmsEvents, TestContext.Current.CancellationToken));
        Assert.Equal(["ntf.otp_code,ntf.driver_arrived_rider"], await own.QueryAsync<string>("SELECT value FROM admin.settings WHERE key = 'cfg.messaging.sms_events'"));
    }
}
