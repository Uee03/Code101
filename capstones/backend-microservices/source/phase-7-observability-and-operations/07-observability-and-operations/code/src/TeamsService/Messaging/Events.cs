namespace Code101.TeamsService.Messaging;

// What teams-service tells the rest of the system. The records are the payload of the event of the same name (TDD section 6.1).
// Chapter 2 only records them in the outbox table; chapter 5 publishes them.
public sealed record TeamCreated(Guid TeamId, string Name, Guid CreatedBy);

public sealed record MemberUpserted(Guid TeamId, string TeamName, Guid UserId, string Role, Guid AddedBy);

public sealed record MemberRemoved(Guid TeamId, Guid UserId);

// The team deletion saga (chapter 6).
public sealed record TeamDeletionRequested(Guid SagaId, Guid TeamId, Guid RequestedBy);

public sealed record TeamDeleted(Guid SagaId, Guid TeamId, string Name, Guid RequestedBy, IReadOnlyList<Guid> MemberUserIds);

public sealed record TeamDeletionCancelled(Guid SagaId, Guid TeamId, string Name, Guid RequestedBy, string Reason);
