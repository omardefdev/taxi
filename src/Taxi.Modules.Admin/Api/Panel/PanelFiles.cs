using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Taxi.Shared.Panel;

namespace Taxi.Modules.Admin.Api.Panel;

/// <summary>
/// What a page with a map loads from this server: MapLibre GL JS as its project publishes it, and one
/// script of our own. <c>MapLibre/files.json</c> has the version of the library and the hash of each file.
/// </summary>
internal static class PanelFiles
{
    private const string OwnScript = "map.mjs";

    private static readonly Dictionary<string, string> Types = new(StringComparer.Ordinal)
    {
        [".mjs"] = "text/javascript; charset=utf-8",
        [".css"] = "text/css; charset=utf-8",
        [".txt"] = "text/plain; charset=utf-8",
    };

    private static readonly Dictionary<string, byte[]> Files = new(StringComparer.Ordinal);

    static PanelFiles()
    {
        using var about = JsonDocument.Parse(Read("MapLibre/files.json"));
        // The library starts its worker from the folder of its module, so all its files share one.
        var folder = $"maplibre-gl-{about.RootElement.GetProperty("version").GetString()}";
        foreach (var file in about.RootElement.GetProperty("files").EnumerateObject())
        {
            Files.Add($"{folder}/{file.Name}", Read($"MapLibre/{file.Name}"));
        }

        var script = Read(OwnScript);
        var ownFolder = $"map-{Convert.ToHexStringLower(SHA256.HashData(script))[..16]}";
        Files.Add($"{ownFolder}/{OwnScript}", script);

        (Library, LibraryStyle, Script) =
            (AddressOf(folder, "maplibre-gl.mjs"), AddressOf(folder, "maplibre-gl.css"), AddressOf(ownFolder, OwnScript));
    }

    /// <summary>The address of the module of the library.</summary>
    public static string Library { get; }

    /// <summary>The address of the style of the library.</summary>
    public static string LibraryStyle { get; }

    /// <summary>The address of our own script.</summary>
    public static string Script { get; }

    /// <summary>The addresses of all files.</summary>
    public static IEnumerable<string> Addresses => Files.Keys.Select(file => AddressOf(file.Split('/')[0], file.Split('/')[1]));

    public static Results<FileContentHttpResult, NotFound> Open(string folder, string name) =>
        Files.TryGetValue($"{folder}/{name}", out var file)
            ? TypedResults.Bytes(file, Types[Path.GetExtension(name)])
            : TypedResults.NotFound();

    /// <summary>A file that is inside this assembly.</summary>
    public static byte[] Read(string name)
    {
        using var file = typeof(PanelFiles).Assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException($"The file {name} is not in the assembly.");
        using var copy = new MemoryStream();
        file.CopyTo(copy);
        return copy.ToArray();
    }

    private static string AddressOf(string folder, string name) =>
        PanelRoutes.File.Replace("{folder}", folder, StringComparison.Ordinal).Replace("{name}", name, StringComparison.Ordinal);
}
