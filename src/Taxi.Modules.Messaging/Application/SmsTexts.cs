using System.Collections.Frozen;
using System.Text.RegularExpressions;
using Taxi.Shared.Errors;
using Taxi.Shared.Messaging;

namespace Taxi.Modules.Messaging.Application;

/// <summary>The texts of the messages. A test compares them with docs/spec/07-notifications.md.</summary>
internal static partial class SmsTexts
{
    public static FrozenDictionary<string, LocalizedText> All { get; } = new Dictionary<string, LocalizedText>(StringComparer.Ordinal)
    {
        [SmsKinds.VerificationCode] = new(
            "رمز التحقق: {code}. صالح لمدة {minutes} دقيقة. لا تشاركه مع أحد.",
            "Verification code: {code}. Valid for {minutes} minutes. Do not share it."),
    }.ToFrozenDictionary(StringComparer.Ordinal);

    /// <summary>The text of a message with its values. A failure names a place and never a value.</summary>
    public static string Build(SmsMessage message)
    {
        if (!All.TryGetValue(message.Kind, out var text))
        {
            throw new InvalidOperationException($"No text for a message of the kind '{message.Kind}'.");
        }

        return Place().Replace(text.In(message.Language), place =>
            message.Values.TryGetValue(place.Groups["name"].Value, out var value)
                ? value
                : throw new InvalidOperationException($"The message '{message.Kind}' came without '{place.Groups["name"].Value}'."));
    }

    [GeneratedRegex(@"\{(?<name>[A-Za-z]+)\}", RegexOptions.CultureInvariant)]
    private static partial Regex Place();
}
