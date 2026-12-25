using Microsoft.Extensions.DependencyInjection;
using Taxi.Modules.Catalog.Application.Places;
using Taxi.Modules.Catalog.Domain;

namespace Taxi.Modules.Catalog.Infrastructure;

/// <summary>One copy of the table of the places for the whole process.</summary>
internal sealed class PlaceMemory : IPlaceMemory, IDisposable
{
    private readonly ProcessCopy<IReadOnlyList<KnownPlace>> _places;

    public PlaceMemory(IServiceScopeFactory scopes, TimeProvider clock) => _places = new(clock, async cancellationToken =>
    {
        await using var scope = scopes.CreateAsyncScope();
        var places = await scope.ServiceProvider.GetRequiredService<IPlaceStore>().ReadAsync(cancellationToken);
        return [.. places.Select(place => new KnownPlace(place))];
    });

    public ValueTask<IReadOnlyList<KnownPlace>> GetAsync(CancellationToken cancellationToken) => _places.GetAsync(cancellationToken);

    public void Forget() => _places.Forget();

    public void Dispose() => _places.Dispose();
}
