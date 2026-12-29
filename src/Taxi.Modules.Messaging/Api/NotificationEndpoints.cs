using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Taxi.Modules.Messaging.Application.Notifications;
using Taxi.Modules.Messaging.Domain;
using Taxi.Shared.Api;
using Taxi.Shared.Requests;

namespace Taxi.Modules.Messaging.Api;

/// <summary>One notification of the caller. It is no record, because its text says what a person does.</summary>
internal sealed class NotificationAnswer
{
    public required Guid Id { get; init; }

    /// <summary>What it is about, for example `ntf.driver_arrived_rider`. An app shows the text of a kind that it does not know.</summary>
    public required string Kind { get; init; }

    /// <summary>In the language of the request.</summary>
    public required string Text { get; init; }

    /// <summary>The trip that a tap opens, or null.</summary>
    public required Guid? TripId { get; init; }

    /// <summary>When it happened.</summary>
    public required DateTimeOffset OccurredAt { get; init; }

    /// <summary>Whether the person has seen it in his list.</summary>
    public required bool IsRead { get; init; }

    public static NotificationAnswer Of(Notification notification, Language language) => new()
    {
        Id = notification.Id,
        Kind = notification.Kind,
        Text = notification.Text.In(language),
        TripId = notification.TripId,
        OccurredAt = notification.OccurredAt,
        IsRead = notification.ReadAt is not null,
    };
}

/// <summary>A part of the list, the newest first.</summary>
internal sealed class NotificationListAnswer
{
    public required IReadOnlyList<NotificationAnswer> Items { get; init; }

    /// <summary>Brings the next part. Null at the end of the list.</summary>
    public required string? NextCursor { get; init; }

    /// <summary>The unread ones of the whole list.</summary>
    public required int UnreadCount { get; init; }
}

/// <summary>Up to which notification the person has read.</summary>
internal sealed record ReadNotificationsBody
{
    /// <summary>The newest one that the app showed. One that came after it stays unread.</summary>
    public required Guid UpTo { get; init; }
}

/// <summary>What is left after a reading.</summary>
internal sealed record UnreadAnswer(int UnreadCount);

/// <summary>The notification lists of a rider and of a driver (F-12.1). No other account knows the paths.</summary>
internal static class NotificationEndpoints
{
    public static void MapNotifications(this IEndpointRouteBuilder endpoints)
    {
        MapList(endpoints.MapApi().MapGroup(ApiRoutes.Rider), "Rider", "rider");
        MapList(endpoints.MapApi().MapGroup(ApiRoutes.Driver), "Driver", "driver");
    }

    private static void MapList(RouteGroupBuilder group, string name, string person)
    {
        group.MapGet("/notifications", async (
                int? limit, string? cursor, IRequestContext request, NotificationLists lists, CancellationToken cancellationToken) =>
            {
                var (page, unread) = await lists.ReadAsync(
                    Person.Of(request.RequireCaller()), CursorRequest.Read(limit, cursor), cancellationToken);
                return TypedResults.Ok(new NotificationListAnswer
                {
                    Items = [.. page.Items.Select(notification => NotificationAnswer.Of(notification, request.Language))],
                    NextCursor = page.NextCursor,
                    UnreadCount = unread,
                });
            })
            .WithName($"List{name}Notifications")
            .WithSummary($"The notifications of the {person}, the newest first. What is read here counts as received, so it gets no push any more.");
        group.MapPost("/notifications/read", async (
                ReadNotificationsBody body, IRequestContext request, NotificationLists lists, CancellationToken cancellationToken) =>
                TypedResults.Ok(new UnreadAnswer(await lists.ReadUpToAsync(
                    Person.Of(request.RequireCaller()), body.UpTo, cancellationToken))))
            .WithName($"Read{name}Notifications")
            .WithSummary($"The {person} has read every notification up to this one.");
    }
}
