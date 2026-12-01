namespace TasksTeams.BuildingBlocks.Data;

// What keyset paging needs from an entity: a creation time and a unique id to break ties.
public interface ICreated
{
    Guid Id { get; }
    DateTimeOffset CreatedAt { get; }
}
