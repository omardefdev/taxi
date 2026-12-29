using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Taxi.Modules.Messaging.Application.Pushes;
using Taxi.Modules.Messaging.Infrastructure.Fcm;

namespace Taxi.Modules.Messaging.Infrastructure;

/// <summary>
/// Chooses who brings the pushes to the phones (PLAN-19 section 3.10): FCM with a key, and without one the test provider in
/// <c>Development</c> and in <c>Staging</c>. A server without a push service starts too, because the lists, the channel
/// and the SMS work without it.
/// </summary>
internal static class PushServices
{
    public static void AddTo(IServiceCollection services)
    {
        FcmCalls.AddClient(services);
        services.AddSingleton<TestPushService>();
        services.AddSingleton<ISentPushes>(provider => provider.GetRequiredService<TestPushService>());
        services.AddSingleton(Choose);
        services.AddHostedService<PushServiceNote>();
    }

    private static IPushService Choose(IServiceProvider provider)
    {
        var configuration = provider.GetRequiredService<IConfiguration>();
        if (configuration[ServiceAccount.Setting] is not { } text || string.IsNullOrWhiteSpace(text))
        {
            return provider.GetRequiredService<IHostEnvironment>().IsProduction()
                ? new NoPushService(hasBadKey: false)
                : provider.GetRequiredService<TestPushService>();
        }

        return ServiceAccount.Read(text) is { } account
            ? CreateFcm(provider, configuration, account)
            : new NoPushService(hasBadKey: true);
    }

    private static FcmPushService CreateFcm(IServiceProvider provider, IConfiguration configuration, ServiceAccount account)
    {
        var calls = new FcmCalls(
            provider.GetRequiredService<IHttpClientFactory>(),
            new(
                AddressIn(configuration, FcmAddresses.SignInSetting, FcmAddresses.GoogleSignIn),
                AddressIn(configuration, FcmAddresses.ServiceSetting, FcmAddresses.GoogleService)),
            provider.GetRequiredService<TimeProvider>());
        var clock = provider.GetRequiredService<TimeProvider>();
        return new(account, new FcmAccess(account, calls, clock), calls, clock, provider.GetRequiredService<ILogger<FcmPushService>>());
    }

    private static Uri AddressIn(IConfiguration configuration, string setting, string google) =>
        configuration[setting] is not { Length: > 0 } text
            ? new(google)
            : Uri.TryCreate(text, UriKind.Absolute, out var address)
                && (address.Scheme == Uri.UriSchemeHttp || address.Scheme == Uri.UriSchemeHttps) && address.PathAndQuery == "/"
                ? address
                : throw new InvalidOperationException($"The setting {setting} is no address of a server. See docs/dev/README.md.");
}

/// <summary>A server without a push service. Everything else of a notification works.</summary>
/// <param name="hasBadKey">Whether there is a key, and nobody can read it.</param>
internal sealed class NoPushService(bool hasBadKey) : IPushService
{
    public bool HasBadKey { get; } = hasBadKey;

    public bool IsThere => false;

    public Task<PushAnswer> HandOverAsync(PushMessage push, Taxi.Shared.Identity.PushAddress address, CancellationToken cancellationToken) =>
        throw new InvalidOperationException("This server has no push service.");
}

/// <summary>Says once at the start who brings the pushes, and nothing of a key.</summary>
internal sealed partial class PushServiceNote(IPushService service, ILogger<PushServiceNote> logger) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken)
    {
        switch (service)
        {
            case FcmPushService:
                LogFcm(logger);
                break;
            case TestPushService:
                LogTestProvider(logger);
                break;
            case NoPushService { HasBadKey: true }:
                LogBadKey(logger, ServiceAccount.Setting);
                break;
            default:
                LogNone(logger, ServiceAccount.Setting);
                break;
        }

        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    [LoggerMessage(Level = LogLevel.Information, Message = "The pushes go out through FCM")]
    private static partial void LogFcm(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "The test provider keeps the pushes. No phone gets one")]
    private static partial void LogTestProvider(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "No push goes out, because {Setting} is not set")]
    private static partial void LogNone(ILogger logger, string setting);

    [LoggerMessage(Level = LogLevel.Error, Message = "No push goes out, because {Setting} is no key of a service account")]
    private static partial void LogBadKey(ILogger logger, string setting);
}
