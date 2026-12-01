using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using TasksTeams.BuildingBlocks.Http;
using TasksTeams.BuildingBlocks.Messaging;
using TasksTeams.BuildingBlocks.Problems;
using TasksTeams.Identity.Contracts;
using TasksTeams.SharedKernel;
using TasksTeams.Tasks.Data;
using TasksTeams.Teams.Contracts;

namespace TasksTeams.Tasks.Endpoints;

internal sealed class DeleteTaskRequest
{
    public Guid TaskId { get; set; }

    [FromHeader("If-Match", IsRequired = false)]
    public string? IfMatch { get; set; }
}

// DELETE /v1/tasks/{taskId} (lead or admin): If-Match is optional here; when sent, the version must match.
internal sealed class DeleteTaskEndpoint(TasksDbContext db, ICurrentUser user, TaskAccess access) : Endpoint<DeleteTaskRequest>
{
    public override void Configure()
    {
        Delete("/v1/tasks/{taskId}");
        Policies(AccessPolicies.Write);
    }

    public override async Task HandleAsync(DeleteTaskRequest req, CancellationToken ct)
    {
        await access.RequireTaskAsync(req.TaskId, TeamLevel.Lead, ct);
        int? expected = req.IfMatch is null ? null : ETags.RequireIfMatch(req.IfMatch);
        var task = await db.Tasks.SingleOrDefaultAsync(t => t.Id == req.TaskId, ct) ?? throw ProblemException.NotFound("Task");
        if (expected is { } version)
        {
            ETags.EnsureCurrent(task.Version, version, "task");
        }
        db.Tasks.Remove(task);
        db.Publish(EntityChanged.Create("task", task.Id, AuditActions.Delete, user.Id,
            new { title = task.Title, projectId = task.ProjectId }));
        await db.SaveChangesAsync(ct);
        await Send.NoContentAsync(ct);
    }
}
