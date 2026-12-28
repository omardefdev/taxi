using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Taxi.Modules.Messaging.Api;
using Taxi.Modules.Messaging.Api.Realtime;
using Taxi.Modules.Messaging.Application;
using Taxi.Modules.Messaging.Application.Realtime;
using Taxi.Modules.Messaging.Infrastructure;
using Taxi.Persistence;
using Taxi.Persistence.Events;
using Taxi.Shared;
using Taxi.Shared.Identity;
using Taxi.Shared.Messaging;
using Taxi.Shared.Realtime;

namespace Taxi.Modules.Messaging;

/// <summary>Notifications over the realtime channel, push and SMS, and their templates.</summary>
public sealed class MessagingModule : IModule
{
    /// <inheritdoc />
    public string Name => ModuleNames.Messaging;

    /// <inheritdoc />
    public void AddServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddModuleDbContext<MessagingDbContext>(Name);

        services.AddSingleton<TestSmsProvider>();
        services.AddSingleton<ISmsProvider>(provider => provider.GetRequiredService<TestSmsProvider>());
        services.AddSingleton<ISentMessages>(provider => provider.GetRequiredService<TestSmsProvider>());
        services.AddSingleton<ISmsSender, SmsSender>();
        services.AddHostedService<SmsProviderCheck>();
        AddRealtime(services, configuration);
    }

    /// <inheritdoc />
    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapSmsPage();
        endpoints.MapHubs();
    }

    private static void AddRealtime(IServiceCollection services, IConfiguration configuration)
    {
        var hubs = services.AddHubs();
        if (configuration.GetValue<bool>(ChannelOverStore.Setting))
        {
            hubs.AddChannelOverStore();
        }
        else
        {
            services.AddSingleton<IChannelCarrier, MemoryCarrier>();
        }

        services.AddSingleton<ChannelNews>();
        services.AddSingleton<OpenConnections>();
        services.AddEventHandler<SessionEnded, EndedSessions>();
        services.AddHostedService<SessionWatch>();

        services.AddSingleton<RealtimeCatalog>();
        services.AddSingleton<RealtimeDescription>();
        services.AddScoped<IRealtimeSender, RealtimeSender>();
        services.AddRealtimeReceiver<RealtimeDelivery>();
        services.AddScoped<IChannelTest, ChannelTest>();
        services.AddRealtimeEvent<ChannelOpened>();
        services.AddRealtimeEvent<ChannelTested>();
    }
}
