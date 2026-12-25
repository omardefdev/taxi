using Taxi.Shared.Audit;
using Taxi.Shared.Panel;
using Taxi.Shared.Staff;

namespace Taxi.Modules.Admin.Application;

/// <summary>Checks the permission of a page on every request, and records each refusal (F-17 BR-4, C-11).</summary>
internal sealed class PanelAccess(IAccessRecords records) : IPanelAccess
{
    public const string Refused = "admin.access.refused";

    /// <summary>The kind of the record that such an entry is about.</summary>
    public const string Page = "page";

    public async Task<bool> AllowsAsync(StaffCaller staff, PanelRule rule, string page, CancellationToken cancellationToken)
    {
        // Of a group from which one is enough, the entry names all.
        var missing = rule.Permissions.Where(anyOf => !anyOf.Any(staff.May)).SelectMany(anyOf => anyOf).Distinct().ToList();
        if (missing.Count == 0)
        {
            return true;
        }

        await records.AddAsync(
            Actor.Of(staff), new(Refused, Page, page, AuditChange.OfList("missing_permissions", [], missing)), cancellationToken);
        return false;
    }

    public Task RecordRefusalAsync(StaffCaller staff, string page, CancellationToken cancellationToken) =>
        records.AddAsync(Actor.Of(staff), new(Refused, Page, page), cancellationToken);
}

/// <summary>Stores an audit record that belongs to no change.</summary>
internal interface IAccessRecords
{
    Task AddAsync(Actor actor, AuditRecord record, CancellationToken cancellationToken);
}
