using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Catalog.Infrastructure.Maps;

namespace Taxi.IntegrationTests.Catalog;

/// <summary>AC-11-k: where the addresses of the two services come from.</summary>
public sealed class MapAddressTests
{
    [Fact]
    public async Task Outside_development_the_server_does_not_start_without_an_address()
    {
        (string Environment, string Missing, string Other)[] cases =
        [
            ("Testing", MapServices.RoutesSetting, MapServices.SearchSetting),
            ("Staging", MapServices.SearchSetting, MapServices.RoutesSetting),
            ("Production", MapServices.RoutesSetting, MapServices.SearchSetting),
        ];

        // Side by side, because each one is a process of its own.
        var starts = await Task.WhenAll(cases.Select(one => HostProcess.RunAsync(
            "--environment", one.Environment, "--ConnectionStrings:Taxi=" + TaxiHost.NoDatabase, "--urls", "http://127.0.0.1:0",
            "--ConnectionStrings:Store=" + StoreSettings.Nowhere, "--Store:Prefix=nowhere",
            "--Identity:SigningKeys:Current=" + TaxiHost.NewKey(), "--Identity:PanelKeys:Current=" + TaxiHost.NewKey(),
            "--Maps:MapService=" + TaxiHost.MapOfClients, "--Maps:FirstView=" + TaxiHost.FirstView,
            $"--{one.Other}={TaxiHost.NoMapService}")));

        Assert.All(cases.Zip(starts), pair =>
        {
            Assert.NotEqual(0, pair.Second.ExitCode);
            Assert.Contains($"The setting {pair.First.Missing} is missing", pair.Second.Errors, StringComparison.Ordinal);
        });
    }

    [Theory]
    [InlineData("")]
    [InlineData("127.0.0.1:3202")]
    [InlineData("ftp://127.0.0.1:3202")]
    [InlineData("http://somebody:something@127.0.0.1:3202")]
    [InlineData("http://127.0.0.1:3202/?key=something")]
    public void Something_else_than_an_address_is_refused_and_not_repeated(string text)
    {
        var refusal = Assert.Throws<InvalidOperationException>(() => ServicesOf((MapServices.RoutesSetting, text), (MapServices.SearchSetting, TaxiHost.NoMapService)));

        Assert.StartsWith("The setting Maps:RouteService is ", refusal.Message, StringComparison.Ordinal);
        Assert.True(text.Length == 0 || !refusal.Message.Contains(text, StringComparison.Ordinal));
    }

    [Fact]
    public void Development_has_the_addresses_of_the_compose_file()
    {
        var addresses = JsonDocument.Parse(
            Repository.Read("src/Taxi.Host/appsettings.Development.json"), new() { CommentHandling = JsonCommentHandling.Skip })
            .RootElement.GetProperty("Maps");
        var compose = Repository.Read("maps/compose.yaml");

        Assert.All([("RouteService", "5000"), ("SearchService", "2322")], service =>
        {
            var address = new Uri(addresses.GetProperty(service.Item1).GetString()!);
            Assert.Contains($"\"{address.Authority}:{service.Item2}\"", compose, StringComparison.Ordinal);
        });
    }

    private static MapServices ServicesOf(params (string Name, string Value)[] settings) => new(
        new ConfigurationBuilder().AddInMemoryCollection(settings.Select(pair => KeyValuePair.Create(pair.Name, (string?)pair.Value))).Build(),
        clients: null!, TimeProvider.System, NullLogger<MapService>.Instance);
}
