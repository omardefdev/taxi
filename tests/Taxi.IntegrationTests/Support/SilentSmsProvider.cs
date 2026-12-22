using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Taxi.Modules.Messaging.Application;

namespace Taxi.IntegrationTests.Support;

/// <summary>Stands for the provider that PLAN-37 brings, so that a test can start a server in <c>Production</c>.</summary>
internal sealed class SilentSmsProvider : ISmsProvider
{
    public Task DeliverAsync(ReadySms message, CancellationToken cancellationToken) => Task.CompletedTask;

    public static void AddTo(IWebHostBuilder builder) =>
        builder.ConfigureServices(services => services.AddSingleton<ISmsProvider, SilentSmsProvider>());
}
