namespace Code101.TeamsService.Messaging;

// What teams-service tells the rest of the system. The records are the payload of the event of the same name (TDD section 6.1).
// Chapter 2 only records them in the outbox table; chapter 5 publishes them.
public sealed record TeamCreated(Guid TeamId, string Name, Guid CreatedBy);

public sealed record MemberUpserted(Guid TeamId, string TeamName, Guid UserId, string Role, Guid AddedBy);

public sealed record MemberRemoved(Guid TeamId, Guid UserId);
