using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Events;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Support;

namespace Taxi.IntegrationTests.Dispatch;

/// <summary>
/// The accounts of the tests of the module Dispatch. This server handles no event, so each one is handled by the
/// server of the test, which knows the real trips.
/// </summary>
public sealed class DispatchServer(PostgresServer postgres) : IAsyncLifetime
{
    internal IdentityServer Apps { get; } = new(postgres)
    {
        First = builder => builder.ConfigureServices(services => services.Configure(EventHost.NoDelivery)),
    };

    public ValueTask InitializeAsync() => Apps.InitializeAsync();

    public ValueTask DisposeAsync() => Apps.DisposeAsync();
}
