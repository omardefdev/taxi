using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Taxi.Modules.Messaging.Api;
using Taxi.Modules.Messaging.Api.Realtime;
using Taxi.Modules.Messaging.Application;
using Taxi.Modules.Messaging.Application.Notifications;
using Taxi.Modules.Messaging.Application.Realtime;
using Taxi.Modules.Messaging.Infrastructure;
using Taxi.Persistence;
using Taxi.Persistence.Events;
using Taxi.Shared;
using Taxi.Shared.Dispatch;
using Taxi.Shared.Identity;
using Taxi.Shared.Messaging;
using Taxi.Shared.Realtime;
using Taxi.Shared.Settings;
using Taxi.Shared.Trips;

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
        AddNotifications(services);
        AddRealtime(services, configuration);
    }

    /// <inheritdoc />
    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapSmsPage();
        endpoints.MapHubs();
        endpoints.MapNotifications();
    }

    private static void AddNotifications(IServiceCollection services)
    {
        services.AddSettings(MessagingSettings.All);
        services.AddSingleton<NotificationSignal>();
        services.AddSingleton<NotificationSignalInterceptor>();
        services.ConfigureDbContext<MessagingDbContext>((provider, options) =>
            options.AddInterceptors(provider.GetRequiredService<NotificationSignalInterceptor>()));
        services.AddScoped<INotificationStore, NotificationStore>();
        services.AddScoped<INotificationTextStore, NotificationTextStore>();
        services.AddScoped<NotificationTexts>();
        services.AddScoped<INotificationTexts, NotificationTextService>();
        services.AddScoped<Questions>();
        services.AddScoped<NotificationStart>();
        services.AddScoped<NotificationLists>();

        services.AddInboxEventHandler<MessagingDbContext, TripAccepted, TripNotifications>();
        services.AddInboxEventHandler<MessagingDbContext, TripDriverArrived, TripNotifications>();
        services.AddInboxEventHandler<MessagingDbContext, TripStarted, TripNotifications>();
        services.AddInboxEventHandler<MessagingDbContext, TripEnded, TripNotifications>();
        services.AddInboxEventHandler<MessagingDbContext, TripCompleted, TripNotifications>();
        services.AddInboxEventHandler<MessagingDbContext, TripNoDriverFound, TripNotifications>();
        services.AddInboxEventHandler<MessagingDbContext, TripReturnedToSearch, TripNotifications>();
        services.AddInboxEventHandler<MessagingDbContext, TripCancelled, TripNotifications>();
        services.AddInboxEventHandler<MessagingDbContext, RiderDeleted, DeletedRiders>();
        services.AddInboxEventHandler<MessagingDbContext, OfferSent, OfferNotifications>();
        services.AddInboxEventHandler<MessagingDbContext, DriverPresenceEnded, SilenceNotifications>();
        services.AddInboxEventHandler<MessagingDbContext, TripAttentionNeeded, StaffAlerts>();
        services.AddInboxEventHandler<MessagingDbContext, TripAssignmentNeeded, StaffAlerts>();
        services.AddRealtimeEvent<NotificationCreated>();
        services.AddRealtimeEvent<TripNeedsAttention>();

        PushServices.AddTo(services);
        services.AddScoped<NotificationSteps>();
        services.AddScoped<NotificationRound>();
        services.AddScoped<NotificationRemoval>();
        services.AddOptions<NotificationWatchOptions>();
        services.AddHostedService<NotificationWatch>();
        services.AddHostedService<NotificationRemover>();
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
