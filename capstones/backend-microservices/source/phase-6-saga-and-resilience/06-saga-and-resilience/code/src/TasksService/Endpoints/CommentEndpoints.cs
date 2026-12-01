using Code101.Kit;
using Code101.TasksService.Access;
using Code101.TasksService.Data;
using Microsoft.EntityFrameworkCore;

namespace Code101.TasksService.Endpoints;

public sealed record ListCommentsQuery(int? Limit, string? Cursor);

public sealed class CreateCommentRequest
{
    public string Body { get; set; } = "";
}

public static class CommentEndpoints
{
    public static IEndpointRouteBuilder MapComments(this IEndpointRouteBuilder app)
    {
        var onTask = app.MapGroup("/v1/tasks/{taskId}/comments");
        onTask.MapGet("", ListAsync).RequireAuthorization(AccessPolicies.Read);
        onTask.MapPost("", CreateAsync).RequireAuthorization(AccessPolicies.Write);
        app.MapDelete("/v1/comments/{commentId}", DeleteAsync).RequireAuthorization(AccessPolicies.Write);
        return app;
    }

    // GET /v1/tasks/{taskId}/comments: oldest first, so a conversation reads from the top.
    private static async Task<IResult> ListAsync(Guid taskId, [AsParameters] ListCommentsQuery q, TasksDbContext db,
        TeamAccess access, CancellationToken ct)
    {
        var limit = Paging.CheckLimit(q.Limit);
        await access.RequireTaskAsync(taskId, TeamLevel.Member, ct);
        var ordered = db.Comments.AsNoTracking()
            .Where(c => c.TaskId == taskId)
            .AfterCreatedCursor(q.Cursor, descending: false)
            .OrderByCreated(descending: false);
        var page = await Paging.ToPageAsync(ordered.Select(Projections.ToComment), limit,
            c => Paging.CreatedCursor(c.CreatedAt, c.Id), ct);
        return Results.Ok(page);
    }

    // POST /v1/tasks/{taskId}/comments (any member): the author is always the caller. The author's name comes from the token's claims
    // and is stored in user_refs, because the users table belongs to teams-service.
    private static async Task<IResult> CreateAsync(Guid taskId, HttpContext http, TasksDbContext db, CurrentUser user,
        TeamAccess access, CancellationToken ct)
    {
        var request = await Bodies.ReadAsync<CreateCommentRequest>(http);
        new Validator().Check(request.Body.Trim().Length is >= 1 and <= 2000, "/body", "must be between 1 and 2000 characters")
            .ThrowIfInvalid();
        await access.RequireTaskAsync(taskId, TeamLevel.Member, ct);
        var (comment, replayed) = await Idempotency.RunAsync(db, http, user.Id, http.Key(), request, async () =>
        {
            var username = user.Username.Length <= 100 ? user.Username : user.Username[..100];
            var displayName = user.DisplayName ?? username;
            await db.Database.ExecuteSqlAsync(
                $"""
                 INSERT INTO user_refs (id, username, display_name) VALUES ({user.Id}, {username}, {displayName})
                 ON CONFLICT (id) DO UPDATE SET username = EXCLUDED.username, display_name = EXCLUDED.display_name
                 """, ct);
            var entity = new Comment { TaskId = taskId, AuthorId = user.Id, Body = request.Body.Trim() };
            db.Comments.Add(entity);
            await db.SaveChangesAsync(ct);
            return await db.Comments.AsNoTracking().Where(c => c.Id == entity.Id).Select(Projections.ToComment).SingleAsync(ct);
        }, ct);
        ResponseHeaders.Created(http, $"/v1/comments/{comment.Id}", null, replayed);
        return Results.Json(comment, statusCode: StatusCodes.Status201Created);
    }

    // DELETE /v1/comments/{commentId}: the author may delete their own comment; otherwise a team lead or an admin is needed.
    private static async Task<IResult> DeleteAsync(Guid commentId, TasksDbContext db, CurrentUser user, TeamAccess access, CancellationToken ct)
    {
        var comment = await db.Comments.AsNoTracking()
            .Where(c => c.Id == commentId)
            .Select(c => new { c.AuthorId, c.TaskId })
            .SingleOrDefaultAsync(ct) ?? throw ProblemException.NotFound("Comment");
        await access.RequireTaskAsync(comment.TaskId, comment.AuthorId == user.Id ? TeamLevel.Member : TeamLevel.Lead, ct, "Comment");
        await db.WriteAsync(user.Id, () => db.Comments.Where(c => c.Id == commentId).ExecuteDeleteAsync(ct), ct);
        return Results.NoContent();
    }
}
