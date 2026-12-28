using Taxi.Modules.Messaging.Domain;
using Taxi.Shared.Audit;
using Taxi.Shared.Errors;
using Taxi.Shared.Messaging;
using Taxi.Shared.Requests;
using Taxi.Shared.Staff;

namespace Taxi.Modules.Messaging.Application.Notifications;

/// <summary>The texts of the notifications for staff (PLAN-19 section 3.14).</summary>
internal sealed class NotificationTextService(INotificationTextStore store, IAuditLog audit) : INotificationTexts
{
    private const string Manage = Permissions.Messaging.TemplateManage;

    public async Task<IReadOnlyList<NotificationTextView>> ListAsync(Actor actor, CancellationToken cancellationToken)
    {
        actor.Require(Manage);
        var written = (await store.ListAsync(cancellationToken)).ToDictionary(text => text.Kind, StringComparer.Ordinal);
        return [.. NotificationKinds.All.Select(kind => ViewOf(kind, written.GetValueOrDefault(kind.Key)))];
    }

    public async Task<NotificationTextView> GetAsync(Actor actor, string kind, CancellationToken cancellationToken)
    {
        actor.Require(Manage);
        var known = KindOf(kind);
        return ViewOf(known, await store.FindAsync(known.Key, cancellationToken));
    }

    public async Task ChangeAsync(Actor actor, string kind, NotificationTextForm form, long rowVersion, CancellationToken cancellationToken)
    {
        actor.Require(Manage);
        var known = KindOf(kind);
        var (arabic, english) = (form.Arabic?.Trim(), form.English?.Trim());
        var validation = new Validation();
        Check("arabic", arabic, Language.Arabic);
        Check("english", english, Language.English);
        validation.ThrowIfAny();
        await SaveAsync(
            actor, known, arabic == known.Default.Arabic ? null : arabic, english == known.Default.English ? null : english, rowVersion, cancellationToken);

        void Check(string field, string? text, Language language)
        {
            if (KindText.Read(known, text, language, out var error) is null)
            {
                validation.Add(field, error!);
            }
        }
    }

    public Task ResetAsync(Actor actor, string kind, long rowVersion, CancellationToken cancellationToken)
    {
        actor.Require(Manage);
        return SaveAsync(actor, KindOf(kind), arabic: null, english: null, rowVersion, cancellationToken);
    }

    /// <summary>Stores the texts of staff, where null is the default. What stays the same writes nothing.</summary>
    private async Task SaveAsync(
        Actor actor, NotificationKind kind, string? arabic, string? english, long rowVersion, CancellationToken cancellationToken)
    {
        var text = await store.FindAsync(kind.Key, cancellationToken) ?? new() { Kind = kind.Key };
        if (text.RowVersion != rowVersion)
        {
            throw new AppException(CommonErrors.VersionConflict);
        }

        if (text.Arabic == arabic && text.English == english)
        {
            return;
        }

        audit.Record(actor, new(
            "messaging.notification_text.changed",
            "notification_text",
            kind.Key,
            AuditChange.Of("arabic", text.Arabic ?? kind.Default.Arabic, arabic ?? kind.Default.Arabic),
            AuditChange.Of("english", text.English ?? kind.Default.English, english ?? kind.Default.English)));
        (text.Arabic, text.English) = (arabic, english);
        await store.SaveAsync(text, cancellationToken);
    }

    private static NotificationKind KindOf(string key) => NotificationKinds.Find(key) ?? throw new AppException(CommonErrors.NotFound);

    private static NotificationTextView ViewOf(NotificationKind kind, NotificationText? written) => new()
    {
        Kind = kind.Key,
        Event = kind.Event,
        Reader = kind.Reader,
        Ways = kind.Ways,
        IsListed = kind.IsListed,
        Values = [.. kind.Values.Select(value => new NotificationValue(value.Name, value.CanBeMissing, value.Example))],
        Arabic = TextOf(kind, written, Language.Arabic),
        English = TextOf(kind, written, Language.English),
        RowVersion = written?.RowVersion ?? 0,
    };

    private static TextOfKind TextOf(NotificationKind kind, NotificationText? written, Language language)
    {
        var fallback = kind.Default.In(language);
        var ofStaff = written?.In(language);
        FieldError? error = null;
        var read = ofStaff is null ? null : KindText.Read(kind, ofStaff, language, out error);
        var counting = read ?? NotificationTexts.DefaultOf(kind, language);
        var example = counting.Fill(kind.ExampleValues, language);
        return new()
        {
            Written = ofStaff ?? fallback,
            Default = fallback,
            Counting = read is null ? fallback : ofStaff!,
            IsOfStaff = ofStaff is not null,
            PassedOver = error,
            Example = example,
            ExampleOfPush = kind.GoesByPush ? counting.Fill(kind.WithoutPerson(kind.ExampleValues), language) : null,
            Sms = SmsLength.Of(example),
        };
    }
}
