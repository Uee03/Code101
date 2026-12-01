using FastEndpoints;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using TasksTeams.BuildingBlocks.Http;
using TasksTeams.BuildingBlocks.Messaging;
using TasksTeams.BuildingBlocks.Problems;
using TasksTeams.Identity.Contracts;
using TasksTeams.Tasks.Data;
using TasksTeams.Teams.Contracts;

namespace TasksTeams.Tasks.Endpoints;

internal sealed class ReassignTaskRequest
{
    public Guid TaskId { get; set; }

    [FromHeader("If-Match", IsRequired = false)]
    public string? IfMatch { get; set; }

    // Optional<T> so that a missing assigneeId (an error) differs from an explicit null (unassign).
    public Optional<Guid?> AssigneeId { get; set; }
}

internal sealed class ReassignTaskValidator : Validator<ReassignTaskRequest>
{
    public ReassignTaskValidator()
    {
        RuleFor(x => x.AssigneeId.IsSet).Equal(true).OverridePropertyName("AssigneeId")
            .WithMessage("is required; send null to unassign");
    }
}

// POST /v1/tasks/{taskId}/reassign (lead or admin). The platform did this in the stored function reassign_task, whose join to
// the team members is the reason it cannot live in this module's SQL: the members belong to the Teams module.
internal sealed class ReassignTaskEndpoint(TasksDbContext db, ICurrentUser user, TaskAccess access)
    : Endpoint<ReassignTaskRequest, TaskDto>
{
    public override void Configure()
    {
        Post("/v1/tasks/{taskId}/reassign");
        Policies(AccessPolicies.Write);
    }

    public override async Task HandleAsync(ReassignTaskRequest req, CancellationToken ct)
    {
        var teamId = await access.RequireTaskAsync(req.TaskId, TeamLevel.Lead, ct);
        var expected = ETags.RequireIfMatch(req.IfMatch);
        var task = await db.Tasks.SingleAsync(t => t.Id == req.TaskId, ct);
        ETags.EnsureCurrent(task.Version, expected, "task");
        if (task.Status is "done" or "cancelled")
        {
            throw ProblemException.Conflict($"A {task.Status} task cannot be reassigned.");
        }
        await access.EnsureAssigneeAsync(teamId, req.AssigneeId.Value, ct);
        var previousAssignee = task.AssigneeId;
        task.AssigneeId = req.AssigneeId.Value;
        if (db.HasChanges(task))
        {
            TaskEvents.PublishChanged(db, task, teamId, user.Id, task.Status, previousAssignee,
                new Dictionary<string, object?> { ["assigneeId"] = task.AssigneeId });
        }
        await db.SaveChangesAsync(ct);
        var result = await db.Tasks.AsNoTracking().Where(t => t.Id == req.TaskId).Select(TaskProjections.ToTask).SingleAsync(ct);
        ETags.Set(HttpContext, result.Version);
        await Send.OkAsync(result, ct);
    }
}
