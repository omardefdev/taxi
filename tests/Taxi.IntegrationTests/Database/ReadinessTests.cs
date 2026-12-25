using System.Net;
using Taxi.IntegrationTests.Support;

namespace Taxi.IntegrationTests.Database;

public class ReadinessTests(TestDatabase database) : IClassFixture<TestDatabase>
{
    [Fact]
    public async Task Ready_answers_200_with_the_database()
    {
        await using var host = new TaxiHost(database.Connection);
        using var client = host.CreateClient();

        using var response = await client.GetAsync(
            new Uri("/health/ready", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(
            """{"status":"ok","version":"none"}""", await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }
}
