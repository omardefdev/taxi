using Taxi.Shared.Messaging;

namespace Taxi.Modules.Messaging.Application;

/// <summary>Builds the text of a message in the language of the recipient and gives it to the provider (C-16).</summary>
internal sealed class SmsSender(ISmsProvider provider) : ISmsSender
{
    public Task SendAsync(SmsMessage message, CancellationToken cancellationToken) =>
        provider.DeliverAsync(new(message.Kind, message.To, SmsTexts.Build(message)), cancellationToken);
}
