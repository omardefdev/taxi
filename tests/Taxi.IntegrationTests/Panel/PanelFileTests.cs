using System.Security.Cryptography;
using System.Text.Json;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Admin.Api.Panel;

namespace Taxi.IntegrationTests.Panel;

/// <summary>AC-12-o: the files of the map library are the published ones, and a browser may keep them.</summary>
public sealed class PanelFileTests(PanelServer server) : IClassFixture<PanelServer>
{
    private const string Folder = "src/Taxi.Modules.Admin/Api/Panel/MapLibre";

    [Fact]
    public void The_files_of_the_library_are_byte_for_byte_the_published_ones()
    {
        var folder = Path.Combine(Repository.Root, Folder);
        using var about = JsonDocument.Parse(Repository.Read($"{Folder}/files.json"));
        var expected = about.RootElement.GetProperty("files").EnumerateObject()
            .ToDictionary(file => file.Name, file => (file.Value.GetProperty("bytes").GetInt64(), file.Value.GetProperty("sha256").GetString()));

        var found = Directory.GetFiles(folder).Where(file => Path.GetFileName(file) != "files.json")
            .ToDictionary(file => Path.GetFileName(file), file => (new FileInfo(file).Length, (string?)HashOf(File.ReadAllBytes(file))));

        Assert.Equal(expected.OrderBy(file => file.Key, StringComparer.Ordinal), found.OrderBy(file => file.Key, StringComparer.Ordinal));
        Assert.Contains("LICENSE.txt", found.Keys);
        Assert.Equal("BSD-3-Clause", about.RootElement.GetProperty("licence").GetString());
    }

    [Fact]
    public async Task A_browser_gets_each_file_with_its_type_and_may_keep_it()
    {
        using var stranger = new Browser(server.Host);

        Assert.Equal(5, PanelFiles.Addresses.Count());
        foreach (var address in PanelFiles.Addresses)
        {
            var file = await stranger.GetAsync(address);

            Assert.Equal((address, 200), (address, file.Status));
            Assert.Equal(
                Path.GetExtension(address) switch
                {
                    ".mjs" => "text/javascript; charset=utf-8",
                    ".css" => "text/css; charset=utf-8",
                    _ => "text/plain; charset=utf-8",
                },
                file.ContentHeaders.ContentType!.ToString());
            Assert.Equal(new() { Public = true, MaxAge = TimeSpan.FromDays(365), Extensions = { new("immutable") } }, file.Headers.CacheControl);
            Assert.Equal("nosniff", Assert.Single(file.Headers.GetValues("X-Content-Type-Options")));
        }
    }

    [Fact]
    public async Task The_address_of_a_file_changes_with_the_file()
    {
        using var about = JsonDocument.Parse(Repository.Read($"{Folder}/files.json"));
        var version = about.RootElement.GetProperty("version").GetString();
        var script = File.ReadAllBytes(Path.Combine(Repository.Root, "src/Taxi.Modules.Admin/Api/Panel/map.mjs"));

        Assert.Equal($"/admin/files/maplibre-gl-{version}/maplibre-gl.mjs", PanelFiles.Library);
        Assert.Equal($"/admin/files/map-{HashOf(script)[..16]}/map.mjs", PanelFiles.Script);
        // The library says its version itself, so the folder does not lie.
        using var stranger = new Browser(server.Host);
        Assert.Contains($"/v{version}/LICENSE.txt", (await stranger.GetAsync(PanelFiles.Library)).Html, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("/admin/files/maplibre-gl-0.0.0/maplibre-gl.mjs")]
    [InlineData("/admin/files/MapLibre/files.json")]
    [InlineData("/admin/files/panel/panel.css")]
    public async Task An_unknown_file_is_a_missing_page_that_nobody_keeps(string address)
    {
        using var stranger = new Browser(server.Host);

        var answer = await stranger.GetAsync(address);

        Assert.Equal((404, "no-store"), (answer.Status, answer.Headers.CacheControl!.ToString()));
        Assert.Equal(MapPageTests.PolicyWithoutMap, Assert.Single(answer.Headers.GetValues("Content-Security-Policy")));
    }

    private static string HashOf(byte[] file) => Convert.ToHexStringLower(SHA256.HashData(file));
}
