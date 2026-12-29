using Microsoft.Extensions.Logging;
using Taxi.Modules.Messaging.Domain;
using Taxi.Shared.Errors;
using Taxi.Shared.Requests;

namespace Taxi.Modules.Messaging.Application.Notifications;

/// <summary>The texts that staff wrote.</summary>
internal interface INotificationTextStore
{
    /// <summary>The text of a kind, or null while staff wrote none.</summary>
    Task<NotificationText?> FindAsync(string kind, CancellationToken cancellationToken);

    Task<IReadOnlyList<NotificationText>> ListAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Stores a new text or a changed one, with its audit entry. Fails with <c>common.version_conflict</c> when somebody
    /// else was faster.
    /// </summary>
    Task SaveAsync(NotificationText text, CancellationToken cancellationToken);
}

/// <summary>The texts of one kind that count now.</summary>
internal sealed class KindTexts(KindText arabic, KindText english)
{
    public LocalizedText Fill(IReadOnlyDictionary<string, LocalizedText> values) =>
        new(arabic.Fill(values, Language.Arabic), english.Fill(values, Language.English));

    public string Fill(IReadOnlyDictionary<string, LocalizedText> values, Language language) =>
        (language == Language.English ? english : arabic).Fill(values, language);
}

/// <summary>
/// Finds the texts of a kind: the one of staff when there is one that passes the checks, and the default otherwise. Every
/// notification and every SMS takes its text from here.
/// </summary>
internal sealed partial class NotificationTexts(INotificationTextStore store, ILogger<NotificationTexts> logger)
{
    public async Task<KindTexts> ReadAsync(NotificationKind kind, CancellationToken cancellationToken)
    {
        var written = await store.FindAsync(kind.Key, cancellationToken);
        return new(Choose(kind, written, Language.Arabic), Choose(kind, written, Language.English));
    }

    /// <summary>The default of a kind. A test reads each of them, so none is refused here.</summary>
    public static KindText DefaultOf(NotificationKind kind, Language language) =>
        KindText.Read(kind, kind.Default.In(language), language, out _)
            ?? throw new InvalidOperationException($"The default text of {kind.Key} is none.");

    private KindText Choose(NotificationKind kind, NotificationText? written, Language language)
    {
        if (written?.In(language) is not { } text)
        {
            return DefaultOf(kind, language);
        }

        if (KindText.Read(kind, text, language, out _) is { } read)
        {
            return read;
        }

        // A new version changed what the kind knows. The page of the texts says so too.
        LogPassedOver(logger, kind.Key, language);
        return DefaultOf(kind, language);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The text of staff for {Kind} in {Language} does not count any more. The default is used")]
    private static partial void LogPassedOver(ILogger logger, string kind, Language language);
}
