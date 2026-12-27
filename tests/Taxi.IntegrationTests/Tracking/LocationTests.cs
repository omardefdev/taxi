using System.Text.Json.Nodes;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Admin.Application;
using Taxi.Modules.Tracking.Api;

namespace Taxi.IntegrationTests.Tracking;

/// <summary>The path of the locations (AC-09-c, AC-09-d, AC-17-i and AC-17-j).</summary>
public sealed class LocationTests(IdentityServer server) : IClassFixture<IdentityServer>
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    private DateTimeOffset Now => server.Clock.GetUtcNow();

    [Fact]
    public async Task A_batch_is_stored_with_every_fact_and_the_time_of_its_arrival()
    {
        var driver = await EnterAsync();
        var first = Now.AddMinutes(-3);
        var bare = new JsonObject
        {
            ["measuredAt"] = Points.Text(first.AddSeconds(5)),
            ["place"] = new JsonObject { ["lat"] = -33.5, ["lng"] = -70.654321 },
            ["isMock"] = true,
        };
        var sent = first.AddMinutes(2);

        // The order of the points does not matter.
        Assert.Equal("2 0", await driver.SendAndCountAsync(Points.BatchOf(sent, [bare, Points.Point(first)])));

        Assert.Equal(
            [
                $"{Points.Text(first)} POINT(36.3 33.5) 6 11.25 87.5 false {Points.Text(sent)} {Points.Text(Now)}",
                $"{Points.Text(first.AddSeconds(5))} POINT(-70.654321 -33.5) - - - true {Points.Text(sent)} {Points.Text(Now)}",
            ],
            await server.QueryAsync<string>(
                $"""
                SELECT concat_ws(' ', {Utc("measured_at")}, ST_AsText(place), coalesce(accuracy_metres::text, '-'),
                    coalesce(speed_metres_per_second::text, '-'), coalesce(direction_degrees::text, '-'), is_mock::text,
                    {Utc("sent_at")}, {Utc("received_at")})
                FROM tracking.location_pings WHERE driver_id = '{await server.AccountOfAsync(driver)}' ORDER BY measured_at
                """));

        static string Utc(string column) => $"to_char({column} AT TIME ZONE 'UTC', 'YYYY-MM-DD\"T\"HH24:MI:SS.US\"Z\"')";
    }

    [Fact]
    public async Task A_point_that_is_known_is_counted_and_not_stored_again()
    {
        var driver = await EnterAsync();
        var first = Now.AddMinutes(-10);
        var batch = Points.Batch(first, 12);

        Assert.Equal("12 0", await driver.SendAndCountAsync(batch));
        Assert.Equal("0 12", await driver.SendAndCountAsync(batch));
        // Six old points and six new ones, and one of them twice.
        var overlapping = Points.Batch(first.AddSeconds(30), 12);
        ((JsonArray)overlapping["points"]!).Add((JsonNode)Points.Point(first.AddSeconds(60), index: 99));
        Assert.Equal("6 7", await driver.SendAndCountAsync(overlapping));

        Assert.Equal(18, await server.CountPointsAsync(driver));
    }

    [Fact]
    public async Task Points_of_two_drivers_with_one_time_are_two_points()
    {
        var one = await EnterAsync();
        var other = await EnterAsync();
        var batch = Points.Batch(Now.AddMinutes(-1), 3);

        Assert.Equal("3 0", await one.SendAndCountAsync(batch));
        Assert.Equal("3 0", await other.SendAndCountAsync(batch));

        Assert.Equal((3, 3), (await server.CountPointsAsync(one), await server.CountPointsAsync(other)));
    }

    [Fact]
    public async Task Of_batches_at_the_same_moment_each_point_is_stored_once()
    {
        var driver = await EnterAsync();
        var first = Now.AddHours(-1);

        // In both directions, so that a store without an order would block itself.
        var answers = await Task.WhenAll(Enumerable.Range(0, 8).Select(turn =>
        {
            var points = Enumerable.Range(0, 200).Select(index => Points.Point(first.AddSeconds(index), index));
            return driver.SendAndCountAsync(Points.BatchOf(Now, turn % 2 == 0 ? points : points.Reverse()));
        }));

        Assert.Equal(200, answers.Sum(answer => int.Parse(answer.Split(' ')[0], System.Globalization.CultureInfo.InvariantCulture)));
        Assert.Equal(200, await server.CountPointsAsync(driver));
    }

    /// <summary>AC-17-i and AC-17-j: no batch is refused for what its points are, and each point keeps its verdict.</summary>
    [Fact]
    public async Task A_batch_with_a_point_of_each_verdict_is_taken_and_a_second_time_changes_nothing()
    {
        var driver = await EnterAsync();
        // In a mixed order. The jump is judged from the first point, and the last one from there too.
        var jump = Points.Point(Now.AddSeconds(-10));
        jump["place"]!["lat"] = 33.545;
        var batch = Points.BatchOf(Now,
        [
            Points.Point(Now.AddSeconds(31)),
            jump,
            Points.Point(Now.AddSeconds(-5), index: 1),
            With(Points.Point(Now.AddSeconds(-15)), "isMock", true),
            With(Points.Point(Now.AddSeconds(-12)), "accuracyMetres", 80),
            Points.Point(Now.AddSeconds(-20)),
        ]);

        Assert.Equal("""{"newPoints":6,"knownPoints":0,"refusedPoints":4,"clockAheadSeconds":null}""", await AnswerOfAsync(driver, batch));
        string[] verdicts = ["-20 Accepted", "-15 Mock", "-12 Accuracy", "-10 Speed", "-5 Accepted", "31 Clock"];
        Assert.Equal(verdicts, await VerdictsAsync(driver));

        // With other settings every point would get another verdict, and a point that is known keeps its first one.
        await server.Host.SetAsync("cfg.security.mock_location_block", "off");
        await server.Host.SetAsync("cfg.tracking.max_accuracy_m", "500");
        Assert.Equal("""{"newPoints":0,"knownPoints":6,"refusedPoints":0,"clockAheadSeconds":null}""", await AnswerOfAsync(driver, batch));
        Assert.Equal(verdicts, await VerdictsAsync(driver));
        var other = await EnterAsync();
        Assert.Equal("""{"newPoints":6,"knownPoints":0,"refusedPoints":2,"clockAheadSeconds":null}""", await AnswerOfAsync(other, batch));
        Assert.Equal(["-20 Accepted", "-15 Accepted", "-12 Accepted", "-10 Speed", "-5 Accepted", "31 Clock"], await VerdictsAsync(other));
        await server.Host.SetAsync("cfg.security.mock_location_block", "on");
        await server.Host.SetAsync("cfg.tracking.max_accuracy_m", "50");
    }

    [Theory]
    [InlineData(30, "null")]
    [InlineData(31, "31")]
    [InlineData(-30, "null")]
    [InlineData(-31, "-31")]
    [InlineData(-300, "-300")]
    public async Task The_answer_says_how_far_the_clock_of_the_phone_is_away(int ahead, string seconds)
    {
        var driver = await EnterAsync();

        Assert.Equal(
            $$"""{"newPoints":1,"knownPoints":0,"refusedPoints":0,"clockAheadSeconds":{{seconds}}}""",
            await AnswerOfAsync(driver, Points.BatchOf(Now.AddSeconds(ahead), [Points.Point(Now.AddSeconds(-1))])));
    }

    /// <summary>One batch that the table cannot take would come again and again, and take the points of others with it.</summary>
    [Fact]
    public async Task The_strangest_numbers_that_have_their_form_are_stored()
    {
        var driver = await EnterAsync();
        var strange = Points.Point(Now);
        strange["measuredAt"] = "9999-12-31T23:59:59.9999999Z";
        strange["place"] = new JsonObject { ["lat"] = -90, ["lng"] = 180 };
        strange["accuracyMetres"] = int.MaxValue;
        strange["speedMetresPerSecond"] = double.MaxValue;
        var old = Points.Point(Now);
        old["measuredAt"] = "0001-01-01T00:00:00Z";
        old["speedMetresPerSecond"] = double.Epsilon;
        var batch = Points.BatchOf(Now, [strange, old, Points.Point(Now.AddYears(-1))]);

        batch["sentAt"] = "0001-01-01T00:00:01Z";
        Assert.Equal("3 0", await driver.SendAndCountAsync(batch));
        batch["sentAt"] = "9999-12-31T23:59:59.9999999Z";
        Assert.Equal("0 3", await driver.SendAndCountAsync(batch));
        Assert.Equal(3, await server.CountPointsAsync(driver));
    }

    [Fact]
    public async Task The_largest_batch_passes_whatever_the_setting_says()
    {
        await using (var scope = server.Host.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<SettingService>()
                .ChangeAsync(new("cfg.tracking.batch_max_points", "global", "10", RowVersion: 0), Cancellation);
        }

        var driver = await EnterAsync();

        Assert.Equal("500 0", await driver.SendAndCountAsync(Points.Batch(Now.AddHours(-1), 500)));
    }

    // Who may call

    [Fact]
    public async Task Only_a_driver_with_an_open_session_may_send()
    {
        var batch = Points.Batch(Now.AddMinutes(-1), 2);
        var rider = await server.Rider().EnterAsync();
        Assert.Equal("404 common.not_found", AppUser.Short(await rider.SendAsync(batch)));

        var stranger = await server.DriverAsync();
        Assert.Equal("401 identity.session_expired", AppUser.Short(await stranger.SendAsync(batch)));

        var gone = await EnterAsync();
        await gone.SignOutAsync();
        Assert.Equal("401 identity.session_expired", AppUser.Short(await gone.SendAsync(batch)));

        var late = await EnterAsync();
        server.Clock.Advance(TimeSpan.FromMinutes(16));
        Assert.Equal("401 identity.session_expired", AppUser.Short(await late.SendAsync(batch)));

        var blocked = await EnterAsync();
        await server.BlockAsync(blocked);
        Assert.Equal("403 identity.account_blocked", AppUser.Short(await blocked.SendAsync(batch)));

        foreach (var driver in (AppUser[])[stranger, gone, late, blocked])
        {
            Assert.Equal(0, await server.CountPointsAsync(driver));
        }
    }

    [Fact]
    public async Task A_request_without_the_headers_of_the_app_is_refused()
    {
        var driver = await EnterAsync();
        using var client = server.Host.CreateClient();
        using var content = System.Net.Http.Json.JsonContent.Create(Points.Batch(Now, 1));

        var answer = await client.SendAsync(
            HttpMethod.Post, "/api/v1" + Points.Path, content, ("Authorization", "Bearer " + driver.AccessToken));

        Assert.Equal("400 common.validation_failed", AppUser.Short(answer));
        Assert.Equal(["X-App: required", "X-App-Platform: required", "X-App-Version: required"], answer.FieldErrors());
        Assert.Equal(0, await server.CountPointsAsync(driver));
    }

    // What is refused

    public static TheoryData<string, string> WrongBatches => new()
    {
        { """{"sentAt":"T","points":[]}""", "points: out_of_range" },
        { """{"sentAt":"T"}""", "points: out_of_range" },
        { """{"sentAt":"T","points":null}""", "points: out_of_range" },
        { """{"points":[P]}""", "sentAt: required" },
        { """{"sentAt":"2027-03-01T10:00:00","points":[P]}""", "sentAt: malformed" },
        { """{"sentAt":"T","points":[P,null]}""", "points[1]: required" },
        { """{"sentAt":"T","points":[P,{"measuredAt":"2027-03-01T10:00:00","place":{"lat":33,"lng":36},"isMock":false}]}""", "points[1].measuredAt: malformed" },
        { """{"sentAt":"T","points":[P,{"measuredAt":"T","place":{"lat":90.1,"lng":36},"isMock":false}]}""", "points[1].place: malformed" },
        { """{"sentAt":"T","points":[P,{"measuredAt":"T","place":{"lat":33,"lng":-180.5},"isMock":false}]}""", "points[1].place: malformed" },
        { """{"sentAt":"T","points":[P,{"measuredAt":"T","place":{"lat":33},"isMock":false}]}""", "points[1].place: malformed" },
        { """{"sentAt":"T","points":[P,{"measuredAt":"T","place":null,"isMock":false}]}""", "points[1].place: required" },
        { """{"sentAt":"T","points":[P,{"measuredAt":"T","isMock":false}]}""", "points[1]: malformed" },
        { """{"sentAt":"T","points":[P,{"place":{"lat":33,"lng":36},"isMock":false}]}""", "points[1]: malformed" },
        { """{"sentAt":"T","points":[P,{"measuredAt":"T","place":{"lat":33,"lng":36}}]}""", "points[1]: malformed" },
        { """{"sentAt":"T","points":[P,{"measuredAt":"T","place":{"lat":33,"lng":36},"isMock":false,"accuracyMetres":-1}]}""", "points[1].accuracyMetres: out_of_range" },
        { """{"sentAt":"T","points":[P,{"measuredAt":"T","place":{"lat":33,"lng":36},"isMock":false,"accuracyMetres":4.5}]}""", "points[1].accuracyMetres: malformed" },
        { """{"sentAt":"T","points":[P,{"measuredAt":"T","place":{"lat":33,"lng":36},"isMock":false,"speedMetresPerSecond":-0.1}]}""", "points[1].speedMetresPerSecond: malformed" },
        { """{"sentAt":"T","points":[P,{"measuredAt":"T","place":{"lat":33,"lng":36},"isMock":false,"speedMetresPerSecond":1e999}]}""", "points[1].speedMetresPerSecond: malformed" },
        { """{"sentAt":"T","points":[P,{"measuredAt":"T","place":{"lat":33,"lng":36},"isMock":false,"directionDegrees":360.5}]}""", "points[1].directionDegrees: out_of_range" },
        { """[]""", "body: malformed" },
    };

    /// <summary>In each body T is the time of the test, and P a point that is right.</summary>
    [Theory]
    [MemberData(nameof(WrongBatches))]
    public async Task A_batch_with_a_wrong_form_is_refused_whole(string body, string expected)
    {
        var driver = await EnterAsync();
        var right = Points.Point(Now).ToJsonString();
        body = body.Replace("\"T\"", $"\"{Points.Text(Now.AddSeconds(5))}\"", StringComparison.Ordinal)
            .Replace("[P", "[" + right, StringComparison.Ordinal);

        var answer = await SendTextAsync(driver, body);

        Assert.Equal("400 common.validation_failed", AppUser.Short(answer));
        Assert.Equal([expected], answer.FieldErrors());
        Assert.Equal(0, await server.CountPointsAsync(driver));
    }

    [Fact]
    public async Task One_point_too_many_is_refused_and_nothing_is_stored()
    {
        var driver = await EnterAsync();

        var answer = await driver.SendAsync(Points.Batch(Now.AddHours(-1), 501));

        Assert.Equal(["points: out_of_range"], answer.FieldErrors());
        Assert.Contains("من 1 إلى 500", answer.Json.GetProperty("errors").GetProperty("points")[0].GetProperty("message").GetString(), StringComparison.Ordinal);
        Assert.Equal(0, await server.CountPointsAsync(driver));
    }

    /// <summary>The server in memory knows no limit of a body, so this one listens on a real port.</summary>
    [Fact]
    public async Task A_body_above_the_limit_is_refused_and_the_largest_batch_is_far_below_it()
    {
        await using var host = server.Start();
        host.UseKestrel(0);
        var driver = await EnterAsync();
        driver.Host = host;
        var full = Points.Batch(Now.AddHours(-1), 500).ToJsonString();
        Assert.InRange(full.Length, 1, LocationEndpoints.LargestBody / 2);

        var tooLarge = await SendTextAsync(driver, full + new string(' ', LocationEndpoints.LargestBody));
        Assert.Equal("413 common.payload_too_large", AppUser.Short(tooLarge));
        Assert.Equal(0, await server.CountPointsAsync(driver));

        Assert.Equal("200", AppUser.Short(await SendTextAsync(driver, full)));
        Assert.Equal(500, await server.CountPointsAsync(driver));
    }

    private async Task<AppUser> EnterAsync() => await (await server.DriverAsync()).EnterAsync();

    private static JsonObject With(JsonObject point, string name, JsonNode value)
    {
        point[name] = value;
        return point;
    }

    private static async Task<string> AnswerOfAsync(AppUser driver, JsonObject batch) => (await driver.SendAsync(batch)).Text;

    /// <summary>The seconds of each measurement from now on, with its verdict.</summary>
    private async Task<List<string>> VerdictsAsync(AppUser driver) => await server.QueryAsync<string>(
        $"""
        SELECT concat_ws(' ', round(extract(epoch FROM measured_at - '{Points.Text(Now)}'))::text, verdict)
        FROM tracking.location_pings WHERE driver_id = '{await server.AccountOfAsync(driver)}' ORDER BY measured_at
        """);

    private static async Task<Answer> SendTextAsync(AppUser driver, string body)
    {
        using var client = driver.Host.CreateClient();
        using var content = new StringContent(body, System.Text.Encoding.UTF8, "application/json");
        return await client.SendAsync(
            HttpMethod.Post,
            "/api/v1" + Points.Path,
            content,
            ("X-App", "driver"),
            ("X-App-Version", "1.0.0"),
            ("X-App-Platform", "android"),
            ("Authorization", "Bearer " + driver.AccessToken));
    }
}
