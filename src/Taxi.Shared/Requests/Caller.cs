namespace Taxi.Shared.Requests;

/// <summary>What an account of the apps is. A rider and a driver with one phone number are two accounts.</summary>
public enum AccountKind
{
    Rider,
    Driver,
}

/// <summary>Who sends a request, as its session says. Nothing of it comes from the body or the address.</summary>
/// <param name="AccountId">The rider or the driver.</param>
/// <param name="Kind">Which of the two.</param>
/// <param name="SessionId">The session. It ends with a sign-out, and another one begins with the next sign-in.</param>
/// <param name="DeviceId">The device of this account. It stays the same from one session to the next.</param>
public sealed record Caller(Guid AccountId, AccountKind Kind, Guid SessionId, Guid DeviceId);
