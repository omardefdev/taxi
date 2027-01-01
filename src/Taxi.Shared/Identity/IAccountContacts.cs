using Taxi.Shared.Primitives;
using Taxi.Shared.Requests;

namespace Taxi.Shared.Identity;

/// <summary>
/// How the module Messaging reaches the person of an account (PLAN-19 section 3.15), and where the module Trips reads the
/// number of the other party of a trip (PLAN-25 section 3.1). Every answer holds something of a person: write none of it
/// into a log, an event or the text of an error.
/// </summary>
public interface IAccountContacts
{
    /// <summary>The first name, the number and the language of an account, or null when nobody has the identifier.</summary>
    Task<AccountContact?> FindAsync(AccountKind kind, Guid accountId, CancellationToken cancellationToken);

    /// <summary>The push token of every phone of the account that has one and a live session. Mostly none or one.</summary>
    Task<IReadOnlyList<PushAddress>> ListPushAddressesAsync(AccountKind kind, Guid accountId, CancellationToken cancellationToken);

    /// <summary>A push service said that the app is gone from this phone. A push token that came in the meantime stays.</summary>
    Task ForgetAsync(PushAddress address, CancellationToken cancellationToken);
}

/// <summary>It is no record, because a record writes its values into every text that names it.</summary>
public sealed class AccountContact
{
    /// <summary>What a message may call the person (PLAN-20 section 3.6). Null for a rider who has not said a name.</summary>
    public required string? FirstName { get; init; }

    public required PhoneNumber Phone { get; init; }

    /// <summary>The language that the person chose.</summary>
    public required Language Language { get; init; }
}

/// <summary>
/// Where a push service finds one app on one phone. It is no record, because whoever knows the push token can be taken
/// for that phone.
/// </summary>
public sealed class PushAddress
{
    /// <summary>The device of the module Identity: one account on one phone.</summary>
    public required Guid DeviceId { get; init; }

    public required PushServiceName Service { get; init; }

    /// <summary>The push token. The server does not look into it.</summary>
    public required string Token { get; init; }
}

/// <summary>Who brings a push to a phone. Another one can join, for phones without the services of Google.</summary>
public enum PushServiceName
{
    /// <summary>Firebase Cloud Messaging. The push token is the Firebase Installation ID.</summary>
    Fcm,
}
