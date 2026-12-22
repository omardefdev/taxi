using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Taxi.Modules.Messaging.Application;

namespace Taxi.Modules.Messaging.Infrastructure;

/// <summary>
/// Sends nothing. The last messages stay in the memory of this server, where a developer and the
/// tests find them. They are in no log and in no table.
/// </summary>
internal sealed class TestSmsProvider(TimeProvider clock) : ISmsProvider, ISentMessages
{
    /// <summary>Enough for an afternoon of one developer, and never a list that grows.</summary>
    public const int Kept = 50;

    private readonly Lock _lock = new();
    private readonly LinkedList<SentSms> _messages = new();

    public IReadOnlyList<SentSms> Newest
    {
        get
        {
            lock (_lock)
            {
                return [.. _messages];
            }
        }
    }

    public Task DeliverAsync(ReadySms message, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            _messages.AddFirst(new SentSms(clock.GetUtcNow(), message));
            if (_messages.Count > Kept)
            {
                _messages.RemoveLast();
            }
        }

        return Task.CompletedTask;
    }
}

/// <summary>Stops the start in <c>Production</c> with the test provider, because nobody would ever receive a code (C-16 BR-6).</summary>
internal sealed class SmsProviderCheck(IServiceProvider services, IHostEnvironment environment) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken) =>
        environment.IsProduction() && services.GetRequiredService<ISmsProvider>() is TestSmsProvider
            ? throw new InvalidOperationException("Production has no provider of SMS. The test provider sends nothing.")
            : Task.CompletedTask;

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
