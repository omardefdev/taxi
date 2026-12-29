using Microsoft.EntityFrameworkCore;
using Npgsql;
using Taxi.Modules.Messaging.Application.Notifications;
using Taxi.Modules.Messaging.Domain;
using Taxi.Shared.Errors;

namespace Taxi.Modules.Messaging.Infrastructure;

/// <summary>Keeps the texts of staff in <c>messaging.notification_texts</c>.</summary>
internal sealed class NotificationTextStore(MessagingDbContext context) : INotificationTextStore
{
    public Task<NotificationText?> FindAsync(string kind, CancellationToken cancellationToken) =>
        context.NotificationTexts.AsNoTracking().SingleOrDefaultAsync(text => text.Kind == kind, cancellationToken);

    public async Task<IReadOnlyList<NotificationText>> ListAsync(CancellationToken cancellationToken) =>
        await context.NotificationTexts.AsNoTracking().ToListAsync(cancellationToken);

    public async Task SaveAsync(NotificationText text, CancellationToken cancellationToken)
    {
        if (text.RowVersion == 0)
        {
            context.NotificationTexts.Add(text);
        }
        else
        {
            context.NotificationTexts.Update(text);
        }

        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException failure) when (
            failure.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Two people changed the text of this kind for the first time, and the other one was faster.
            throw new AppException(CommonErrors.VersionConflict, cause: failure);
        }
    }
}
