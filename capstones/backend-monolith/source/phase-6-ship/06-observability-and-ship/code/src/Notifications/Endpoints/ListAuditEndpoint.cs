using System.Text.Json;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using TasksTeams.BuildingBlocks.Http;
using TasksTeams.BuildingBlocks.Messaging;
using TasksTeams.BuildingBlocks.Problems;
using TasksTeams.Identity.Contracts;
using TasksTeams.Notifications.Data;

namespace TasksTeams.Notifications.Endpoints;

internal sealed record AuditEntryDto(
    long Id,
    DateTimeOffset OccurredAt,
    Guid? ActorId,
    string Action,
    string EntityType,
    Guid EntityId,
    JsonElement Details);

internal sealed class ListAuditRequest
{
    public string? EntityType { get; set; }
    public Guid? EntityId { get; set; }
    public Guid? ActorId { get; set; }
    public DateTimeOffset? From { get; set; }
    public DateTimeOffset? To { get; set; }
    public int? Limit { get; set; }
    public string? Cursor { get; set; }
}

// GET /v1/audit-log (admin): newest first. The rows were written by EntityChangedHandler from events of the other modules.
// Delivery is eventual, so before reading we deliver what is pending (read your writes). In a separate service this call
// disappears and the log is simply a little behind: that is the price of the boundary, and clients should expect it.
internal sealed class ListAuditEndpoint(NotificationsDbContext db, IOutboxDrain drain) : Endpoint<ListAuditRequest, Paged<AuditEntryDto>>
{
    private static readonly string[] EntityTypes = ["team", "member", "project", "task", "comment"];

    public override void Configure()
    {
        Get("/v1/audit-log");
        Policies(AccessPolicies.AdminOnly);
    }

    public override async Task HandleAsync(ListAuditRequest req, CancellationToken ct)
    {
        var limit = Paging.CheckLimit(req.Limit);
        if (req.EntityType is not null && !EntityTypes.Contains(req.EntityType))
        {
            throw ProblemException.BadRequest("entityType is not one of the allowed values.");
        }
        await drain.DrainAsync(ct);
        var query = db.AuditLog.AsNoTracking().AsQueryable();
        if (req.EntityType is not null)
        {
            query = query.Where(a => a.EntityType == req.EntityType);
        }
        if (req.EntityId is { } entityId)
        {
            query = query.Where(a => a.EntityId == entityId);
        }
        if (req.ActorId is { } actorId)
        {
            query = query.Where(a => a.ActorId == actorId);
        }
        if (req.From is { } from)
        {
            query = query.Where(a => a.OccurredAt >= from);
        }
        if (req.To is { } to)
        {
            query = query.Where(a => a.OccurredAt < to);
        }
        if (req.Cursor is not null)
        {
            if (!long.TryParse(Paging.Decode(req.Cursor).Id, out var before))
            {
                throw ProblemException.BadRequest("The cursor is not valid.");
            }
            query = query.Where(a => a.Id < before);
        }
        var page = await Paging.ToPageAsync(query.OrderByDescending(a => a.Id), limit, a => Paging.Encode(null, a.Id.ToString()),
            a => new AuditEntryDto(a.Id, a.OccurredAt, a.ActorId, a.Action, a.EntityType, a.EntityId,
                JsonDocument.Parse(a.Details).RootElement.Clone()), ct);
        await Send.OkAsync(page, ct);
    }
}
