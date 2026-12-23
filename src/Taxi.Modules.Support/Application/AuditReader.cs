using Taxi.Shared.Audit;
using Taxi.Shared.Errors;
using Taxi.Shared.Staff;

namespace Taxi.Modules.Support.Application;

/// <summary>Finds the entries of a filter that is known to be right.</summary>
internal interface IAuditEntries
{
    Task<AuditPage> FindAsync(AuditFilter filter, CancellationToken cancellationToken);
}

/// <summary>Reads the audit log for a staff member who may (C-14).</summary>
internal sealed class AuditReader(IAuditEntries entries) : IAuditReader
{
    private const int LastPage = 1_000_000;

    public async Task<AuditPage> ReadAsync(StaffCaller reader, AuditFilter filter, CancellationToken cancellationToken)
    {
        Actor.Of(reader).Require(Permissions.Support.AuditView);
        new Validation()
            .Require(filter.SubjectId is null || filter.SubjectKind is not null, "subjectKind", FieldError.Required)
            .Require(filter.Page is >= 1 and <= LastPage, "page", FieldError.OutOfRange(1, LastPage))
            .Require(filter.PageSize is >= 1 and <= AuditFilter.LargestPage, "pageSize", FieldError.OutOfRange(1, AuditFilter.LargestPage))
            .ThrowIfAny();
        return await entries.FindAsync(filter, cancellationToken);
    }
}
