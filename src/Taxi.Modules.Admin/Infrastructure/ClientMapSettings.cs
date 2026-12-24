using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Taxi.Shared.Maps;
using Taxi.Shared.Primitives;

namespace Taxi.Modules.Admin.Infrastructure;

/// <summary>Reads the <see cref="ClientMap"/> from the configuration. Neither value is a secret.</summary>
internal static partial class ClientMapSettings
{
    /// <summary>The setting with the address of the map service as a client reaches it. The styles carry the same one.</summary>
    public const string AddressSetting = "Maps:MapService";

    /// <summary>The setting with the first view: the latitude, the longitude and the zoom.</summary>
    public const string FirstViewSetting = "Maps:FirstView";

    public static void AddTo(IServiceCollection services)
    {
        services.AddSingleton(provider => Read(provider.GetRequiredService<IConfiguration>()));
        services.AddHostedService<ClientMapCheck>();
    }

    public static ClientMap Read(IConfiguration configuration)
    {
        var address = TextIn(configuration, AddressSetting);
        // The address goes into the content policy of a page as well, so it has no sign that ends a rule there.
        if (!Address().IsMatch(address) || !Uri.IsWellFormedUriString(address, UriKind.Absolute))
        {
            throw new InvalidOperationException(
                $"The setting {AddressSetting} is no address of the form https://<host>/<path>. See docs/dev/README.md.");
        }

        var view = TextIn(configuration, FirstViewSetting).Split(',');
        if (view.Length != 3
            || !IsNumber(view[0], out var lat) || !GeoPoint.IsLatitude(lat)
            || !IsNumber(view[1], out var lng) || !GeoPoint.IsLongitude(lng)
            || !IsNumber(view[2], out var zoom) || zoom is not (>= ClientMap.SmallestZoom and <= ClientMap.LargestZoom))
        {
            throw new InvalidOperationException(string.Create(CultureInfo.InvariantCulture,
                $"The setting {FirstViewSetting} is no view of the form <latitude>,<longitude>,<zoom>, with a zoom from {ClientMap.SmallestZoom} to {ClientMap.LargestZoom}. See docs/dev/README.md."));
        }

        return new(address.TrimEnd('/'), new(lat, lng), zoom);
    }

    private static string TextIn(IConfiguration configuration, string setting) => configuration[setting] is { Length: > 0 } text
        ? text
        : throw new InvalidOperationException($"The setting {setting} is missing. See docs/dev/README.md.");

    private static bool IsNumber(string text, out double number) => double.TryParse(
        text, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite,
        CultureInfo.InvariantCulture, out number);

    /// <summary>A protocol, a host, perhaps a port and a path. No user, no query and no fragment.</summary>
    [GeneratedRegex(@"^https?://[A-Za-z0-9.\-]+(:[0-9]{1,5})?(/[A-Za-z0-9._~\-]+)*/?\z", RegexOptions.CultureInvariant)]
    private static partial Regex Address();
}

/// <summary>Reads both values when the server starts, so that a server without them does not start at all.</summary>
internal sealed class ClientMapCheck(IServiceProvider services) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken)
    {
        services.GetRequiredService<ClientMap>();
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
