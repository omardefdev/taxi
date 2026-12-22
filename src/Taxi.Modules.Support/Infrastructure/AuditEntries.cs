using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Taxi.Modules.Support.Application;
using Taxi.Modules.Support.Domain;
using Taxi.Shared.Audit;
using Taxi.Shared.Json;

namespace Taxi.Modules.Support.Infrastructure;

/// <summary>Writes and reads <c>support.audit_entries</c>. There is no way to change an entry.</summary>
internal sealed class AuditEntries(SupportDbContext context) : IAuditEntries, IAuditReceiver
{
    public Task ReceiveAsync(Guid id, DateTimeOffset occurredAt, AuditRecorded recorded, CancellationToken cancellationToken)
    {
        context.AuditEntries.Add(new()
        {
            Id = id,
            OccurredAt = occurredAt,
            ActorId = recorded.ActorId,
            ActorName = recorded.ActorName,
            Action = recorded.Action,
            SubjectKind = recorded.SubjectKind,
            SubjectId = recorded.SubjectId,
            Changes = JsonSerializer.Serialize(recorded.Changes, JsonRules.Options),
            NetworkAddress = recorded.NetworkAddress,
            TraceId = recorded.TraceId,
        });
        return Task.CompletedTask;
    }

    public async Task<AuditPage> FindAsync(AuditFilter filter, CancellationToken cancellationToken)
    {
        var found = Filter(context.AuditEntries.AsNoTracking(), filter);
        var total = await found.LongCountAsync(cancellationToken);
        var page = await found
            .OrderByDescending(entry => entry.OccurredAt).ThenByDescending(entry => entry.Id)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .ToListAsync(cancellationToken);
        return new([.. page.Select(View)], total);
    }

    private static IQueryable<AuditEntry> Filter(IQueryable<AuditEntry> entries, AuditFilter filter)
    {
        if (filter.ActorId is { } actor)
        {
            entries = entries.Where(entry => entry.ActorId == actor);
        }

        if (filter.Action is { } action)
        {
            entries = entries.Where(entry => entry.Action == action);
        }

        if (filter.SubjectKind is { } kind)
        {
            entries = entries.Where(entry => entry.SubjectKind == kind);
        }

        if (filter.SubjectId is { } subject)
        {
            entries = entries.Where(entry => entry.SubjectId == subject);
        }

        if (filter.From is { } from)
        {
            entries = entries.Where(entry => entry.OccurredAt >= from);
        }

        return filter.Until is { } until ? entries.Where(entry => entry.OccurredAt < until) : entries;
    }

    private static AuditEntryView View(AuditEntry entry) => new()
    {
        Id = entry.Id,
        OccurredAt = entry.OccurredAt,
        ActorId = entry.ActorId,
        ActorName = entry.ActorName,
        Action = entry.Action,
        SubjectKind = entry.SubjectKind,
        SubjectId = entry.SubjectId,
        Changes = JsonSerializer.Deserialize<List<AuditChange>>(entry.Changes, JsonRules.Options)!,
        NetworkAddress = entry.NetworkAddress,
        TraceId = entry.TraceId,
    };
}
