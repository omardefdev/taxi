using Taxi.Modules.Admin.Application;
using Taxi.Shared.Audit;
using Taxi.Shared.Staff;

namespace Taxi.Modules.Admin.Infrastructure;

/// <summary>Puts a record into the outbox of the module, on its own.</summary>
internal sealed class AccessRecords(AdminDbContext context, IAuditLog audit) : IAccessRecords
{
    public Task AddAsync(Actor actor, AuditRecord record, CancellationToken cancellationToken)
    {
        audit.Record(actor, record);
        return context.SaveChangesAsync(cancellationToken);
    }
}
