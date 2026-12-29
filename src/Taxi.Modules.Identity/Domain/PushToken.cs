using System.Text.RegularExpressions;
using Taxi.Shared.Identity;

namespace Taxi.Modules.Identity.Domain;

/// <summary>
/// By this value a push service finds the app on one device (PLAN-19 section 3.9). A device has one at most, and nobody
/// else has the same one. It goes with the session of its device. It is no record, because whoever knows it can be taken
/// for that phone.
/// </summary>
internal sealed partial class PushToken
{
    /// <summary>The Firebase Installation ID has 22 characters. Other services use longer values.</summary>
    public const int Longest = 512;

    public Guid DeviceId { get; init; }

    public PushServiceName Service { get; private set; }

    public string Value { get; private set; } = "";

    /// <summary>When the app brought it last.</summary>
    public DateTimeOffset StoredAt { get; private set; }

    /// <summary>The characters that can stand in such a value. The server does not look into it.</summary>
    public static bool HasGoodSigns(string value) => Signs().IsMatch(value);

    public void Take(PushServiceName service, string value, DateTimeOffset now) => (Service, Value, StoredAt) = (service, value, now);

    [GeneratedRegex(@"\A[A-Za-z0-9_\-.~+/=:]+\z")]
    private static partial Regex Signs();
}
