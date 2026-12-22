using Taxi.Shared.Primitives;

namespace Taxi.Modules.Messaging.Application;

/// <summary>Somebody who delivers an SMS. PLAN-37 brings the real one.</summary>
internal interface ISmsProvider
{
    /// <summary>Returns when the provider has taken the message.</summary>
    Task DeliverAsync(ReadySms message, CancellationToken cancellationToken);
}

/// <summary>A message with its final text. It is no record, because the text can hold a code.</summary>
internal sealed class ReadySms(string kind, PhoneNumber to, string text)
{
    public string Kind { get; } = kind;

    public PhoneNumber To { get; } = to;

    public string Text { get; } = text;
}
