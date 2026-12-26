using Microsoft.EntityFrameworkCore;
using Taxi.Modules.Catalog.Application.Estimates;
using Taxi.Modules.Catalog.Domain;

namespace Taxi.Modules.Catalog.Infrastructure.Estimates;

/// <summary>Keeps the estimates in the tables <c>catalog.estimated_routes</c> and <c>catalog.estimated_fares</c>.</summary>
internal sealed class EstimateStore(CatalogDbContext context) : IEstimateStore
{
    public async Task<DateTimeOffset?> CountAsync(EstimateRequest request, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        // The requests of one rider wait for each other. The lock ends with the transaction.
        var turn = $"catalog.estimate_requests {request.RiderId}";
        await context.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock(hashtextextended({turn}, 0))", cancellationToken);
        var start = request.CreatedAt - EstimateRequest.Window;
        var newestFirst = await context.EstimateRequests
            .Where(sent => sent.RiderId == request.RiderId && sent.CreatedAt > start)
            .OrderByDescending(sent => sent.CreatedAt)
            .Select(sent => sent.CreatedAt)
            .Take(EstimateRequest.Most)
            .ToListAsync(cancellationToken);
        if (newestFirst.Count == EstimateRequest.Most)
        {
            return newestFirst[^1] + EstimateRequest.Window;
        }

        context.EstimateRequests.Add(request);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return null;
    }

    public Task AddAsync(EstimatedRoute route, CancellationToken cancellationToken)
    {
        context.EstimatedRoutes.Add(route);
        return context.SaveChangesAsync(cancellationToken);
    }

    public Task<EstimatedFare?> ReadAsync(Guid riderId, Guid id, CancellationToken cancellationToken) =>
        context.EstimatedFares.AsNoTracking()
            .Include(fare => fare.Route)
            .Include(fare => fare.ServiceType)
            .Include(fare => fare.FareRule)
            .SingleOrDefaultAsync(fare => fare.Id == id && fare.Route.RiderId == riderId, cancellationToken);

    public async Task RemoveAsync(DateTimeOffset endedUntil, DateTimeOffset sentUntil, CancellationToken cancellationToken)
    {
        // The database deletes the fares with their route.
        await context.EstimatedRoutes.Where(route => route.EndsAt <= endedUntil).ExecuteDeleteAsync(cancellationToken);
        await context.EstimateRequests.Where(request => request.CreatedAt <= sentUntil).ExecuteDeleteAsync(cancellationToken);
    }
}
