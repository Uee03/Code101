using Code101.Kit;
using Code101.NotificationsService.Data;
using Microsoft.EntityFrameworkCore;

namespace Code101.NotificationsService.Endpoints;

public sealed record ListNotificationsQuery(bool? Unread, int? Limit, string? Cursor);

// An additive part of the API (new paths inside /v1 are allowed by the contract's versioning rules): the caller's own notifications.
// There is no way to read someone else's: the user id always comes from the token, never from the request.
public static class NotificationEndpoints
{
    public static IEndpointRouteBuilder MapNotifications(this IEndpointRouteBuilder app)
    {
        var notifications = app.MapGroup("/v1/notifications");
        notifications.MapGet("", ListAsync).RequireAuthorization(AccessPolicies.Read);
        notifications.MapPost("/{notificationId}/read", ReadAsync).RequireAuthorization(AccessPolicies.Write);
        return app;
    }

    // GET /v1/notifications?unread=true: newest first, paged by cursor like every list.
    private static async Task<IResult> ListAsync([AsParameters] ListNotificationsQuery q, NotificationsDbContext db,
        CurrentUser user, CancellationToken ct)
    {
        var limit = Paging.CheckLimit(q.Limit);
        var query = db.Notifications.AsNoTracking().Where(n => n.UserId == user.Id);
        if (q.Unread == true)
        {
            query = query.Where(n => n.ReadAt == null);
        }
        var ordered = query.AfterCreatedCursor(q.Cursor, descending: true).OrderByCreated(descending: true);
        var page = await Paging.ToPageAsync(
            ordered.Select(n => new NotificationDto(n.Id, n.Kind, n.Title, n.Body, n.CreatedAt, n.ReadAt)), limit,
            n => Paging.CreatedCursor(n.CreatedAt, n.Id), ct);
        return Results.Ok(page);
    }

    // POST /v1/notifications/{id}/read: idempotent (a second call keeps the first read time). Someone else's notification is a 404.
    private static async Task<IResult> ReadAsync(Guid notificationId, NotificationsDbContext db, CurrentUser user, CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;
        var changed = await db.Notifications
            .Where(n => n.Id == notificationId && n.UserId == user.Id && n.ReadAt == null)
            .ExecuteUpdateAsync(set => set.SetProperty(n => n.ReadAt, now), ct);
        if (changed == 0 && !await db.Notifications.AnyAsync(n => n.Id == notificationId && n.UserId == user.Id, ct))
        {
            throw ProblemException.NotFound("Notification");
        }
        var dto = await db.Notifications.AsNoTracking()
            .Where(n => n.Id == notificationId)
            .Select(n => new NotificationDto(n.Id, n.Kind, n.Title, n.Body, n.CreatedAt, n.ReadAt))
            .SingleAsync(ct);
        return Results.Ok(dto);
    }
}
