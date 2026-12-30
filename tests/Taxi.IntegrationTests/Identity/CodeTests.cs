using System.Globalization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Admin.Application;

namespace Taxi.IntegrationTests.Identity;

/// <summary>The verification code: AC-05-c, AC-05-d, and the first half of AC-05-f and AC-05-g.</summary>
public sealed class CodeTests(IdentityServer server) : IClassFixture<IdentityServer>
{
    private const string Expired = "409 identity.code_expired";

    // Numbers (AC-05-c)

    [Theory]
    [InlineData("{0}")]
    [InlineData("  {0} ")]
    [InlineData("local")]
    [InlineData("local in arabic digits")]
    [InlineData("in arabic digits")]
    [InlineData("in persian digits")]
    public async Task Every_way_to_write_a_number_is_the_same_number(string form)
    {
        var rider = server.Rider();
        var local = "0" + rider.Phone[4..];
        var typed = form switch
        {
            "local" => local,
            "local in arabic digits" => With(local, '\u0660'),
            "in arabic digits" => With(rider.Phone, '\u0660'),
            "in persian digits" => With(rider.Phone, '\u06F0'),
            _ => string.Format(CultureInfo.InvariantCulture, form, rider.Phone),
        };

        var answer = await rider.RequestCodeAsync(typed);

        Assert.Equal(StatusCodes.Status200OK, (int)answer.Status);
        Assert.Single(rider.Messages());
        Assert.Equal([rider.Phone], await server.QueryAsync<string>(
            $"SELECT phone FROM identity.verification_codes WHERE phone = '{rider.Phone}'"));
    }

    [Theory]
    [InlineData("+14155550100", "malformed")]
    [InlineData("+963114123456", "malformed")]
    [InlineData("0114123456", "malformed")]
    [InlineData("+96394412345", "malformed")]
    [InlineData("+9639441234567", "malformed")]
    [InlineData("944123456", "malformed")]
    [InlineData("+963 944 123 456", "malformed")]
    [InlineData("+9639441234x6", "malformed")]
    [InlineData("", "required")]
    [InlineData("  ", "required")]
    public async Task Another_number_is_refused_and_no_sms_is_sent(string typed, string error)
    {
        const string Count = "SELECT count(*) FROM identity.verification_codes";
        var rider = server.Rider();
        var before = await server.QueryAsync<long>(Count);

        var answer = await rider.RequestCodeAsync(typed);

        Assert.Equal("400 common.validation_failed", AppUser.Short(answer));
        Assert.Equal(["phone: " + error], answer.FieldErrors());
        Assert.Equal(before, await server.QueryAsync<long>(Count));
    }

    // The code (AC-05-d)

    [Theory]
    [InlineData(120, "200")]
    [InlineData(121, Expired)]
    public async Task A_code_is_right_for_its_time_and_not_a_second_longer(int seconds, string expected)
    {
        var rider = server.Rider();
        var code = await rider.NewCodeAsync();

        server.Clock.Advance(TimeSpan.FromSeconds(seconds));

        Assert.Equal(expected, AppUser.Short(await rider.VerifyAsync(code)));
    }

    [Fact]
    public async Task After_the_last_wrong_attempt_the_right_code_is_refused_too()
    {
        var rider = server.Rider();
        var code = await rider.NewCodeAsync();

        var answers = new List<string>();
        for (var attempt = 0; attempt < 5; attempt++)
        {
            var answer = await rider.VerifyAsync(Wrong(code));
            answers.Add($"{AppUser.Short(answer)} {answer.Member("attemptsLeft")}".Trim());
        }

        Assert.Equal(
            ["422 identity.code_wrong 4", "422 identity.code_wrong 3", "422 identity.code_wrong 2", "422 identity.code_wrong 1", Expired],
            answers);
        Assert.Equal(Expired, AppUser.Short(await rider.VerifyAsync(code)));
    }

    [Fact]
    public async Task Attempts_at_the_same_moment_are_counted_one_by_one()
    {
        var rider = server.Rider();
        var code = await rider.NewCodeAsync();

        var answers = await Task.WhenAll(Enumerable.Range(0, 12).Select(_ => rider.VerifyAsync(Wrong(code))));

        Assert.Equal(["1", "2", "3", "4"], answers.Select(answer => answer.Member("attemptsLeft")).OfType<string>().Order(StringComparer.Ordinal));
        Assert.Equal(8, answers.Count(answer => AppUser.Short(answer) == Expired));
        Assert.Equal(Expired, AppUser.Short(await rider.VerifyAsync(code)));
    }

    [Fact]
    public async Task A_code_works_once()
    {
        var rider = server.Rider();
        var code = await rider.NewCodeAsync();

        Assert.Equal("200", AppUser.Short(await rider.VerifyAsync(code)));
        Assert.Equal(Expired, AppUser.Short(await rider.VerifyAsync(code)));
    }

    [Fact]
    public async Task A_new_code_makes_the_previous_one_void()
    {
        var rider = server.Rider();
        var first = await rider.NewCodeAsync();
        var second = await rider.NewCodeAsync();
        if (first == second)
        {
            second = await rider.NewCodeAsync();
        }

        Assert.Equal("422 identity.code_wrong", AppUser.Short(await rider.VerifyAsync(first)));
        Assert.Equal("200", AppUser.Short(await rider.VerifyAsync(second)));
    }

    [Theory]
    [InlineData("12a456", "malformed")]
    [InlineData("12345", "malformed")]
    [InlineData("123456789", "malformed")]
    [InlineData("", "required")]
    public async Task A_text_that_can_be_no_code_costs_no_attempt(string typed, string error)
    {
        var rider = server.Rider();
        var code = await rider.NewCodeAsync();

        var refused = await rider.VerifyAsync(typed);

        Assert.Equal(["code: " + error], refused.FieldErrors());
        Assert.Equal("4", (await rider.VerifyAsync(Wrong(code))).Member("attemptsLeft"));
    }

    [Fact]
    public async Task A_code_can_be_typed_in_arabic_digits()
    {
        var rider = server.Rider();
        var code = await rider.NewCodeAsync();

        Assert.Equal("200", AppUser.Short(await rider.VerifyAsync(With(code, '\u0660'))));
    }

    [Fact]
    public async Task A_sign_in_needs_the_number_the_code_and_the_device()
    {
        var answer = await server.Rider().PostAsync("/auth/otp/verify", new { });

        Assert.Equal(["code: required", "deviceId: required", "phone: required"], answer.FieldErrors());
    }

    // The limit of the messages (AC-05-d)

    [Fact]
    public async Task The_fourth_message_of_a_window_is_refused_until_the_first_one_leaves_it()
    {
        var rider = server.Rider();
        var pauses = new List<string?>();
        for (var message = 0; message < 3; message++)
        {
            var sent = await rider.RequestCodeAsync();
            Assert.Equal("120", sent.Member("codeEndsInSeconds"));
            pauses.Add(sent.Member("newCodeInSeconds"));
            server.Clock.Advance(TimeSpan.FromSeconds(60));
        }

        // The window still has room after the first and the second. After the third it is full for 600 - 120 seconds.
        Assert.Equal(["0", "0", "480"], pauses);

        var refused = await rider.RequestCodeAsync();
        Assert.Equal("429 common.rate_limited", AppUser.Short(refused));
        Assert.Equal(TimeSpan.FromSeconds(420), refused.Headers.RetryAfter?.Delta);

        server.Clock.Advance(TimeSpan.FromSeconds(419));
        var almost = await rider.RequestCodeAsync();
        Assert.Equal("429 common.rate_limited", AppUser.Short(almost));
        Assert.Equal(TimeSpan.FromSeconds(1), almost.Headers.RetryAfter?.Delta);
        Assert.Equal(3, rider.Messages().Count);

        server.Clock.Advance(TimeSpan.FromSeconds(1));
        Assert.Equal("200", AppUser.Short(await rider.RequestCodeAsync()));
        Assert.Equal(4, rider.Messages().Count);
    }

    [Fact]
    public async Task Of_requests_at_the_same_moment_only_three_pass()
    {
        var rider = server.Rider();

        var answers = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => rider.RequestCodeAsync()));

        Assert.Equal(3, answers.Count(answer => AppUser.Short(answer) == "200"));
        Assert.Equal(7, answers.Count(answer => AppUser.Short(answer) == "429 common.rate_limited"));
        Assert.Equal(3, rider.Messages().Count);
        Assert.Equal([1L], await server.QueryAsync<long>(
            $"SELECT count(*) FROM identity.verification_codes WHERE phone = '{rider.Phone}' AND ended_at IS NULL"));
    }

    [Fact]
    public async Task The_messages_of_both_apps_to_one_number_count_together()
    {
        var driver = await server.DriverAsync();
        var rider = server.Rider(driver.Phone);

        await rider.NewCodeAsync();
        await driver.NewCodeAsync();
        await rider.NewCodeAsync();

        Assert.Equal("429 common.rate_limited", AppUser.Short(await driver.RequestCodeAsync()));
    }

    [Fact]
    public async Task A_code_of_one_app_opens_nothing_in_the_other()
    {
        var driver = await server.DriverAsync();
        var rider = server.Rider(driver.Phone);

        var code = await rider.NewCodeAsync();

        Assert.Equal(Expired, AppUser.Short(await driver.VerifyAsync(code)));
        Assert.Equal("200", AppUser.Short(await rider.VerifyAsync(code)));
    }

    // The driver app (AC-05-f), the text (AC-05-g) and the settings

    [Fact]
    public async Task An_unknown_number_in_the_driver_app_gets_its_own_error_and_nothing_happens()
    {
        var driver = new AppUser(server, "driver", IdentityServer.NewPhone(), "ar");

        Assert.Equal("403 identity.driver_not_registered", AppUser.Short(await driver.RequestCodeAsync()));
        Assert.Equal(Expired, AppUser.Short(await driver.VerifyAsync("123456")));

        Assert.Empty(driver.Messages());
        Assert.Equal([0L, 0L, 0L], await server.QueryAsync<long>(string.Join(
            " UNION ALL ",
            ((string[])["riders", "drivers", "verification_codes"]).Select(table => $"SELECT count(*) FROM identity.{table} WHERE phone = '{driver.Phone}'"))));
    }

    [Theory]
    [InlineData("ar", "رمز التحقق: {0}. صالح لمدة دقيقتين. لا تشاركه مع أحد.")]
    [InlineData("en", "Verification code: {0}. Valid for 2 minutes. Do not share it.")]
    public async Task The_sms_is_in_the_language_of_the_request(string language, string text)
    {
        var rider = server.Rider(language: language);

        var code = await rider.NewCodeAsync();

        Assert.Equal([string.Format(CultureInfo.InvariantCulture, text, code)], rider.Messages());
    }

    [Fact]
    public async Task The_settings_decide_about_the_next_code()
    {
        await SetAsync("cfg.auth.otp_length", "8", 0);
        await SetAsync("cfg.auth.otp_ttl_s", "330", 0);
        await SetAsync("cfg.auth.otp_max_attempts", "3", 0);
        try
        {
            var rider = server.Rider(language: "en");
            var code = await rider.NewCodeAsync();

            Assert.Equal(8, code.Length);
            Assert.Contains("Valid for 5 minutes", rider.Messages()[0], StringComparison.Ordinal);
            Assert.Equal("2", (await rider.VerifyAsync(Wrong(code))).Member("attemptsLeft"));
            server.Clock.Advance(TimeSpan.FromSeconds(330));
            Assert.Equal("200", AppUser.Short(await rider.VerifyAsync(code)));
        }
        finally
        {
            await SetAsync("cfg.auth.otp_length", "6", 1);
            await SetAsync("cfg.auth.otp_ttl_s", "120", 1);
            await SetAsync("cfg.auth.otp_max_attempts", "5", 1);
        }
    }

    private async Task SetAsync(string key, string value, long rowVersion)
    {
        await using var scope = server.Host.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<SettingService>()
            .ChangeAsync(new(key, "global", value, rowVersion), TestContext.Current.CancellationToken);
    }

    /// <summary>A code of the same length with another last digit.</summary>
    internal static string Wrong(string code) => code[..^1] + (code[^1] == '0' ? '1' : '0');

    private static string With(string text, char zero) =>
        string.Concat(text.Select(letter => char.IsAsciiDigit(letter) ? (char)(zero + (letter - '0')) : letter));
}
