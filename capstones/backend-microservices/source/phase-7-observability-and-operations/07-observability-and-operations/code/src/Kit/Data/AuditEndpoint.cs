using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace Code101.Kit;

public sealed record AuditQuery(string? EntityType, Guid? EntityId, Guid? ActorId, DateTimeOffset? From, DateTimeOffset? To, int? Limit, string? Cursor);

public sealed record AuditEntryDto(long Id, DateTimeOffset OccurredAt, Guid? ActorId, string Action, string EntityType, Guid EntityId, JsonElement Details);

public static class AuditEndpoint
{
    private static readonly string[] AllEntityTypes = ["team", "member", "project", "task", "comment"];

    // GET /v1/audit-log (admin): newest first. The triggers wrote these rows; the API never writes them.
    // Each service answers for the rows in its own database; the gateway sends the request to the owner of the entityType.
    public static IEndpointRouteBuilder MapKitAudit<TDb>(this IEndpointRouteBuilder app) where TDb : ServiceDbContext
    {
        app.MapGet("/v1/audit-log", async ([AsParameters] AuditQuery q, TDb db, CancellationToken ct) =>
        {
            var limit = Paging.CheckLimit(q.Limit);
            if (q.EntityType is not null && !AllEntityTypes.Contains(q.EntityType))
            {
                throw ProblemException.BadRequest("entityType is not one of the allowed values.");
            }
            var query = db.AuditLog.AsNoTracking().AsQueryable();
            if (q.EntityType is not null)
            {
                query = query.Where(a => a.EntityType == q.EntityType);
            }
            if (q.EntityId is { } entityId)
            {
                query = query.Where(a => a.EntityId == entityId);
            }
            if (q.ActorId is { } actorId)
            {
                query = query.Where(a => a.ActorId == actorId);
            }
            if (q.From is { } from)
            {
                query = query.Where(a => a.OccurredAt >= from);
            }
            if (q.To is { } to)
            {
                query = query.Where(a => a.OccurredAt < to);
            }
            if (q.Cursor is not null)
            {
                if (!long.TryParse(Paging.Decode(q.Cursor).Id, out var before))
                {
                    throw ProblemException.BadRequest("The cursor is not valid.");
                }
                query = query.Where(a => a.Id < before);
            }
            var page = await Paging.ToPageAsync(query.OrderByDescending(a => a.Id), limit,
                a => Paging.Encode(null, a.Id.ToString()),
                a => new AuditEntryDto(a.Id, a.OccurredAt, a.ActorId, a.Action, a.EntityType, a.EntityId,
                    JsonDocument.Parse(a.Details).RootElement.Clone()), ct);
            return Results.Ok(page);
        }).RequireAuthorization(AccessPolicies.AdminOnly);
        return app;
    }
}
