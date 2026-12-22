using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Taxi.Shared;

namespace Taxi.Modules.Messaging;

/// <summary>Notifications over the realtime channel, push and SMS, and their templates.</summary>
public sealed class MessagingModule : IModule
{
    /// <inheritdoc />
    public string Name => ModuleNames.Messaging;

    /// <inheritdoc />
    public void AddServices(IServiceCollection services, IConfiguration configuration)
    {
    }

    /// <inheritdoc />
    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
    }
}
