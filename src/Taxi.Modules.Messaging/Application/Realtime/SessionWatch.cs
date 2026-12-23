using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Taxi.Shared.Realtime;
using Taxi.Shared.Requests;
using Taxi.Shared.Staff;

namespace Taxi.Modules.Messaging.Application.Realtime;

/// <summary>
/// Closes the connections whose session has ended, or whose staff member has other permissions now. A
/// connection lives as long as its session, and nothing else would tell this server of an idle session,
/// of a disabled account, or of an end that another server saw.
/// </summary>
internal sealed partial class SessionWatch(
    OpenConnections connections, IServiceScopeFactory scopes, TimeProvider clock, ILogger<SessionWatch> logger) : BackgroundService
{
    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(RealtimeTimes.SessionCheck, clock);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await LookAsync(stoppingToken);
            }
#pragma warning disable CA1031 // The watch never ends while the server runs. The next look may work again.
            catch (Exception failure) when (!stoppingToken.IsCancellationRequested)
#pragma warning restore CA1031
            {
                LogFailed(logger, failure);
            }
        }
    }

    private async Task LookAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        if (connections.Of(RealtimeHubs.BothApps) is { Count: > 0 } apps)
        {
            var live = await scope.ServiceProvider.GetRequiredService<ILiveSessions>()
                .FindLiveAsync([.. apps.Keys], cancellationToken);
            foreach (var ended in apps.Keys.Where(session => !live.Contains(session)))
            {
                connections.CloseSession(ended);
            }
        }

        if (connections.Of(RealtimeHubs.Admin) is { Count: > 0 } panel)
        {
            var open = (await scope.ServiceProvider.GetRequiredService<IStaffSessions>()
                .FindOpenAsync([.. panel.Keys], cancellationToken)).ToDictionary(staff => staff.SessionId);
            foreach (var (session, itsConnections) in panel)
            {
                // With other permissions the page opens another connection, which joins the right groups.
                if (!open.TryGetValue(session, out var staff)
                    || itsConnections.Any(connection => !connection.Groups.SetEquals(staff.Permissions)))
                {
                    connections.CloseSession(session);
                }
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "The sessions of the open connections could not be checked")]
    private static partial void LogFailed(ILogger logger, Exception failure);
}
