using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using TasksTeams.BuildingBlocks.Messaging;
using TasksTeams.BuildingBlocks.Problems;
using TasksTeams.Identity.Contracts;
using TasksTeams.SharedKernel;
using TasksTeams.Tasks.Data;
using TasksTeams.Teams.Contracts;

namespace TasksTeams.Tasks.Endpoints;

// DELETE /v1/comments/{commentId}: the author may delete their own comment; otherwise a team lead or an admin is needed.
internal sealed class DeleteCommentEndpoint(TasksDbContext db, ICurrentUser user, TaskAccess access) : Endpoint<CommentIdRequest>
{
    public override void Configure()
    {
        Delete("/v1/comments/{commentId}");
        Policies(AccessPolicies.Write);
    }

    public override async Task HandleAsync(CommentIdRequest req, CancellationToken ct)
    {
        var comment = await db.Comments
            .Include(c => c.TaskItem!)
            .ThenInclude(t => t.Project)
            .SingleOrDefaultAsync(c => c.Id == req.CommentId, ct) ?? throw ProblemException.NotFound("Comment");
        var teamId = comment.TaskItem!.Project!.TeamId;
        await access.RequireTeamAsync(teamId, comment.AuthorId == user.Id ? TeamLevel.Member : TeamLevel.Lead, ct, "Comment");
        db.Comments.Remove(comment);
        db.Publish(EntityChanged.Create("comment", comment.Id, AuditActions.Delete, user.Id, new { taskId = comment.TaskId }));
        await db.SaveChangesAsync(ct);
        await Send.NoContentAsync(ct);
    }
}
