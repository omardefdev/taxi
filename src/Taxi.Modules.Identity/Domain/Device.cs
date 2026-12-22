using Taxi.Shared.Requests;

namespace Taxi.Modules.Identity.Domain;

/// <summary>A device on which an account signed in. The same phone in the hand of another account is another row.</summary>
internal sealed class Device
{
    public Guid Id { get; init; }

    public AccountKind AccountKind { get; init; }

    public Guid AccountId { get; init; }

    /// <summary>What the app calls itself on this device. It creates the value once and sends it with a sign-in and a refresh.</summary>
    public Guid AppDeviceId { get; init; }

    public AppPlatform Platform { get; private set; }

    /// <summary>The version of the app at the last sign-in or refresh.</summary>
    public string AppVersion { get; private set; } = "";

    public DateTimeOffset FirstSeenAt { get; init; }

    public DateTimeOffset LastSeenAt { get; private set; }

    public static Device Create(AccountKind kind, Guid accountId, Guid appDeviceId, DateTimeOffset now) => new()
    {
        Id = Guid.CreateVersion7(now),
        AccountKind = kind,
        AccountId = accountId,
        AppDeviceId = appDeviceId,
        FirstSeenAt = now,
    };

    public void See(AppClient app, DateTimeOffset now)
    {
        Platform = app.Platform;
        AppVersion = app.Version.ToString();
        LastSeenAt = now;
    }
}
