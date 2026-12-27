using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Taxi.Shared.Errors;
using Taxi.Shared.Requests;
using Taxi.Shared.Settings;

namespace Taxi.Persistence.Requests;

/// <summary>Keeps the answers beside the change, through the context of the module that makes it.</summary>
internal sealed class KeptAnswers(IServiceProvider scope, IEnumerable<ModuleContext> contexts, TimeProvider clock) : IKeptAnswers
{
    /// <inheritdoc />
    public Task<KeptAnswer?> FindAsync(RepeatableRequest request, CancellationToken cancellationToken) =>
        FindAsync(ContextOf(request.Module), request, cancellationToken);

    /// <inheritdoc />
    public async Task<KeptAnswer> OnceAsync(
        RepeatableRequest request, Func<Task<KeptAnswer>> change, CancellationToken cancellationToken)
    {
        var context = ContextOf(request.Module);
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        // Two requests with one key wait for each other. The lock ends with the transaction.
        var turn = $"{context.Schema}.{KeptAnswerTables.Table} {request.AccountId} {request.Path} {request.Key}";
        await context.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock(hashtextextended({turn}, 0))", cancellationToken);
        if (await FindAsync(context, request, cancellationToken) is { } first)
        {
            return first;
        }

        var answer = await change();
        context.Set<StoredAnswer>().Add(new()
        {
            AccountId = request.AccountId,
            Path = request.Path,
            Key = request.Key,
            BodyHash = [.. request.BodyHash],
            Status = answer.Status,
            Body = answer.Body,
            CreatedAt = clock.GetUtcNow(),
        });
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return answer;
    }

    private static async Task<KeptAnswer?> FindAsync(
        ModuleDbContext context, RepeatableRequest request, CancellationToken cancellationToken)
    {
        var stored = await context.Set<StoredAnswer>().AsNoTracking().SingleOrDefaultAsync(
            answer => answer.AccountId == request.AccountId && answer.Path == request.Path && answer.Key == request.Key, cancellationToken);
        return stored is null ? null
            : stored.BodyHash.SequenceEqual(request.BodyHash) ? new(stored.Status, stored.Body)
            : throw new AppException(CommonErrors.IdempotencyKeyReused);
    }

    /// <summary>The scope has one context per module, so this is the one that the change uses.</summary>
    private ModuleDbContext ContextOf(string module) =>
        (ModuleDbContext)scope.GetRequiredService(contexts.Single(context => context.Module == module).ContextType);
}

/// <summary>Deletes the answers whose hours are over. Several servers may do it at one moment.</summary>
internal sealed class KeptAnswerRemoval(
    IServiceProvider scope, IEnumerable<ModuleContext> contexts, ISettings settings, TimeProvider clock)
{
    /// <summary>One round over every module that keeps answers.</summary>
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var until = clock.GetUtcNow() - TimeSpan.FromHours(await settings.GetAsync(RequestSettings.IdempotencyHours, cancellationToken));
        foreach (var registered in contexts)
        {
            var context = (ModuleDbContext)scope.GetRequiredService(registered.ContextType);
            if (context.HasKeptAnswers())
            {
                await context.Set<StoredAnswer>().Where(answer => answer.CreatedAt <= until).ExecuteDeleteAsync(cancellationToken);
            }
        }
    }
}
