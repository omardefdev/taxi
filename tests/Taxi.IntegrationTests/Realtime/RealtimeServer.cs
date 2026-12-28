using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Events;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Staff;
using Taxi.IntegrationTests.Support;
using Taxi.Shared;
using Taxi.Shared.Realtime;

namespace Taxi.IntegrationTests.Realtime;

/// <summary>The event of the tests. The module Identity sends it, because it has a table to change.</summary>
internal sealed record ProbeNews(string Note) : IRealtimeEvent
{
    public static RealtimeEventType EventType { get; } = new(ModuleNames.Identity, "ProbeNews", Version: 3, RealtimeHubs.All);
}

/// <summary>An event with a secret, as the trip code will be one.</summary>
internal sealed record ProbeSecret(string Code) : IRealtimeEvent
{
    public static RealtimeEventType EventType { get; } =
        new(ModuleNames.Identity, "ProbeSecret", Version: 1, RealtimeHubs.Rider, HoldsSecret: true);
}

/// <summary>An event that no module registered.</summary>
internal sealed record ForgottenNews : IRealtimeEvent
{
    public static RealtimeEventType EventType { get; } = new(ModuleNames.Identity, "ForgottenNews", Version: 1, RealtimeHubs.All);
}

/// <summary>
/// The two servers of the tests of the channel, one with accounts of the apps and one with staff. Each
/// has a database of its own, and a clock that also moves the check of the sessions.
/// </summary>
public class RealtimeServer : IAsyncLifetime
{
    public RealtimeServer(PostgresServer postgres)
        : this(postgres, firstOfApps: null)
    {
    }

    /// <param name="postgres">The database server of the run.</param>
    /// <param name="firstOfApps">What only the first server of the apps gets.</param>
    private protected RealtimeServer(PostgresServer postgres, Action<IWebHostBuilder>? firstOfApps)
    {
        Apps = new(postgres) { Always = AddEvents, First = firstOfApps, Clock = { MovesPeriods = true } };
        Staff = new(postgres, AddEvents) { Clock = { MovesPeriods = true } };
    }

    internal IdentityServer Apps { get; }

    internal StaffServer Staff { get; }

    public async ValueTask InitializeAsync() =>
        await Task.WhenAll(Apps.InitializeAsync().AsTask(), Staff.InitializeAsync().AsTask());

    public async ValueTask DisposeAsync()
    {
        GC.SuppressFinalize(this);
        await Apps.DisposeAsync();
        await Staff.DisposeAsync();
    }

    /// <summary>Sends to the open connections of a host, and stores nothing.</summary>
    internal static async Task SendNowAsync<T>(TaxiHost host, RealtimeReceiver receiver, T data, long sequence = 1)
        where T : IRealtimeEvent
    {
        await using var scope = host.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IRealtimeSender>().SendNowAsync(
            receiver, RealtimeSubject.Record("probe", Guid.NewGuid(), sequence), data, TestContext.Current.CancellationToken);
    }

    internal static void AddEvents(IWebHostBuilder builder) => builder.ConfigureServices(services =>
        services.AddRealtimeEvent<ProbeNews>().AddRealtimeEvent<ProbeSecret>());
}

/// <summary>
/// The same for a test that connects to a server of its own. An event reaches only the connections of
/// the server that handles it (D-141), so the first server of the apps leaves every event to that one.
/// </summary>
public sealed class RealtimeServerWithoutDelivery(PostgresServer postgres) : RealtimeServer(
    postgres, builder => builder.ConfigureServices(services => services.Configure(EventHost.NoDelivery)));
