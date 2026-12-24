using System.Net;
using System.Text.RegularExpressions;

namespace Taxi.Host.Deployment;

/// <summary>
/// How the world reaches an environment: under one public address, through one proxy (PLAN-13 section 3.6).
/// In <c>Development</c> there is neither, so the server believes nobody and answers under every name.
/// </summary>
/// <param name="Address">The public address without a slash at its end. Nothing in <c>Development</c>.</param>
/// <param name="Proxy">The only sender whose word about a client counts. Nothing in <c>Development</c>.</param>
internal sealed partial record PublicEntrance(Uri? Address, IPAddress? Proxy)
{
    /// <summary>The setting with the public address, for example <c>https://taxi.example</c>.</summary>
    public const string AddressSetting = "Public:Address";

    /// <summary>The setting with the address of the proxy inside the environment.</summary>
    public const string ProxySetting = "Public:Proxy";

    /// <summary>The public address as a person opens it, or nothing where the server does not know one.</summary>
    public string Text => Address?.GetLeftPart(UriPartial.Authority) ?? "";

    /// <summary>Reads both settings. No message repeats a value.</summary>
    public static PublicEntrance Read(IConfiguration configuration, IHostEnvironment environment)
    {
        if (environment.IsDevelopment())
        {
            return new(null, null);
        }

        // An empty list of proxies would make the framework believe everybody, so there is no default.
        var address = TextIn(configuration, AddressSetting);
        var proxy = TextIn(configuration, ProxySetting);
        return new(
            AddressForm().IsMatch(address) && Uri.TryCreate(address, UriKind.Absolute, out var uri)
                ? uri
                : throw Wrong(AddressSetting, "address of the form https://<name>"),
            ProxyForm().IsMatch(proxy) && IPAddress.TryParse(proxy, out var sender)
                ? sender
                : throw Wrong(ProxySetting, "address of a network, for example 10.0.0.2"));
    }

    /// <summary>Whether a request asked for the environment by its public name.</summary>
    public bool IsNamedBy(HostString host) =>
        Address is null || string.Equals(host.Value, Address.Authority, StringComparison.OrdinalIgnoreCase);

    private static string TextIn(IConfiguration configuration, string setting) => configuration[setting] is { Length: > 0 } text
        ? text
        : throw new InvalidOperationException($"The setting {setting} is missing. See docs/dev/README.md.");

    private static InvalidOperationException Wrong(string setting, string form) =>
        new($"The setting {setting} is no {form}. See docs/dev/README.md.");

    /// <summary>A name with at least one letter, and perhaps a port. No user, no path, no query.</summary>
    [GeneratedRegex(@"^https://(?=[0-9.\-]*[a-z])[a-z0-9]([a-z0-9.\-]*[a-z0-9])?(:[0-9]{1,5})?/?\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex AddressForm();

    /// <summary>The library also reads one number as an address, so the form is looked at first.</summary>
    [GeneratedRegex(@"^([0-9]{1,3}(\.[0-9]{1,3}){3}|[0-9a-f:]*:[0-9a-f:.]*)\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ProxyForm();
}
