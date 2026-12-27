using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Configuration;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Admin.Infrastructure;
using Taxi.Shared.Maps;
using Taxi.Shared.Requests;

namespace Taxi.IntegrationTests.Settings;

/// <summary>AC-12-d: where the map of the clients is, and how it opens. What an app gets is in <see cref="SettingTests"/>.</summary>
public sealed partial class ClientMapTests
{
    [Fact]
    public async Task Outside_development_the_server_does_not_start_without_the_address_or_the_first_view()
    {
        // Production stops before it reads them, because it has no provider of SMS yet.
        (string Environment, string Missing, string Other, string Value)[] cases =
        [
            ("Testing", ClientMapSettings.AddressSetting, ClientMapSettings.FirstViewSetting, TaxiHost.FirstView),
            ("Staging", ClientMapSettings.FirstViewSetting, ClientMapSettings.AddressSetting, TaxiHost.MapOfClients),
        ];

        // Side by side, because each one is a process of its own.
        var starts = await Task.WhenAll(cases.Select(one => HostProcess.RunAsync(
            "--environment", one.Environment, "--ConnectionStrings:Taxi=" + TaxiHost.NoDatabase, "--urls", "http://127.0.0.1:0",
            "--ConnectionStrings:Store=" + StoreSettings.Nowhere, "--Store:Prefix=nowhere",
            "--Identity:SigningKeys:Current=" + TaxiHost.NewKey(), "--Identity:PanelKeys:Current=" + TaxiHost.NewKey(),
            "--Maps:RouteService=" + TaxiHost.NoMapService, "--Maps:SearchService=" + TaxiHost.NoMapService,
            $"--{one.Other}={one.Value}")));

        Assert.All(cases.Zip(starts), pair =>
        {
            Assert.NotEqual(0, pair.Second.ExitCode);
            Assert.Contains($"The setting {pair.First.Missing} is missing", pair.Second.Errors, StringComparison.Ordinal);
        });
    }

    [Theory]
    [InlineData("map.example.test")]
    [InlineData("ftp://map.example.test")]
    [InlineData("https:///taxi")]
    [InlineData("https://somebody:something@map.example.test")]
    [InlineData("https://map.example.test/?key=something")]
    [InlineData("https://map.example.test/#something")]
    [InlineData("https://map.example.test/taxi; script-src *")]
    [InlineData("https://*.example.test")]
    [InlineData("https://map.example.test\n")]
    public void Something_else_than_a_whole_address_is_refused_and_not_repeated(string text)
    {
        var refusal = Assert.Throws<InvalidOperationException>(() => Read(text, TaxiHost.FirstView));

        Assert.StartsWith("The setting Maps:MapService is no address", refusal.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(text, refusal.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("33.5138,36.2765")]
    [InlineData("33.5138,36.2765,11,2")]
    [InlineData("33,5138,36,2765,11")]
    [InlineData("90.1,36.2765,11")]
    [InlineData("33.5138,180.1,11")]
    [InlineData("33.5138,36.2765,4.9")]
    [InlineData("33.5138,36.2765,19.1")]
    [InlineData("33.5138,36.2765,NaN")]
    [InlineData("33.5138,36.2765,")]
    [InlineData("north,east,near")]
    public void Something_else_than_a_view_is_refused_and_the_message_names_the_setting(string text)
    {
        var refusal = Assert.Throws<InvalidOperationException>(() => Read(TaxiHost.MapOfClients, text));

        Assert.StartsWith(
            "The setting Maps:FirstView is no view of the form <latitude>,<longitude>,<zoom>, with a zoom from 5 to 19.",
            refusal.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("https://map.example.test/", "https://map.example.test")]
    [InlineData("https://example.test/map/of/taxi", "https://example.test/map/of/taxi")]
    [InlineData("http://localhost:3200", "http://localhost:3200")]
    public void The_address_has_no_slash_at_its_end_and_leads_to_the_style_of_a_language(string text, string address)
    {
        var map = Read(text, " -33.5 , +36.25 , 5 ");

        Assert.Equal(new ClientMap(address, new(-33.5, 36.25), 5), map);
        Assert.Equal(address + "/style/taxi-ar", map.StyleIn(Language.Arabic));
        Assert.Equal(address + "/style/taxi-en", map.StyleIn(Language.English));
    }

    [Fact]
    public void Development_has_the_address_that_the_styles_carry_and_the_middle_of_Aleppo()
    {
        var settings = JsonDocument.Parse(
            Repository.Read("src/Taxi.Host/appsettings.Development.json"), new() { CommentHandling = JsonCommentHandling.Skip })
            .RootElement.GetProperty("Maps");

        var map = Read(settings.GetProperty("MapService").GetString(), settings.GetProperty("FirstView").GetString());

        Assert.Equal(AddressInStyles().Match(Repository.Read("tools/maps.py")).Groups["address"].Value, map.Address);
        Assert.Contains($"\"127.0.0.1:{new Uri(map.Address).Port}:3200\"", Repository.Read("maps/compose.yaml"), StringComparison.Ordinal);
        Assert.Equal((36.2021, 37.1343, 11d), (map.FirstPlace.Lat, map.FirstPlace.Lng, map.FirstZoom));
    }

    private static ClientMap Read(string? address, string? view) => ClientMapSettings.Read(new ConfigurationBuilder()
        .AddInMemoryCollection([new(ClientMapSettings.AddressSetting, address), new(ClientMapSettings.FirstViewSetting, view)]).Build());

    [GeneratedRegex("^ADDRESS = \"(?<address>[^\"]+)\"", RegexOptions.Multiline | RegexOptions.CultureInvariant)]
    private static partial Regex AddressInStyles();
}
