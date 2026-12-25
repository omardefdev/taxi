using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Taxi.Modules.Catalog.Application.Records;
using Taxi.Modules.Catalog.Domain;
using Taxi.Shared.Primitives;

namespace Taxi.Modules.Catalog.Infrastructure.Records;

/// <summary>
/// The middle of the active zones for the whole process. While the database is away the last known one
/// stays in use, as the settings do: an app gets both in one answer, and a map opens somewhere in any case.
/// </summary>
internal sealed partial class AreaMemory : IAreaMemory, IDisposable
{
    private readonly ProcessCopy<GeoPoint?> _middle;
    private GeoPoint? _last;

    public AreaMemory(IServiceScopeFactory scopes, TimeProvider clock, ILogger<AreaMemory> logger) => _middle = new(clock, async cancellationToken =>
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            _last = AreaMiddle.Of(await scope.ServiceProvider.GetRequiredService<IZoneStore>().ListMiddlesAsync(cancellationToken));
        }
#pragma warning disable CA1031 // The next reading tries again, at the end of the lifetime of a copy.
        catch (Exception failure) when (!cancellationToken.IsCancellationRequested)
#pragma warning restore CA1031
        {
            LogNotRead(logger, failure);
        }

        return _last;
    });

    public ValueTask<GeoPoint?> GetMiddleAsync(CancellationToken cancellationToken) => _middle.GetAsync(cancellationToken);

    public void Forget() => _middle.Forget();

    public void Dispose() => _middle.Dispose();

    [LoggerMessage(Level = LogLevel.Warning, Message = "The middle of the zones could not be read. The last known one is used")]
    private static partial void LogNotRead(ILogger logger, Exception failure);
}
