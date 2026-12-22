using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Taxi.Modules.Messaging.Api;
using Taxi.Modules.Messaging.Application;
using Taxi.Modules.Messaging.Infrastructure;
using Taxi.Shared;
using Taxi.Shared.Messaging;

namespace Taxi.Modules.Messaging;

/// <summary>Notifications over the realtime channel, push and SMS, and their templates.</summary>
public sealed class MessagingModule : IModule
{
    /// <inheritdoc />
    public string Name => ModuleNames.Messaging;

    /// <inheritdoc />
    public void AddServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<TestSmsProvider>();
        services.AddSingleton<ISmsProvider>(provider => provider.GetRequiredService<TestSmsProvider>());
        services.AddSingleton<ISentMessages>(provider => provider.GetRequiredService<TestSmsProvider>());
        services.AddSingleton<ISmsSender, SmsSender>();
        services.AddHostedService<SmsProviderCheck>();
    }

    /// <inheritdoc />
    public void MapEndpoints(IEndpointRouteBuilder endpoints) => endpoints.MapSmsPage();
}
