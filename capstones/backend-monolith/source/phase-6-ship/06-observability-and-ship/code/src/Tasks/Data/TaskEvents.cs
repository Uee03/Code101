using TasksTeams.BuildingBlocks.Messaging;
using TasksTeams.SharedKernel;
using TasksTeams.Tasks.Contracts;

namespace TasksTeams.Tasks.Data;

// The one place that decides which events a task change produces: the audit event always, and the domain events
// TaskAssigned and TaskCompleted when the assignee or the status really changed. Call it before SaveChangesAsync.
internal static class TaskEvents
{
    public static void PublishCreated(TasksDbContext db, TaskItem task, Guid teamId, Guid actorId)
    {
        db.Publish(EntityChanged.Create("task", task.Id, AuditActions.Create, actorId,
            new { title = task.Title, projectId = task.ProjectId }));
        if (task.AssigneeId is { } assignee)
        {
            db.Publish(new TaskAssigned(task.Id, task.Title, task.ProjectId, teamId, assignee, null, actorId));
        }
    }

    public static void PublishChanged(TasksDbContext db, TaskItem task, Guid teamId, Guid actorId, string previousStatus,
        Guid? previousAssignee, IDictionary<string, object?> changes)
    {
        db.Publish(EntityChanged.Create("task", task.Id, AuditActions.Update, actorId, changes));
        if (task.AssigneeId is { } assignee && task.AssigneeId != previousAssignee)
        {
            db.Publish(new TaskAssigned(task.Id, task.Title, task.ProjectId, teamId, assignee, previousAssignee, actorId));
        }
        if (task.Status == "done" && previousStatus != "done")
        {
            db.Publish(new TaskCompleted(task.Id, task.Title, task.ProjectId, teamId, actorId, task.CreatedBy, task.AssigneeId));
        }
    }
}
