using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using Taxi.Modules.Messaging.Application.Notifications;
using Taxi.Modules.Messaging.Domain;
using Taxi.Shared.Errors;
using Taxi.Shared.Messaging;
using Taxi.Shared.Settings;

namespace Taxi.Modules.Messaging.Application;

/// <summary>
/// Builds the text of a message in the language of the recipient and gives it to the provider (C-16). The text comes from
/// the same place as the one of a notification.
/// </summary>
internal sealed class SmsSender(IServiceScopeFactory scopes, ISmsProvider provider) : ISmsSender
{
    public async Task<bool> SendAsync(SmsMessage message, CancellationToken cancellationToken)
    {
        // A failure names a place and never a value, because a value can be a code.
        var kind = NotificationKinds.Find(message.Kind) is { } known && known.Ways.HasFlag(NotificationWays.Sms)
            ? known
            : throw new InvalidOperationException($"No text for a message of the kind '{message.Kind}'.");
        var values = kind.Values.Where(value => IsThere(message, value))
            .ToDictionary(value => value.Name, value => Read(message, value.Name), StringComparer.Ordinal);
        await using var scope = scopes.CreateAsyncScope();
        var kinds = await scope.ServiceProvider.GetRequiredService<ISettings>().GetAsync(MessagingSettings.SmsEvents, cancellationToken);
        if (!kinds.Contains(kind.Key, StringComparer.Ordinal))
        {
            return false;
        }

        var texts = await scope.ServiceProvider.GetRequiredService<NotificationTexts>().ReadAsync(kind, cancellationToken);
        var text = texts.Fill(values, message.Language);
        await provider.DeliverAsync(new(message.Kind, message.To, text), cancellationToken);
        return true;
    }

    /// <summary>Whether the text gets this value. It does without a name that would make it too long.</summary>
    private static bool IsThere(SmsMessage message, TextValue value) => message.Values.TryGetValue(value.Name, out var said)
        ? !value.NamesPerson || said.Length <= NotificationKinds.LongestName
        : value.CanBeMissing ? false : throw new InvalidOperationException($"The message '{message.Kind}' came without '{value.Name}'.");

    private static LocalizedText Read(SmsMessage message, string name) => name == NotificationKinds.MinutesLeft
        ? TextForms.Minutes(int.Parse(message.Values[name], NumberStyles.None, CultureInfo.InvariantCulture))
        : TextForms.Same(message.Values[name]);
}
