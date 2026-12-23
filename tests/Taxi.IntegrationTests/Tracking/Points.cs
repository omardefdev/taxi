using System.Globalization;
using System.Text.Json.Nodes;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Support;

namespace Taxi.IntegrationTests.Tracking;

/// <summary>The batches of the driver app, with made-up places.</summary>
internal static class Points
{
    public const string Path = "/driver/locations";

    /// <summary>A body that the server takes: points that are five seconds apart.</summary>
    public static JsonObject Batch(DateTimeOffset first, int count, int secondsApart = 5) => BatchOf(
        first.AddSeconds((count * secondsApart) + 1),
        Enumerable.Range(0, count).Select(index => Point(first.AddSeconds(index * secondsApart), index)));

    public static JsonObject BatchOf(DateTimeOffset sentAt, IEnumerable<JsonObject> points) => new()
    {
        ["sentAt"] = Text(sentAt),
        ["points"] = new JsonArray([.. points]),
    };

    public static JsonObject Point(DateTimeOffset time, int index = 0) => new()
    {
        ["measuredAt"] = Text(time),
        ["place"] = new JsonObject { ["lat"] = 33.5 + (index * 0.0001), ["lng"] = 36.3 },
        ["accuracyMetres"] = 6,
        ["speedMetresPerSecond"] = 11.25,
        ["directionDegrees"] = 87.5,
        ["isMock"] = false,
    };

    public static string Text(DateTimeOffset time) => time.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.ffffff'Z'", CultureInfo.InvariantCulture);

    public static Task<Answer> SendAsync(this AppUser driver, JsonObject batch) => driver.PostAsync(Path, batch);

    /// <summary>What the server said of a batch: <c>new known</c>.</summary>
    public static async Task<string> SendAndCountAsync(this AppUser driver, JsonObject batch)
    {
        var answer = await driver.SendAsync(batch);
        Assert.True(answer.Status == System.Net.HttpStatusCode.OK, answer.Text);
        return $"{answer.Member("newPoints")} {answer.Member("knownPoints")}";
    }

    public static async Task<long> CountPointsAsync(this IdentityServer server, AppUser driver) => Assert.Single(await server.QueryAsync<long>(
        $"SELECT count(*) FROM tracking.location_pings WHERE driver_id = '{await server.AccountOfAsync(driver)}'"));
}
