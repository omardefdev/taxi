using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Taxi.Host;
using Taxi.IntegrationTests.Support;
using Taxi.Shared;

namespace Taxi.IntegrationTests;

/// <summary>The host without a database: it starts, and it says what it cannot do.</summary>
public sealed class HostTests : IAsyncDisposable
{
    private readonly TaxiHost _factory = new(TaxiHost.NoDatabase);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Health_answers_200_with_its_body()
    {
        using var client = _factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/health", UriKind.Relative), Cancellation);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("""{"status":"ok","version":"none"}""", await response.Content.ReadAsStringAsync(Cancellation));
        Assert.Equal(HealthResponse.Ok("none"), await response.Content.ReadFromJsonAsync<HealthResponse>(Cancellation));
    }

    [Fact]
    public async Task Ready_answers_503_without_the_database()
    {
        using var client = _factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/health/ready", UriKind.Relative), Cancellation);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal("""{"status":"unavailable","version":"none"}""", await response.Content.ReadAsStringAsync(Cancellation));
    }

    [Fact]
    public void The_host_holds_the_nine_modules_in_the_order_of_the_build_plan()
    {
        string[] expected =
        [
            "Identity", "Catalog", "Trips", "Dispatch", "Tracking", "Payments", "Messaging", "Support", "Admin",
        ];

        var modules = _factory.Services.GetServices<IModule>().Select(module => module.Name);

        Assert.Equal(expected, modules);
    }

    [Theory]
    [InlineData("/api/v1")]
    [InlineData("/api/v1/nothing")]
    [InlineData("/api/v1/health")]
    public async Task A_path_that_nobody_maps_answers_404(string path)
    {
        using var client = _factory.CreateClient();

        using var response = await client.GetAsync(new Uri(path, UriKind.Relative), Cancellation);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    public ValueTask DisposeAsync() => _factory.DisposeAsync();
}
