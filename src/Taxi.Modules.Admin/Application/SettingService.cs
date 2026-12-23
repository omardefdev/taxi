using Taxi.Modules.Admin.Domain;
using Taxi.Shared.Audit;
using Taxi.Shared.Errors;
using Taxi.Shared.Events;
using Taxi.Shared.Requests;
using Taxi.Shared.Settings;
using Taxi.Shared.Staff;

namespace Taxi.Modules.Admin.Application;

/// <summary>What a person wants to change.</summary>
/// <param name="Key">The key of the setting.</param>
/// <param name="Scope">The name of the scope.</param>
/// <param name="Value">The new value as text.</param>
/// <param name="RowVersion">The version of the value that the person saw. 0 when it was the default.</param>
internal sealed record SettingChange(string Key, string Scope, string Value, long RowVersion);

/// <summary>
/// Changes a setting (C-12) for the staff member who sends the request, or for the system. A staff
/// member needs <c>perm.admin.setting.manage</c>.
/// </summary>
internal sealed class SettingService(
    SettingCatalog catalog,
    ISettingStore store,
    ISettingCache cache,
    IRequestContext request,
    IEventPublisher events,
    IAuditLog audit,
    TimeProvider clock)
{
    public const string Changed = "admin.setting.changed";

    private static readonly AppVersion LowestVersion = new(0, 0, 0);
    private static readonly AppVersion HighestVersion = new(999_999, 999_999, 999_999);

    public async Task ChangeAsync(SettingChange change, CancellationToken cancellationToken)
    {
        var actor = request.Actor;
        actor.Require(Permissions.Admin.SettingManage);
        var setting = Validate(change);
        await store.ChangeAsync(
            all =>
            {
                CheckAgainstOtherVersion(change, all);
                return Apply(actor, setting, change, all);
            },
            cancellationToken);
        await cache.RefreshAsync(cancellationToken);
    }

    private Setting Validate(SettingChange change)
    {
        if (!catalog.Settings.TryGetValue(change.Key, out var setting))
        {
            throw Validation.Failure("key", FieldError.UnknownValue);
        }

        var validation = new Validation()
            .Require(setting.Scopes.Any(scope => scope.Name == change.Scope), "scope", FieldError.UnknownValue);
        if (setting.Check(change.Value) is { } error)
        {
            validation.Add("value", error);
        }

        validation.ThrowIfAny();
        return setting;
    }

    private StoredSetting Apply(Actor actor, Setting setting, SettingChange change, IReadOnlyList<StoredSetting> all)
    {
        var stored = Find(all, change.Key, change.Scope);
        if ((stored?.RowVersion ?? 0) != change.RowVersion)
        {
            throw new AppException(CommonErrors.VersionConflict);
        }

        var before = stored?.Value ?? setting.DefaultText;
        stored ??= new() { Id = Guid.CreateVersion7(clock.GetUtcNow()), Key = change.Key, Scope = change.Scope, Value = before };
        stored.Value = change.Value;
        stored.UpdatedAt = clock.GetUtcNow();
        var record = $"{change.Key} {change.Scope}";
        events.PublishChange(new SettingChanged(change.Key, change.Scope, before, change.Value), record, stored);
        audit.Record(actor, new(Changed, "setting", record, AuditChange.Of("value", before, change.Value)));
        return stored;
    }

    /// <summary>BR-7: the minimum version of an app is never above its newest released one.</summary>
    private static void CheckAgainstOtherVersion(SettingChange change, IReadOnlyList<StoredSetting> all)
    {
        foreach (var app in Enum.GetValues<AppKind>())
        {
            var minimum = AppSettings.MinimumVersionOf(app);
            var latest = AppSettings.LatestVersionOf(app);
            if (change.Key == minimum.Key && Current(latest) is var newest && minimum.Read(change.Value) > newest)
            {
                throw Validation.Failure("value", FieldError.OutOfRange(LowestVersion, newest));
            }

            if (change.Key == latest.Key && Current(minimum) is var oldest && latest.Read(change.Value) < oldest)
            {
                throw Validation.Failure("value", FieldError.OutOfRange(oldest, HighestVersion));
            }
        }

        AppVersion Current(Setting<AppVersion> setting) =>
            Find(all, setting.Key, change.Scope) is { } stored ? setting.Read(stored.Value) : setting.Default;
    }

    private static StoredSetting? Find(IReadOnlyList<StoredSetting> all, string key, string scope) =>
        all.SingleOrDefault(stored => stored.Key == key && stored.Scope == scope);
}

/// <summary>
/// Reads the values again when one has changed. The server that made the change has done so
/// already. The others also look by themselves, because only one of them gets the event.
/// </summary>
internal sealed class SettingChangedHandler(ISettingCache cache) : IHandles<SettingChanged>
{
    public Task HandleAsync(EventEnvelope<SettingChanged> envelope, CancellationToken cancellationToken) =>
        cache.RefreshAsync(cancellationToken);
}
