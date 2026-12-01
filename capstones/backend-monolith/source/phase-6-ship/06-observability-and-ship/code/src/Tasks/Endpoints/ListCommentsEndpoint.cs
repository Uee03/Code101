using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using TasksTeams.BuildingBlocks.Http;
using TasksTeams.Identity.Contracts;
using TasksTeams.Tasks.Data;
using TasksTeams.Teams.Contracts;

namespace TasksTeams.Tasks.Endpoints;

// GET /v1/tasks/{taskId}/comments: oldest first, so a conversation reads from the top.
// The authors' names come from the Identity contract in one batched call for the whole page.
internal sealed class ListCommentsEndpoint(TasksDbContext db, TaskAccess access, IIdentityApi identity)
    : Endpoint<CommentPageRequest, Paged<CommentDto>>
{
    public override void Configure()
    {
        Get("/v1/tasks/{taskId}/comments");
        Policies(AccessPolicies.Read);
    }

    public override async Task HandleAsync(CommentPageRequest req, CancellationToken ct)
    {
        var limit = Paging.CheckLimit(req.Limit);
        await access.RequireTaskAsync(req.TaskId, TeamLevel.Member, ct);
        var ordered = db.Comments.AsNoTracking()
            .Where(c => c.TaskId == req.TaskId)
            .AfterCreatedCursor(req.Cursor, descending: false)
            .OrderByCreated(descending: false);
        var rows = await Paging.ToPageAsync(ordered.Select(TaskProjections.ToCommentRow), limit,
            c => Paging.CreatedCursor(c.CreatedAt, c.Id), ct);
        var authors = await identity.GetUsersAsync(rows.Items.Select(c => c.AuthorId), ct);
        var items = rows.Items
            .Select(c => new CommentDto(c.Id, c.TaskId,
                authors.GetValueOrDefault(c.AuthorId) ?? new UserSummary(c.AuthorId, "unknown", "Unknown user"), c.Body, c.CreatedAt))
            .ToList();
        await Send.OkAsync(new Paged<CommentDto>(items, rows.Page), ct);
    }
}
