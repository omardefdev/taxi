using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Identity.Infrastructure;

namespace Taxi.IntegrationTests.Identity;

/// <summary>Where the signing key comes from: the half of AC-05-m that belongs to Identity.</summary>
public sealed class SigningKeyTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "taxi-tests-" + Guid.NewGuid().ToString("N"));

    [Theory]
    [InlineData("Testing")]
    [InlineData("Staging")]
    [InlineData("Production")]
    public async Task Outside_development_the_server_does_not_start_without_a_key(string environment)
    {
        var (exitCode, _, errors) = await StartAsync(environment);

        Assert.NotEqual(0, exitCode);
        Assert.Contains("Identity:SigningKeys:Current is missing", errors, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Current")]
    [InlineData("Previous")]
    public async Task A_key_that_is_too_short_stops_the_start_and_is_not_repeated(string name)
    {
        const string Short = "c2hvcnQgYnV0IHNlY3JldA==";

        var (exitCode, output, errors) = await StartAsync(
            "Testing", "--Identity:SigningKeys:Current=" + (name == "Current" ? Short : TaxiHost.NewSigningKey()), "--Identity:SigningKeys:Previous=" + Short);

        Assert.NotEqual(0, exitCode);
        Assert.Contains($"Identity:SigningKeys:{name} is no base64 of at least 32 bytes", errors, StringComparison.Ordinal);
        Assert.DoesNotContain(Short, output + errors, StringComparison.Ordinal);
    }

    [Fact]
    public void The_key_of_a_developer_is_created_once_and_stays()
    {
        var file = Path.Combine(_folder, "inside", "signing-key");

        var keys = new byte[8][];
        Parallel.For(0, keys.Length, index => keys[index] = DevelopmentKey.ReadOrCreate(file));

        Assert.Equal(32, keys[0].Length);
        Assert.All(keys, key => Assert.Equal(keys[0], key));
        Assert.Equal(keys[0], DevelopmentKey.ReadOrCreate(file));
        Assert.Equal([file], Directory.GetFiles(Path.GetDirectoryName(file)!));
        Assert.NotEqual(keys[0], DevelopmentKey.ReadOrCreate(file + "-of-somebody-else"));
        if (!OperatingSystem.IsWindows())
        {
            Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(file));
        }
    }

    [Fact]
    public void A_developer_needs_no_setting_and_a_setting_goes_before_the_file()
    {
        var file = Path.Combine(_folder, "signing-key");
        var development = new HostingEnvironment { EnvironmentName = Environments.Development };
        var withSetting = new ConfigurationBuilder()
            .AddInMemoryCollection([new("Identity:SigningKeys:Current", TaxiHost.SigningKey)]).Build();

        var fromSetting = SigningKeys.Read(withSetting, development, file);
        Assert.False(File.Exists(file));

        var fromFile = SigningKeys.Read(new ConfigurationBuilder().Build(), development, file);
        Assert.True(File.Exists(file));
        Assert.Single(fromFile.Accepted);
        Assert.NotEqual(fromSetting.Current.Id, fromFile.Current.Id);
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
    public void The_file_of_a_developer_is_outside_the_repository()
    {
        Assert.True(Path.IsPathFullyQualified(DevelopmentKey.DefaultFile));
        Assert.DoesNotContain(Repository.Root, DevelopmentKey.DefaultFile, StringComparison.OrdinalIgnoreCase);
    }

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    private static Task<(int ExitCode, string Output, string Errors)> StartAsync(string environment, params string[] settings) =>
        HostProcess.RunAsync(["--environment", environment, "--ConnectionStrings:Taxi=" + TaxiHost.NoDatabase, "--urls", "http://127.0.0.1:0", .. settings]);
}
