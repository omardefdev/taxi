using Taxi.Shared.Staff;

namespace Taxi.Shared.Audit;

/// <summary>
/// The one way into the audit log. The record is stored with the next save of the module that changes
/// something, so the change and its record exist together or not at all (C-14 BR-2).
/// </summary>
public interface IAuditLog
{
    /// <summary>
    /// Call it before the save, in the same scope as the change. The time, the trace and the network
    /// address of the request are added here.
    /// </summary>
    /// <param name="actor">Who does it.</param>
    /// <param name="record">What was done. A record that is too large for the log is refused at once.</param>
    void Record(Actor actor, AuditRecord record);
}
