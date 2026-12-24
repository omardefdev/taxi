using Taxi.IntegrationTests.Events;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Support;

namespace Taxi.IntegrationTests.Realtime;

/// <summary><c>Taxi.Host send-test-event</c> as a process of its own, beside a server that runs (AC-08-i).</summary>
public sealed class TestEventCommandTests(IdentityServer server) : IClassFixture<IdentityServer>
{
    private const string Stored = "SELECT count(*) FROM messaging.outbox_events";

    [Theory]
    [InlineData("rider", "Testing")]
    [InlineData("driver", "Staging")]
    public async Task The_command_reaches_the_open_connection_of_the_named_account(string app, string environment)
    {
        var user = await UserAsync(app);
        var other = await UserAsync(app);
        await using var channel = await ChannelClient.OfAsync(user);
        await using var ofOther = await ChannelClient.OfAsync(other);

        var (exitCode, output, errors) = await CommandAsync(environment, app, "0" + user.Phone[4..], "مرحباً", "hello");

        Assert.Equal((0, ""), (exitCode, errors));
        Assert.Contains("The event is stored.", output, StringComparison.Ordinal);
        await channel.WaitForAsync("مرحباً hello");
        Assert.Equal("ChannelTested", Assert.Single(channel.Events).GetProperty("type").GetString());
        Assert.Empty(ofOther.Events);
        // It went the way of every message of a module.
        await EventHost.WaitUntilAsync(async () => await server.QueryAsync<long>(Stored + " WHERE handled_at IS NULL") is [0]);
    }

    [Theory]
    [InlineData("Production", "rider 0944123456", "send-test-event is refused in Production.")]
    [InlineData("Testing", "rider 0944000000", "No rider has this number.")]
    [InlineData("Testing", "driver 0944000000 hello", "No driver has this number.")]
    [InlineData("Testing", "rider 0114123456", "phone: The value does not have the right form.")]
    [InlineData("Testing", "staff 0944123456", "Usage: send-test-event rider|driver <phone number> [<note>]")]
    [InlineData("Testing", "rider", "Usage: send-test-event rider|driver <phone number> [<note>]")]
    public async Task The_command_refuses_and_says_why(string environment, string words, string reason)
    {
        const string AboutNobody = Stored + " WHERE body -> 'data' ->> 'note' IN ('', 'hello')";

        var (exitCode, _, errors) = await CommandAsync(environment, words.Split(' '));

        Assert.Equal(1, exitCode);
        Assert.Contains(reason, errors, StringComparison.Ordinal);
        Assert.Equal([0L], await server.QueryAsync<long>(AboutNobody));
    }

    private async Task<AppUser> UserAsync(string app) =>
        await (app == "rider" ? server.Rider() : await server.DriverAsync()).EnterAsync();

    private Task<(int ExitCode, string Output, string Errors)> CommandAsync(string environment, params string[] words) =>
        HostProcess.RunAsync(["send-test-event", .. words, "--environment", environment, "--ConnectionStrings:Taxi=" + server.Connection]);
}
