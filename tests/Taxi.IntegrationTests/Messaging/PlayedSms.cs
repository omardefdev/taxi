using System.Collections.Concurrent;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Taxi.Modules.Messaging.Application;
using Taxi.Shared.Messaging;

namespace Taxi.IntegrationTests.Messaging;

/// <summary>
/// A provider of SMS of a test. It keeps every message but the verification codes of both purposes, which go on to the
/// provider that the sign-in of the tests reads.
/// </summary>
internal sealed class PlayedSms : ISmsProvider
{
    private readonly ConcurrentQueue<ReadySms> _got = new();

    private ISmsProvider? _codes;

    /// <summary>It keeps the message and fails then.</summary>
    public bool IsBroken { get; set; }

    /// <summary>What happens while the server waits for the provider.</summary>
    public Func<Task>? Meanwhile { get; set; }

    public IReadOnlyList<ReadySms> Got => [.. _got];

    public void AddTo(IWebHostBuilder builder) => builder.ConfigureServices(services =>
    {
        services.RemoveAll<ISmsProvider>();
        services.AddSingleton<ISmsProvider>(provider =>
        {
            _codes = provider.GetRequiredService<ISentMessages>() as ISmsProvider;
            return this;
        });
    });

    public async Task DeliverAsync(ReadySms message, CancellationToken cancellationToken)
    {
        if (message.Kind is SmsKinds.VerificationCode or SmsKinds.AccountDeletionCode)
        {
            await _codes!.DeliverAsync(message, cancellationToken);
            return;
        }

        _got.Enqueue(message);
        await (Meanwhile?.Invoke() ?? Task.CompletedTask);
        if (IsBroken)
        {
            throw new InvalidOperationException("The secret of a played failure");
        }
    }
}
