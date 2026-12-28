using Taxi.Shared.Primitives;
using Taxi.Shared.Requests;

namespace Taxi.Shared.Messaging;

/// <summary>
/// The only way to send an SMS (C-16 BR-1). The module Messaging builds the text and gives it to a
/// provider. A caller sends after its own change is stored, because a message cannot be taken back.
/// </summary>
public interface ISmsSender
{
    /// <summary>Returns when a provider has taken the message.</summary>
    Task SendAsync(SmsMessage message, CancellationToken cancellationToken);
}

/// <summary>
/// What a module wants to say. It can hold a code, so it is no record: a record would write its
/// values into every log line that names it.
/// </summary>
/// <param name="kind">One of <see cref="SmsKinds"/>.</param>
/// <param name="to">The number of the recipient.</param>
/// <param name="language">The language that the recipient reads.</param>
/// <param name="values">The words in braces of the text, for example <c>code</c>.</param>
public sealed class SmsMessage(
    string kind, PhoneNumber to, Language language, IReadOnlyDictionary<string, string> values)
{
    public string Kind { get; } = kind;

    public PhoneNumber To { get; } = to;

    public Language Language { get; } = language;

    public IReadOnlyDictionary<string, string> Values { get; } = values;
}

/// <summary>The kinds of messages. A kind is the key of its text in docs/spec/07-notifications.md.</summary>
public static class SmsKinds
{
    /// <summary>With the values <c>code</c> and <c>minutes</c>.</summary>
    public const string VerificationCode = "ntf.otp_code";

    /// <summary>The code with which a ride starts. PLAN-20 makes it, and until then nobody sends one.</summary>
    public const string TripCode = "ntf.trip_code_rider";
}
