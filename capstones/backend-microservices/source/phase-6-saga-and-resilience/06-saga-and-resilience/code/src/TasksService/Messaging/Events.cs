namespace Code101.TasksService.Messaging;

// What tasks-service tells the rest of the system. The records are the payload of the event of the same name (TDD section 6.1).
// Chapter 3 only records them in the outbox table; chapter 5 publishes them.
public sealed record TaskAssigned(Guid TaskId, Guid ProjectId, Guid TeamId, string Title, Guid AssigneeId, Guid AssignedBy);

public sealed record TaskCompleted(Guid TaskId, Guid ProjectId, Guid TeamId, string Title, Guid CompletedBy, Guid CreatedBy);

// The answer in the team deletion saga: "I hold this team's projects; there are this many" (chapter 6).
public sealed record TeamContentHeld(Guid SagaId, Guid TeamId, int ProjectCount, int TaskCount);
