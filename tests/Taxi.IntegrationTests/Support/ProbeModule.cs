using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Taxi.Shared;

namespace Taxi.IntegrationTests.Support;

/// <summary>A tenth module that only a test adds to the host that it starts. It holds endpoints and nothing else.</summary>
internal sealed class ProbeModule(Action<IEndpointRouteBuilder> map) : IModule
{
    public string Name => "Probe";

    public void AddServices(IServiceCollection services, IConfiguration configuration)
    {
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints) => map(endpoints);

    /// <summary>Adds the endpoints of a test to a host.</summary>
    public static void AddTo(IWebHostBuilder builder, Action<IEndpointRouteBuilder> map) =>
        builder.ConfigureServices(services => services.AddSingleton<IModule>(new ProbeModule(map)));
}
