using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using TasksTeams.BuildingBlocks.Http;
using TasksTeams.BuildingBlocks.Problems;
using TasksTeams.Identity.Contracts;
using TasksTeams.Tasks.Data;
using TasksTeams.Teams.Contracts;

namespace TasksTeams.Tasks.Endpoints;

internal sealed class CompleteTaskRequest
{
    public Guid TaskId { get; set; }

    [FromHeader("If-Match", IsRequired = false)]
    public string? IfMatch { get; set; }
}

// POST /v1/tasks/{taskId}/complete (any member). The platform did this in the stored function complete_task: check the version,
// refuse a cancelled task, do nothing for a task that is already done. Here the module does it, with the same answers.
internal sealed class CompleteTaskEndpoint(TasksDbContext db, ICurrentUser user, TaskAccess access)
    : Endpoint<CompleteTaskRequest, TaskDto>
{
    public override void Configure()
    {
        Post("/v1/tasks/{taskId}/complete");
        Policies(AccessPolicies.Write);
    }

    public override async Task HandleAsync(CompleteTaskRequest req, CancellationToken ct)
    {
        var teamId = await access.RequireTaskAsync(req.TaskId, TeamLevel.Member, ct);
        var expected = ETags.RequireIfMatch(req.IfMatch);
        var task = await db.Tasks.SingleAsync(t => t.Id == req.TaskId, ct);
        ETags.EnsureCurrent(task.Version, expected, "task");
        if (task.Status == "cancelled")
        {
            throw ProblemException.Conflict("A cancelled task cannot be completed.");
        }
        if (task.Status != "done")
        {
            var previousStatus = task.Status;
            task.Status = "done";
            TaskEvents.PublishChanged(db, task, teamId, user.Id, previousStatus, task.AssigneeId,
                new Dictionary<string, object?> { ["status"] = "done" });
            await db.SaveChangesAsync(ct);
        }
        var result = await db.Tasks.AsNoTracking().Where(t => t.Id == req.TaskId).Select(TaskProjections.ToTask).SingleAsync(ct);
        ETags.Set(HttpContext, result.Version);
        await Send.OkAsync(result, ct);
    }
}
