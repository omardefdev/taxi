using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Taxi.Host;
using Taxi.Shared;

namespace Taxi.IntegrationTests;

public class HostTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Health_answers_200_with_its_body()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/health", UriKind.Relative), Cancellation);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("""{"status":"ok"}""", await response.Content.ReadAsStringAsync(Cancellation));
        Assert.Equal(HealthResponse.Ok, await response.Content.ReadFromJsonAsync<HealthResponse>(Cancellation));
    }

    [Fact]
    public void The_host_holds_the_nine_modules_in_the_order_of_the_build_plan()
    {
        string[] expected =
        [
            "Identity", "Catalog", "Trips", "Dispatch", "Tracking", "Payments", "Messaging", "Support", "Admin",
        ];

        var modules = factory.Services.GetServices<IModule>().Select(module => module.Name);

        Assert.Equal(expected, modules);
    }

    [Theory]
    [InlineData("/api/v1")]
    [InlineData("/api/v1/trips")]
    [InlineData("/api/v1/health")]
    public async Task A_path_that_nobody_maps_answers_404(string path)
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri(path, UriKind.Relative), Cancellation);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
