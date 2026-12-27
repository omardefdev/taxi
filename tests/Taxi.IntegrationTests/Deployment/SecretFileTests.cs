using Taxi.Host.Deployment;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Support;

namespace Taxi.IntegrationTests.Deployment;

/// <summary>AC-13-d and PLAN-13 section 3.7: a secret comes as a file, and shows nowhere.</summary>
public sealed class SecretFileTests(IdentityServer server) : IClassFixture<IdentityServer>, IDisposable
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("taxi-tests-");

    [Fact]
    public async Task A_command_finds_the_database_through_the_folder_and_a_file_goes_before_another_source()
    {
        Write("ConnectionStrings__Taxi", server.Connection + "\n");

        // In Staging, where a person of the team runs it.
        var (exitCode, output, errors) = await HostProcess.RunAsync(
            "add-driver", IdentityServer.NewPhone(), "سامر", "--environment", "Staging",
            "--ConnectionStrings:Taxi=" + TaxiHost.NoDatabase, $"--{SecretFiles.FolderSetting}={_folder.FullName}");

        Assert.Equal((0, ""), (exitCode, errors));
        Assert.Contains("can sign in now", output, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("ConnectionStrings__Taxi", "Host=database;Password=first;the-rest-of-it=1", "The setting ConnectionStrings:Taxi is no connection string.")]
    [InlineData("ConnectionStrings__Taxi", "Host=database;Port=the-rest-of-it", "The setting ConnectionStrings:Taxi is no connection string.")]
    [InlineData("ConnectionStrings__Store", "store:6379,password=first,the-rest-of-it=1", "The setting ConnectionStrings:Store is no address of a store.")]
    [InlineData("ConnectionStrings__Store", "", "The setting ConnectionStrings:Store is missing.")]
    [InlineData("Identity__SigningKeys__Current", "the-rest-of-it", "The setting Identity:SigningKeys:Current is no base64")]
    [InlineData("Identity__PanelKeys__Current", "the-rest-of-it", "The setting Identity:PanelKeys:Current is no base64")]
    public async Task A_broken_secret_stops_the_start_and_is_in_no_message(string file, string text, string reason)
    {
        Write("ConnectionStrings__Taxi", server.Connection);
        // Nobody listens there. A store that is away stops no start.
        Write("ConnectionStrings__Store", "127.0.0.1:1,password=none");
        Write("Identity__SigningKeys__Current", TaxiHost.NewKey());
        Write("Identity__PanelKeys__Current", TaxiHost.NewKey());
        Write(file, text);

        var (exitCode, output, errors) = await HostProcess.RunAsync(
            "--environment", "Staging", "--urls", "http://127.0.0.1:0", $"--{SecretFiles.FolderSetting}={_folder.FullName}",
            "--Public:Address=" + TaxiHost.PublicAddress, "--Public:Proxy=" + TaxiHost.NoProxy,
            "--Maps:RouteService=" + TaxiHost.NoMapService, "--Maps:SearchService=" + TaxiHost.NoMapService,
            "--Maps:MapService=" + TaxiHost.MapOfClients, "--Maps:FirstView=" + TaxiHost.FirstView, "--Store:Prefix=test");

        Assert.NotEqual(0, exitCode);
        Assert.Contains(reason, output + errors, StringComparison.Ordinal);
        Assert.DoesNotContain("the-rest-of-it", output + errors, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_folder_that_is_named_and_missing_stops_the_start()
    {
        var missing = Path.Combine(_folder.FullName, "nothing");

        var (exitCode, _, errors) = await HostProcess.RunAsync("migrate", "--environment", "Staging", $"--{SecretFiles.FolderSetting}={missing}");

        Assert.NotEqual(0, exitCode);
        Assert.Contains(missing, errors, StringComparison.Ordinal);
    }

    public void Dispose() => _folder.Delete(recursive: true);

    private void Write(string name, string text) => File.WriteAllText(Path.Combine(_folder.FullName, name), text);
}
