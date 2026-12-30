using Taxi.Modules.Identity.Domain;
using Taxi.Shared.Errors;
using Taxi.Shared.Identity;
using Taxi.Shared.Primitives;
using Taxi.Shared.Requests;

namespace Taxi.Modules.Identity.Application;

/// <summary>One change of the data, from its first question to its last.</summary>
internal interface IUnitOfWork
{
    /// <summary>
    /// Runs a step in one transaction and saves what it changed, with its events. When the step throws,
    /// nothing is saved. When it returns a refusal, its changes are saved, and then the refusal is thrown.
    /// </summary>
    /// <param name="turn">Steps of the same turn run one after the other, in all servers. Null when the step has none.</param>
    /// <param name="step">The step.</param>
    /// <param name="cancellationToken">Ends the wait.</param>
    Task<T> RunAsync<T>(Turn? turn, Func<Task<Outcome<T>>> step, CancellationToken cancellationToken);
}

/// <summary>
/// What steps have in common that must not run at the same time, although there may be no row that they
/// could lock.
/// </summary>
internal sealed record Turn(string Name)
{
    /// <summary>
    /// Everything that changes an account or a role of staff. The rule about the last administrator
    /// speaks of all accounts together.
    /// </summary>
    public static Turn OfStaff { get; } = new("identity.staff");

    public static implicit operator Turn?(PhoneNumber? phone) => phone is null ? null : new("identity.phone " + phone.Value);
}

/// <summary>What a step gives back: a value, or a refusal whose changes are kept, such as a wrong attempt.</summary>
internal readonly record struct Outcome<T>
{
    private readonly T? _value;

    private Outcome(T? value, AppException? refusal) => (_value, Refusal) = (value, refusal);

    public AppException? Refusal { get; }

    public T Value => Refusal is null ? _value! : throw Refusal;

    public static implicit operator Outcome<T>(T value) => new(value, null);

    public static implicit operator Outcome<T>(AppException refusal) => new(default, refusal);
}

/// <summary>The accounts. A row that a step may change is locked until the end of the step.</summary>
internal interface IAccountStore
{
    Task<Rider?> LockRiderAsync(PhoneNumber phone, CancellationToken cancellationToken);

    Task<Rider> LockRiderAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>For reading only.</summary>
    Task<Rider> GetRiderAsync(Guid id, CancellationToken cancellationToken);

    Task<Driver?> LockDriverAsync(PhoneNumber phone, CancellationToken cancellationToken);

    Task<Driver> LockDriverAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Null when nobody has the identifier.</summary>
    Task<Driver?> TryLockDriverAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>For reading only.</summary>
    Task<Driver> GetDriverAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>The vehicle of each of these drivers. Who has none is not in the answer.</summary>
    Task<IReadOnlyDictionary<Guid, Guid>> FindVehiclesAsync(IReadOnlyCollection<Guid> drivers, CancellationToken cancellationToken);

    /// <summary>Whether a driver has a vehicle.</summary>
    Task<bool> HasDriverOfAsync(Guid vehicleId, CancellationToken cancellationToken);

    /// <summary>How somebody reaches the person of an account, or null when nobody has the identifier.</summary>
    Task<AccountContact?> FindContactAsync(AccountKind kind, Guid id, CancellationToken cancellationToken);

    /// <summary>The whole name of each of these accounts. Who has none is not in the answer.</summary>
    Task<IReadOnlyDictionary<Guid, string>> FindNamesAsync(
        AccountKind kind, IReadOnlyCollection<Guid> accounts, CancellationToken cancellationToken);

    /// <summary>The identifier of the account that has a number, or null.</summary>
    Task<Guid?> FindAsync(AccountKind kind, PhoneNumber phone, CancellationToken cancellationToken);

    void Add(Rider rider);

    void Add(Driver driver);
}

/// <summary>The verification codes. The steps of a number run one after the other, so no row needs a lock.</summary>
internal interface ICodeStore
{
    /// <summary>When the newest messages of a number were sent after a moment, the newest first.</summary>
    Task<IReadOnlyList<DateTimeOffset>> SentAfterAsync(
        PhoneNumber phone, DateTimeOffset moment, int atMost, CancellationToken cancellationToken);

    /// <summary>The code of a number that was sent last, whatever it was sent for, and that was not used.</summary>
    Task<VerificationCode?> FindOpenAsync(AccountKind kind, PhoneNumber phone, CancellationToken cancellationToken);

    /// <summary>
    /// Removes every code of a number for one app at once, within the step. Returns when their messages were sent.
    /// </summary>
    Task<IReadOnlyList<DateTimeOffset>> RemoveAllAsync(AccountKind kind, PhoneNumber phone, CancellationToken cancellationToken);

    void Add(VerificationCode code);
}

/// <summary>The devices and their sessions.</summary>
internal interface ISessionStore
{
    Task<Device?> FindDeviceAsync(AccountKind kind, Guid accountId, Guid appDeviceId, CancellationToken cancellationToken);

    Task<Device> GetDeviceAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>A session, locked until the end of the step.</summary>
    Task<Session?> LockAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>The sessions of an account that have not ended, all locked until the end of the step.</summary>
    Task<IReadOnlyList<Session>> LockLiveAsync(AccountKind kind, Guid accountId, CancellationToken cancellationToken);

    /// <summary>Whether the account signed in on another device after this session began, and still is.</summary>
    Task<bool> HasNewerAsync(Session session, CancellationToken cancellationToken);

    /// <summary>Who a session belongs to, or null when it has ended.</summary>
    Task<LiveCaller?> FindCallerAsync(Guid sessionId, CancellationToken cancellationToken);

    /// <summary>Whether a session ended because staff blocked its account, and the account still is blocked.</summary>
    Task<bool> EndedByBlockAsync(Guid sessionId, CancellationToken cancellationToken);

    /// <summary>Those of the sessions that have not ended, and whose refresh token still works at a moment.</summary>
    Task<IReadOnlySet<Guid>> FindLiveAsync(
        IReadOnlyCollection<Guid> sessionIds, DateTimeOffset moment, CancellationToken cancellationToken);

    /// <summary>
    /// Removes the push tokens, the sessions and the devices of an account at once, within the step. Its live sessions have
    /// ended before, so that their events go out.
    /// </summary>
    Task RemoveAllAsync(AccountKind kind, Guid accountId, CancellationToken cancellationToken);

    void Add(Device device);

    void Add(Session session);
}

/// <param name="Caller">The account of the session.</param>
/// <param name="IsRegistering">Whether it is a rider who has not finished the registration.</param>
internal sealed record LiveCaller(Caller Caller, bool IsRegistering);
