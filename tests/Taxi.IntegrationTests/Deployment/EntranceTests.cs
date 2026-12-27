using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting.Internal;
using Taxi.Host.Deployment;
using Taxi.IntegrationTests.Support;

namespace Taxi.IntegrationTests.Deployment;

/// <summary>AC-13-d: the two settings that say how the world reaches an environment.</summary>
public sealed class EntranceTests
{
    [Fact]
    public async Task Outside_development_the_server_does_not_start_without_its_name_or_its_proxy()
    {
        // Production stops before it reads them, because it has no provider of SMS yet.
        (string Environment, string Missing, string Other, string Value)[] cases =
        [
            ("Staging", PublicEntrance.AddressSetting, PublicEntrance.ProxySetting, TaxiHost.NoProxy),
            ("Staging", PublicEntrance.ProxySetting, PublicEntrance.AddressSetting, TaxiHost.PublicAddress),
            ("Testing", PublicEntrance.ProxySetting, PublicEntrance.AddressSetting, TaxiHost.PublicAddress),
        ];

        // Side by side, because each one is a process of its own.
        var starts = await Task.WhenAll(cases.Select(one => HostProcess.RunAsync(
            "--environment", one.Environment, "--ConnectionStrings:Taxi=" + TaxiHost.NoDatabase, "--urls", "http://127.0.0.1:0",
            "--ConnectionStrings:Store=" + StoreSettings.Nowhere, "--Store:Prefix=nowhere",
            "--Identity:SigningKeys:Current=" + TaxiHost.NewKey(), "--Identity:PanelKeys:Current=" + TaxiHost.NewKey(),
            "--Maps:RouteService=" + TaxiHost.NoMapService, "--Maps:SearchService=" + TaxiHost.NoMapService,
            "--Maps:MapService=" + TaxiHost.MapOfClients, "--Maps:FirstView=" + TaxiHost.FirstView,
            $"--{one.Other}={one.Value}")));

        Assert.All(cases.Zip(starts), pair =>
        {
            Assert.NotEqual(0, pair.Second.ExitCode);
            Assert.Contains($"The setting {pair.First.Missing} is missing", pair.Second.Errors, StringComparison.Ordinal);
        });
    }

    [Theory]
    [InlineData("taxi.example.test")]
    [InlineData("http://taxi.example.test")]
    [InlineData("https://203.0.113.7")]
    [InlineData("https://somebody:something@taxi.example.test")]
    [InlineData("https://taxi.example.test/admin")]
    [InlineData("https://taxi.example.test?key=something")]
    [InlineData("https://*.example.test")]
    [InlineData("https://taxi.example.test:99999")]
    [InlineData("https://taxi.example.test\n")]
    public void Something_else_than_a_public_address_is_refused_and_not_repeated(string text)
    {
        var refusal = Assert.Throws<InvalidOperationException>(() => Read("Staging", text, TaxiHost.NoProxy));

        Assert.StartsWith("The setting Public:Address is no address of the form https://<name>.", refusal.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(text, refusal.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("proxy")]
    [InlineData("10.77.0.0/24")]
    [InlineData("10.77.0.300")]
    [InlineData("0x0a4d0002")]
    [InlineData("173867010")]
    [InlineData("10.77.0.2\n")]
    public void Something_else_than_one_sender_is_refused_and_not_repeated(string text)
    {
        var refusal = Assert.Throws<InvalidOperationException>(() => Read("Production", TaxiHost.PublicAddress, text));

        Assert.StartsWith("The setting Public:Proxy is no address of a network", refusal.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(text, refusal.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("https://taxi.example.test", "https://taxi.example.test")]
    [InlineData("https://Taxi.example.test:443/", "https://taxi.example.test")]
    [InlineData("https://box.localhost:8443/", "https://box.localhost:8443")]
    public void The_public_address_has_one_form(string text, string expected) =>
        Assert.Equal(expected, Read("Production", text, "fd00::2").Text);

    [Fact]
    public void Development_has_neither_and_does_not_read_them() =>
        Assert.Equal(new(null, null), Read("Development", TaxiHost.PublicAddress, TaxiHost.NoProxy));

    private static PublicEntrance Read(string environment, string address, string proxy) => PublicEntrance.Read(
        new ConfigurationBuilder().AddInMemoryCollection([new(PublicEntrance.AddressSetting, address), new(PublicEntrance.ProxySetting, proxy)]).Build(),
        new HostingEnvironment { EnvironmentName = environment });
}
