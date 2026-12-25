using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;
using Taxi.Shared.Catalog;

namespace Taxi.IntegrationTests.Catalog;

/// <summary>A module that keeps identifiers of the catalog, as a later plan has one.</summary>
internal sealed class PlayedUse : ICatalogUse
{
    public ConcurrentDictionary<(CatalogRecordKind Kind, Guid Id), bool> Used { get; } = [];

    /// <summary>Two modules: the first one uses nothing, so the answer of the second one counts.</summary>
    public void AddTo(IServiceCollection services)
    {
        services.AddSingleton<ICatalogUse>(new PlayedUse());
        services.AddSingleton<ICatalogUse>(this);
    }

    public Task<bool> IsUsedAsync(CatalogRecordKind kind, Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(Used.ContainsKey((kind, id)));
}
