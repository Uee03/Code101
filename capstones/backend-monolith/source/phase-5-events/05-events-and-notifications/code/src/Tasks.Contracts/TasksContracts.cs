using TasksTeams.SharedKernel;

namespace TasksTeams.Tasks.Contracts;

[IntegrationEvent("tasks.task-assigned.v1")]
public sealed record TaskAssigned(
    Guid TaskId,
    string Title,
    Guid ProjectId,
    Guid TeamId,
    Guid AssigneeId,
    Guid? PreviousAssigneeId,
    Guid ActorId) : IIntegrationEvent;

[IntegrationEvent("tasks.task-completed.v1")]
public sealed record TaskCompleted(
    Guid TaskId,
    string Title,
    Guid ProjectId,
    Guid TeamId,
    Guid CompletedBy,
    Guid CreatedBy,
    Guid? AssigneeId) : IIntegrationEvent;
