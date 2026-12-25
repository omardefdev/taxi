using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Taxi.Host.Deployment;
using Taxi.IntegrationTests.Support;

namespace Taxi.IntegrationTests.Deployment;

/// <summary>AC-13-d: which build a server is.</summary>
public sealed class VersionTests
{
    [Theory]
    [InlineData("4ed35671b2c3", "The server starts with the version 4ed35671b2c3")]
    [InlineData(null, "The server starts without a version")]
    public async Task The_version_is_in_the_log_at_the_start_and_at_the_path_of_health(string? version, string line)
    {
        var log = new CapturedLog();
        await using var host = new TaxiHost(TaxiHost.NoDatabase, builder =>
        {
            log.AddTo(builder);
            // Without the replacement it is the build of the tests, which has none.
            if (version is not null)
            {
                builder.ConfigureServices(services => services.AddSingleton(new ServerVersion(version)));
            }
        });
        using var client = host.CreateClient();

        Assert.Equal($$"""{"status":"ok","version":"{{version ?? "none"}}"}""", (await client.AskAsync("/health")).Text);
        Assert.Equal($$"""{"status":"unavailable","version":"{{version ?? "none"}}"}""", (await client.AskAsync("/health/ready")).Text);
        Assert.Single(log.Entries, entry => entry.GetProperty("message").GetString() == line);
    }

    [Fact]
    public void The_build_writes_the_version_into_the_program()
    {
        Assert.Equal("abc", ServerVersion.Of([new("Other", "x"), new("TaxiVersion", "abc")]).Text);
        Assert.Equal("none", ServerVersion.Of([new AssemblyMetadataAttribute("TaxiVersion", "")]).Text);
        Assert.Equal("none", ServerVersion.Of([]).Text);
        // The image of the server is the build that has one. The stage "deploy" of tools/ci.py asks it.
        Assert.Contains("""<AssemblyMetadata Include="TaxiVersion" Value="$(TaxiVersion)" />""", Repository.Read("src/Taxi.Host/Taxi.Host.csproj"), StringComparison.Ordinal);
    }
}
