using Taxi.Modules.Catalog.Domain;

namespace Taxi.Modules.Catalog.Application.Places;

/// <summary>The places in the memory of this server. Every search looks through all of them.</summary>
internal interface IPlaceMemory
{
    /// <summary>The places. The copy is never older than 30 seconds, also when another process changed the table.</summary>
    ValueTask<IReadOnlyList<KnownPlace>> GetAsync(CancellationToken cancellationToken);

    /// <summary>This process changed the table, so the next question reads it again.</summary>
    void Forget();
}
