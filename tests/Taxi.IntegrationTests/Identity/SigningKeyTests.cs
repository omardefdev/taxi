using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Identity.Infrastructure;

namespace Taxi.IntegrationTests.Identity;

/// <summary>Where the keys of the configuration come from: the half of AC-05-m that belongs to Identity.</summary>
public sealed class SigningKeyTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "taxi-tests-" + Guid.NewGuid().ToString("N"));

    [Theory]
    [InlineData("Testing")]
    [InlineData("Staging")]
    [InlineData("Production")]
    public async Task Outside_development_the_server_does_not_start_without_a_key(string environment)
    {
        var (exitCode, _, errors) = await StartAsync(environment, "--Identity:PanelKeys:Current=" + TaxiHost.NewKey());

        Assert.NotEqual(0, exitCode);
        Assert.Contains("Identity:SigningKeys:Current is missing", errors, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Testing")]
    [InlineData("Staging")]
    [InlineData("Production")]
    public async Task Outside_development_the_server_does_not_start_without_a_key_of_the_panel(string environment)
    {
        var (exitCode, _, errors) = await StartAsync(environment, "--Identity:SigningKeys:Current=" + TaxiHost.NewKey());

        Assert.NotEqual(0, exitCode);
        Assert.Contains("Identity:PanelKeys:Current is missing", errors, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("SigningKeys", "Current")]
    [InlineData("SigningKeys", "Previous")]
    [InlineData("PanelKeys", "Current")]
    [InlineData("PanelKeys", "Previous")]
    public async Task A_key_that_is_too_short_stops_the_start_and_is_not_repeated(string use, string name)
    {
        const string Short = "c2hvcnQgYnV0IHNlY3JldA==";

        // The later argument counts.
        var (exitCode, output, errors) = await StartAsync(
            "Testing",
            "--Identity:SigningKeys:Current=" + TaxiHost.NewKey(),
            "--Identity:PanelKeys:Current=" + TaxiHost.NewKey(),
            $"--Identity:{use}:{name}=" + Short);

        Assert.NotEqual(0, exitCode);
        Assert.Contains($"Identity:{use}:{name} is no base64 of at least 32 bytes", errors, StringComparison.Ordinal);
        Assert.DoesNotContain(Short, output + errors, StringComparison.Ordinal);
    }

    [Fact]
    public void The_key_of_a_developer_is_created_once_and_stays()
    {
        var file = Path.Combine(_folder, "inside", "signing-key");

        var key = DevelopmentKey.ReadOrCreate(file);

        Assert.Equal(32, key.Length);
        Assert.Equal(key, DevelopmentKey.ReadOrCreate(file));
        Assert.Equal([file], Directory.GetFiles(Path.GetDirectoryName(file)!));
        Assert.NotEqual(key, DevelopmentKey.ReadOrCreate(file + "-of-somebody-else"));
        if (!OperatingSystem.IsWindows())
        {
            Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(file));
        }
    }

    [Fact]
    public async Task Servers_that_start_at_the_same_moment_use_one_key()
    {
        // Several rounds, because one round can miss the moment.
        for (var round = 0; round < 20; round++)
        {
            var file = Path.Combine(_folder, $"round-{round}", "signing-key");
            var keys = new byte[8][];
            using var start = new Barrier(keys.Length);
            await Task.WhenAll(Enumerable.Range(0, keys.Length).Select(index => Task.Factory.StartNew(
                () =>
                {
                    start.SignalAndWait();
                    keys[index] = DevelopmentKey.ReadOrCreate(file);
                },
                TestContext.Current.CancellationToken, TaskCreationOptions.LongRunning, TaskScheduler.Default)));

            Assert.All(keys, key => Assert.Equal(keys[0], key));
            Assert.Equal([file], Directory.GetFiles(Path.GetDirectoryName(file)!));
        }
    }

    [Fact]
    public void A_developer_needs_no_setting_and_a_setting_goes_before_the_file()
    {
        var file = Path.Combine(_folder, "signing-key");
        var development = new HostingEnvironment { EnvironmentName = Environments.Development };
        var withSetting = new ConfigurationBuilder()
            .AddInMemoryCollection([new("Identity:SigningKeys:Current", TaxiHost.SigningKey)]).Build();

        var fromSetting = ConfiguredKeys.Read(withSetting, development, ConfiguredKeys.Signing, file);
        Assert.False(File.Exists(file));

        var fromFile = ConfiguredKeys.Read(new ConfigurationBuilder().Build(), development, ConfiguredKeys.Signing, file);
        Assert.True(File.Exists(file));
        Assert.NotEqual(Assert.Single(fromSetting), Assert.Single(fromFile));
    }

    [Fact]
    public void A_broken_file_of_a_developer_is_an_error_and_not_a_new_key()
    {
        var file = Path.Combine(_folder, "signing-key");
        Directory.CreateDirectory(_folder);
        File.WriteAllText(file, "broken");

        Assert.Contains(file, Assert.Throws<InvalidOperationException>(() => DevelopmentKey.ReadOrCreate(file)).Message, StringComparison.Ordinal);
        Assert.Equal("broken", File.ReadAllText(file));
    }

    [Fact]
    public void The_files_of_a_developer_are_outside_the_repository()
    {
        Assert.All([DevelopmentKey.SigningFile, DevelopmentKey.PanelFile], file =>
        {
            Assert.True(Path.IsPathFullyQualified(file));
            Assert.DoesNotContain(Repository.Root, file, StringComparison.OrdinalIgnoreCase);
        });
        Assert.NotEqual(DevelopmentKey.SigningFile, DevelopmentKey.PanelFile);
    }

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    private static Task<(int ExitCode, string Output, string Errors)> StartAsync(string environment, params string[] settings) =>
        HostProcess.RunAsync([
            "--environment", environment, "--ConnectionStrings:Taxi=" + TaxiHost.NoDatabase, "--urls", "http://127.0.0.1:0",
            "--ConnectionStrings:Store=" + StoreSettings.Nowhere, "--Store:Prefix=nowhere", .. settings]);
}
