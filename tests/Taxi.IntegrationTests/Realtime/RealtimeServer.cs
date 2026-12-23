using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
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
public sealed class RealtimeServer(PostgresServer postgres) : IAsyncLifetime
{
    internal IdentityServer Apps { get; } = new(postgres) { Always = AddEvents, Clock = { MovesPeriods = true } };

    internal StaffServer Staff { get; } = new(postgres, AddEvents) { Clock = { MovesPeriods = true } };

    public async ValueTask InitializeAsync() =>
        await Task.WhenAll(Apps.InitializeAsync().AsTask(), Staff.InitializeAsync().AsTask());

    public async ValueTask DisposeAsync()
    {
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

    private static void AddEvents(IWebHostBuilder builder) => builder.ConfigureServices(services =>
        services.AddRealtimeEvent<ProbeNews>().AddRealtimeEvent<ProbeSecret>());
}
