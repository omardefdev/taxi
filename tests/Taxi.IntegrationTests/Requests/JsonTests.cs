using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Taxi.IntegrationTests.Support;
using Taxi.Shared.Api;
using Taxi.Shared.Primitives;

namespace Taxi.IntegrationTests.Requests;

/// <summary>The rules of JSON and the primitives, as an app sees them in the interface.</summary>
public sealed class JsonTests : IAsyncDisposable
{
    private const string Body =
        """{"fareAmount":{"amount":"15000.50","currency":"SYP"},"pickup":{"lat":33.513807,"lng":36.276528},"tripState":"InProgress","startedAt":"2026-12-22T09:30:00Z","seats":4}""";

    private readonly TaxiHost _host = new(TaxiHost.NoDatabase, builder => ProbeModule.AddTo(builder, Map));

    private enum TripState
    {
        Requested,
        InProgress,
    }

    [Fact]
    public async Task A_body_comes_back_as_it_was_sent()
    {
        Assert.Equal(Body, (await EchoAsync(Body)).Text);
    }

    [Fact]
    public async Task A_time_with_an_offset_and_an_amount_without_decimals_come_back_in_their_one_form()
    {
        var sent = Body
            .Replace("2026-12-22T09:30:00Z", "2026-12-22T12:30:00.000+03:00", StringComparison.Ordinal)
            .Replace("15000.50", "15000.5", StringComparison.Ordinal);

        Assert.Equal(Body, (await EchoAsync(sent)).Text);
    }

    [Theory]
    [InlineData("\"15000.50\"", "15000.50", "fareAmount: malformed")]
    [InlineData("15000.50", "1.234", "fareAmount: malformed")]
    [InlineData("15000.50", "1,5", "fareAmount: malformed")]
    [InlineData("SYP", "syp", "fareAmount: malformed")]
    [InlineData("33.513807", "\"33.5\"", "pickup: malformed")]
    [InlineData("InProgress", "Flying", "tripState: malformed")]
    [InlineData("\"InProgress\"", "1", "tripState: malformed")]
    [InlineData("09:30:00Z", "09:30:00", "startedAt: malformed")]
    [InlineData("2026-12-22T09:30:00Z", "2026-12-22", "startedAt: malformed")]
    [InlineData("\"seats\":4", "\"seats\":\"4\"", "seats: malformed")]
    public async Task A_value_of_another_form_is_refused(string from, string to, string expected)
    {
        var answer = await EchoAsync(Body.Replace(from, to, StringComparison.Ordinal));

        Assert.Equal("common.validation_failed", answer.Member("code"));
        Assert.Equal([expected], answer.FieldErrors());
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    private async Task<Answer> EchoAsync(string body)
    {
        using var client = _host.CreateClient();
        using var content = new StringContent(body, Encoding.UTF8, "application/json");
        return await client.SendAsync(HttpMethod.Post, "/api/v1/public/echo", content);
    }

    private static void Map(IEndpointRouteBuilder endpoints) =>
        endpoints.MapApi().MapPost("/public/echo", (Trip trip) => TypedResults.Ok(trip));

    private sealed record Trip(Money? FareAmount, GeoPoint? Pickup, TripState TripState, DateTimeOffset StartedAt, int Seats);
}
