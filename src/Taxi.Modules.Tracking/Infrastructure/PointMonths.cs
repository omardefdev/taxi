using Microsoft.EntityFrameworkCore;
using Taxi.Modules.Tracking.Application;
using Taxi.Modules.Tracking.Domain;

namespace Taxi.Modules.Tracking.Infrastructure;

/// <summary>Makes the partitions of <c>tracking.location_pings</c>, by the function that its migration brought.</summary>
internal sealed class PointMonths(TrackingDbContext context) : IPointMonths
{
    // One statement, so the partition is there with every point of its month, or nothing has changed.
    public async Task<bool> AddAsync(PointMonth month, CancellationToken cancellationToken) =>
        (await context.Database.SqlQuery<bool>($"SELECT tracking.add_location_month({month.Begin}) AS value").ToListAsync(cancellationToken))[0];
}
