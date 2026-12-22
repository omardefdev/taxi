using Microsoft.EntityFrameworkCore;
using Taxi.Modules.Admin.Application;
using Taxi.Modules.Admin.Domain;

namespace Taxi.Modules.Admin.Infrastructure;

/// <summary>Keeps the values in the table <c>admin.settings</c>.</summary>
internal sealed class SettingStore(AdminDbContext context) : ISettingStore
{
    public async Task ChangeAsync(
        Func<IReadOnlyList<StoredSetting>, StoredSetting> step, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        // One rule compares two settings, and a new value has no row that could be locked. A change
        // is rare, so the others wait for its end. Readers do not wait.
        await context.Database.ExecuteSqlRawAsync(
            "LOCK TABLE admin.settings IN SHARE ROW EXCLUSIVE MODE", cancellationToken);
        var changed = step(await context.Settings.ToListAsync(cancellationToken));
        if (context.Entry(changed).State == EntityState.Detached)
        {
            context.Settings.Add(changed);
        }

        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}
