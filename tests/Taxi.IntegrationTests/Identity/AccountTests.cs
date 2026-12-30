using Taxi.IntegrationTests.Support;
using Taxi.Shared.Errors;

namespace Taxi.IntegrationTests.Identity;

/// <summary>Registration, profiles and the accounts of drivers: AC-05-e, AC-05-f and AC-05-g.</summary>
public sealed class AccountTests(IdentityServer server) : IClassFixture<IdentityServer>
{
    // The registration (AC-05-e)

    [Fact]
    public async Task A_new_number_becomes_a_rider_who_is_active_after_the_registration()
    {
        var rider = server.Rider();

        Assert.Equal("Registering", (await rider.SignInAsync()).Member("accountState"));
        Assert.Equal(["Registering"], await StateAsync(rider));
        Assert.Equal("""{"name":null,"language":"ar","accountState":"Registering"}""", (await rider.AskAsync("/rider/profile")).Text);

        // The person closed the app here. The next sign-in continues at the registration.
        Assert.Equal("Registering", (await rider.SignInAsync()).Member("accountState"));

        var registered = await rider.PostAsync("/rider/registration", new { name = "  ليلى   حداد " });
        Assert.Equal("""{"name":"ليلى حداد","language":"ar","accountState":"Registering"}""", registered.Text);
        await rider.AcceptAsync("Terms");
        Assert.Equal(["Registering ليلى حداد"], await StateAsync(rider, "name"));
        // The person closed the app at the second document.
        server.Clock.Advance(TimeSpan.FromMinutes(11));
        Assert.Equal("Registering", (await rider.SignInAsync()).Member("accountState"));
        await rider.AcceptAsync("PrivacyPolicy");
        Assert.Equal(["Active ليلى حداد"], await StateAsync(rider, "name"));
        Assert.Equal("Active", (await rider.SignInAsync()).Member("accountState"));
    }

    [Fact]
    public async Task A_second_registration_changes_nothing()
    {
        var rider = await server.Rider().EnterAsync();

        var again = await rider.PostAsync("/rider/registration", new { name = "Somebody Else" });

        Assert.Equal("ليلى حداد", again.Member("name"));
        Assert.Equal(["Active ليلى حداد"], await StateAsync(rider, "name"));
    }

    [Theory]
    [InlineData("", "name: required")]
    [InlineData("  ", "name: required")]
    [InlineData("ل", "name: out_of_range")]
    [InlineData("Omar 2", "name: malformed")]
    [InlineData("<b>Omar</b>", "name: malformed")]
    public async Task A_text_that_is_no_name_does_not_finish_the_registration(string name, string error)
    {
        var rider = server.Rider();
        await rider.SignInAsync();

        Assert.Equal([error], (await rider.PostAsync("/rider/registration", new { name })).FieldErrors());
        Assert.Equal(["Registering"], await StateAsync(rider));
    }

    // The profiles (AC-05-g)

    [Fact]
    public async Task The_language_of_a_rider_comes_back_on_another_device()
    {
        var rider = await server.Rider().EnterAsync();

        var changed = await rider.PatchAsync("/rider/profile", new { language = "en" });
        Assert.Equal("""{"name":"ليلى حداد","language":"en","accountState":"Active"}""", changed.Text);

        var another = await rider.OnAnotherDevice().EnterAsync();
        Assert.Equal("en", (await another.AskAsync("/rider/profile")).Member("language"));
    }

    [Fact]
    public async Task A_new_rider_has_the_language_of_the_app()
    {
        var rider = server.Rider(language: "en");
        await rider.SignInAsync();

        Assert.Equal("en", (await rider.AskAsync("/rider/profile")).Member("language"));
    }

    [Fact]
    public async Task A_rider_changes_the_name_and_what_is_left_out_stays()
    {
        var rider = await server.Rider().EnterAsync();

        Assert.Equal("Laila O’Neil-حداد", (await rider.PatchAsync("/rider/profile", new { name = "Laila O’Neil-حداد" })).Member("name"));
        Assert.Equal("""{"name":"Laila O’Neil-حداد","language":"ar","accountState":"Active"}""", (await rider.PatchAsync("/rider/profile", new { })).Text);
        Assert.Equal(["name: out_of_range"], (await rider.PatchAsync("/rider/profile", new { name = "x" })).FieldErrors());
        Assert.Equal(["language: malformed"], (await rider.PatchAsync("/rider/profile", new { language = "fr" })).FieldErrors());
    }

    [Fact]
    public async Task Before_the_registration_the_language_can_change_and_the_name_cannot()
    {
        var rider = server.Rider();
        await rider.SignInAsync();

        Assert.Equal("en", (await rider.PatchAsync("/rider/profile", new { language = "en" })).Member("language"));
        Assert.Equal("403 identity.consent_required", AppUser.Short(await rider.PatchAsync("/rider/profile", new { name = "Laila", language = "ar" })));
        Assert.Equal("""{"name":null,"language":"en","accountState":"Registering"}""", (await rider.AskAsync("/rider/profile")).Text);
    }

    [Fact]
    public async Task A_driver_changes_the_language_and_nothing_else()
    {
        var driver = await (await server.DriverAsync()).EnterAsync();
        Assert.Equal("""{"name":"سامر حداد","language":"ar"}""", (await driver.AskAsync("/driver/profile")).Text);

        var changed = await driver.PatchAsync("/driver/profile", new { language = "en", name = "Somebody Else" });

        Assert.Equal("""{"name":"سامر حداد","language":"en"}""", changed.Text);
        var another = await driver.OnAnotherDevice().EnterAsync();
        Assert.Equal("en", (await another.AskAsync("/driver/profile")).Member("language"));
    }

    [Fact]
    public async Task Changes_of_one_profile_at_the_same_moment_are_all_kept()
    {
        var rider = await server.Rider().EnterAsync();

        var answers = await Task.WhenAll(
            Enumerable.Range(0, 6).Select(number => number % 2 == 0
                ? rider.PatchAsync("/rider/profile", new { name = "Laila Haddad" })
                : rider.PatchAsync("/rider/profile", new { language = "en" })));

        Assert.All(answers, answer => Assert.Equal("200", AppUser.Short(answer)));
        Assert.Equal("""{"name":"Laila Haddad","language":"en","accountState":"Active"}""", (await rider.AskAsync("/rider/profile")).Text);
    }

    // The accounts of drivers (AC-05-f)

    [Fact]
    public async Task A_driver_that_staff_created_signs_in()
    {
        var driver = await server.DriverAsync();

        Assert.Equal("Active", (await driver.SignInAsync()).Member("accountState"));
        Assert.Equal("200", await driver.TryAsync("/driver/caller"));
    }

    [Fact]
    public async Task One_number_is_a_rider_and_a_driver_and_the_two_know_nothing_of_each_other()
    {
        var driver = await (await server.DriverAsync()).EnterAsync();
        var rider = await server.Rider(driver.Phone).EnterAsync();

        Assert.Equal("ليلى حداد", (await rider.AskAsync("/rider/profile")).Member("name"));
        Assert.Equal("سامر حداد", (await driver.AskAsync("/driver/profile")).Member("name"));
        Assert.Equal("200", await driver.TryAsync("/driver/caller"));
        await rider.SignOutAsync();
        Assert.Equal("200", await driver.TryAsync("/driver/caller"));
    }

    [Fact]
    public async Task A_second_driver_with_the_same_number_is_refused()
    {
        var driver = await server.DriverAsync();

        var failure = await Assert.ThrowsAsync<AppException>(() => server.AddDriverAsync("0" + driver.Phone[4..]));

        Assert.Equal("identity.driver_exists", failure.Error.Code);
    }

    [Fact]
    public async Task A_driver_needs_a_number_that_can_sign_in_and_a_name()
    {
        var failure = await Assert.ThrowsAsync<AppException>(() => server.AddDriverAsync("+14155550100", " "));

        Assert.Equal(["name required", "phone malformed"], failure.Fields!.Select(field => $"{field.Key} {field.Value.Single().Code}"));
    }

    [Fact]
    public async Task The_command_creates_a_driver_who_signs_in()
    {
        var driver = new AppUser(server, "driver", IdentityServer.NewPhone(), "ar");

        var (exitCode, output, errors) = await CommandAsync("Testing", "0" + driver.Phone[4..], "سامر", "حداد");

        Assert.Equal((0, ""), (exitCode, errors));
        Assert.Contains("can sign in now", output, StringComparison.Ordinal);
        await driver.SignInAsync();
        Assert.Equal("سامر حداد", (await driver.AskAsync("/driver/profile")).Member("name"));

        // The same driver a second time.
        (exitCode, _, errors) = await CommandAsync("Testing", driver.Phone, "Samer");
        Assert.Equal((1, "The driver exists."), (exitCode, errors.Trim()));
    }

    [Theory]
    [InlineData("Production", "0944123456", "Samer", "refused in Production")]
    [InlineData("Testing", "0114123456", "Samer", "phone: The value does not have the right form.")]
    [InlineData("Testing", "0944123456", null, "Usage: add-driver <phone number> <name>")]
    public async Task The_command_refuses_and_says_why(string environment, string phone, string? name, string reason)
    {
        const string Count = "SELECT count(*) FROM identity.drivers";
        var before = await server.QueryAsync<long>(Count);

        var (exitCode, _, errors) = await CommandAsync(environment, name is null ? [phone] : [phone, name]);

        Assert.Equal(1, exitCode);
        Assert.Contains(reason, errors, StringComparison.Ordinal);
        Assert.Equal(before, await server.QueryAsync<long>(Count));
    }

    private Task<(int ExitCode, string Output, string Errors)> CommandAsync(string environment, params string[] words) =>
        HostProcess.RunAsync(["add-driver", .. words, "--environment", environment, "--ConnectionStrings:Taxi=" + server.Connection]);

    private Task<List<string>> StateAsync(AppUser rider, string? column = null) => server.QueryAsync<string>(
        $"SELECT concat_ws(' ', state, {column ?? "NULL"}) FROM identity.riders WHERE phone = '{rider.Phone}'");
}
