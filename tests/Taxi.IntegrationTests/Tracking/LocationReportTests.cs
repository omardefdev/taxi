using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Support;

namespace Taxi.IntegrationTests.Tracking;

/// <summary><c>Taxi.Host location-report</c> as a process of its own (AC-09-g).</summary>
public sealed class LocationReportTests(IdentityServer server) : IClassFixture<IdentityServer>
{
    /// <summary>
    /// Five minutes in a trip. The first two minutes arrive at once, the next one never, and the last
    /// two late. One point is a mock location.
    /// </summary>
    [Fact]
    public async Task The_report_counts_what_arrived_and_shows_no_place()
    {
        var driver = await (await server.DriverAsync()).EnterAsync();
        var start = new DateTimeOffset(server.Clock.GetUtcNow().AddMinutes(-10).Ticks / TimeSpan.TicksPerSecond * TimeSpan.TicksPerSecond, TimeSpan.Zero);
        await SendAtAsync(driver, start, 24, start.AddMinutes(2));
        await SendAtAsync(driver, start.AddMinutes(3), 24, start.AddMinutes(8), withMock: true);

        var (exitCode, output, errors) = await CommandAsync("Testing", "0" + driver.Phone[4..], Text(start), Text(start.AddMinutes(5)));

        Assert.Equal((0, ""), (exitCode, errors));
        Assert.Equal(
            [
                $"Measured from {Text(start)} to {Text(start.AddMinutes(5))}",
                "points    48",
                "expected  60, one in 5.0 s",
                "share     80.0 percent",
                "mock      1",
                "verdicts  Accepted 47, Clock 0, Mock 1, Accuracy 0, Speed 0",
                "delay     5.0 s at least, 120.0 s for half, 290.0 s for 95 percent, 300.0 s at most",
                "gaps      1, longer than 7.5 s",
                $"  from {Text(start.AddSeconds(115))} for 65.0 s",
            ],
            output.ReplaceLineEndings("\n").TrimEnd('\n').Split('\n').SkipWhile(line => !line.StartsWith("Measured", StringComparison.Ordinal)));
        Assert.DoesNotContain("33.5", output, StringComparison.Ordinal);
        Assert.DoesNotContain("36.3", output, StringComparison.Ordinal);

        // With another interval, over a span that begins before the first point and ends after the last one.
        (_, output, _) = await CommandAsync(
            "Testing", "0" + driver.Phone[4..], Text(start.AddMinutes(-1)), Text(start.AddMinutes(6)), "30");
        Assert.Contains("expected  14, one in 30.0 s", output, StringComparison.Ordinal);
        Assert.Contains("gaps      3, longer than 45.0 s", output, StringComparison.Ordinal);
        Assert.Contains($"  from {Text(start.AddMinutes(-1))} for 60.0 s", output, StringComparison.Ordinal);
        Assert.Contains($"  from {Text(start.AddSeconds(295))} for 65.0 s", output, StringComparison.Ordinal);
    }

    /// <summary>The command has the clock of the computer, on which nothing of this driver arrived.</summary>
    [Fact]
    public async Task Without_a_point_the_whole_span_is_a_gap()
    {
        var driver = await server.DriverAsync();

        // In Staging, where the gate G0 reads it.
        var (exitCode, output, _) = await CommandAsync("Staging", "0" + driver.Phone[4..], "last", "10");

        Assert.Equal(0, exitCode);
        Assert.Contains("points    0", output, StringComparison.Ordinal);
        Assert.Contains("expected  120, one in 5.0 s", output, StringComparison.Ordinal);
        Assert.Contains("share     0.0 percent", output, StringComparison.Ordinal);
        Assert.Contains("delay     none, because no point arrived", output, StringComparison.Ordinal);
        Assert.Contains(" for 600.0 s", output, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Production", "0944123456 last 10", "location-report is refused in Production.")]
    [InlineData("Testing", "0944000000 last 10", "No driver has this number.")]
    [InlineData("Testing", "0114123456 last 10", "phone: The value does not have the right form.")]
    [InlineData("Testing", "0944123456", "Usage: location-report <phone number> <from> <to> [<seconds>]")]
    [InlineData("Testing", "0944123456 last 0", "Usage: location-report")]
    [InlineData("Testing", "0944123456 last 10 five", "Usage: location-report")]
    [InlineData("Testing", "0944123456 last 10 0", "Usage: location-report")]
    [InlineData("Testing", "0944123456 2027-03-01T10:00:00 2027-03-01T11:00:00Z", "Usage: location-report")]
    [InlineData("Testing", "0944123456 2027-03-01T11:00:00Z 2027-03-01T10:00:00Z", "Usage: location-report")]
    public async Task The_command_refuses_and_says_why(string environment, string words, string reason)
    {
        var (exitCode, output, errors) = await CommandAsync(environment, words.Split(' '));

        Assert.Equal(1, exitCode);
        Assert.Contains(reason, errors, StringComparison.Ordinal);
        Assert.DoesNotContain("points", output, StringComparison.Ordinal);
    }

    /// <summary>Sends points that are five seconds apart, so that they arrive at the given time.</summary>
    private async Task SendAtAsync(AppUser driver, DateTimeOffset first, int count, DateTimeOffset arrival, bool withMock = false)
    {
        var batch = Points.Batch(first, count);
        if (withMock)
        {
            batch["points"]![0]!["isMock"] = true;
        }

        Assert.Equal($"{count} 0", await driver.SendAndCountAsync(batch));
        // The clock of the server stands at one time for the whole class, so the arrival is moved in the table.
        await server.QueryAsync<DateTimeOffset>(
            $"""
            UPDATE tracking.location_pings SET received_at = '{Points.Text(arrival)}'
            WHERE driver_id = '{await server.AccountOfAsync(driver)}' AND measured_at >= '{Points.Text(first)}' RETURNING received_at
            """);
    }

    private static string Text(DateTimeOffset time) => time.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", System.Globalization.CultureInfo.InvariantCulture);

    private Task<(int ExitCode, string Output, string Errors)> CommandAsync(string environment, params string[] words) =>
        HostProcess.RunAsync(["location-report", .. words, "--environment", environment, "--ConnectionStrings:Taxi=" + server.Connection]);
}
