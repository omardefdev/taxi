using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Taxi.Shared.Audit;
using Taxi.Shared.Json;
using Taxi.Shared.Requests;
using Taxi.Shared.Staff;

namespace Taxi.Persistence.Events;

/// <summary>
/// Stores an audit record as the event <c>&lt;module&gt;.audit.recorded.v1</c> in the outbox of the
/// module that changes something. The module Support writes it into the log.
/// </summary>
internal sealed class AuditLog(Outboxes outboxes, IRequestContext request) : IAuditLog
{
    /// <summary>More than the permissions of the largest role before and after, and far less than a page can show.</summary>
    public const int LargestBytes = 64 * 1024;

    public static string EventOf(string module) => $"{module}.audit.recorded.v1";

    /// <inheritdoc />
    public void Record(Actor actor, AuditRecord record)
    {
        var body = JsonSerializer.Serialize(
            new AuditRecorded
            {
                ActorId = actor.AccountId,
                ActorName = actor.UserName,
                Action = record.Action,
                SubjectKind = record.SubjectKind,
                SubjectId = record.SubjectId,
                Changes = record.Changes,
                NetworkAddress = request.NetworkAddress?.ToString(),
                TraceId = Activity.Current?.TraceId.ToHexString(),
            },
            JsonRules.Options);
        if (Encoding.UTF8.GetByteCount(body) > LargestBytes)
        {
            throw new ArgumentException($"The audit record {record.Action} is larger than {LargestBytes} bytes.", nameof(record));
        }

        // No record waits for another one: an entry is complete by itself, and the log is read by time.
        outboxes.Add(EventOf(record.Module), body, orderingKey: $"audit {Guid.NewGuid()}", sequence: 1);
    }
}
