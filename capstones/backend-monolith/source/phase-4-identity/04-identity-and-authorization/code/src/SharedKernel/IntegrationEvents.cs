namespace TasksTeams.SharedKernel;

// Marker for a message that leaves a module. Events are plain records with ids and facts, never entities.
public interface IIntegrationEvent
{
}

// The stable name of an event on the wire and in the outbox table, for example "tasks.task-assigned.v1".
// The name, not the C# type name, is the contract: a type may be renamed, a name may not.
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class IntegrationEventAttribute(string name) : Attribute
{
    public string Name { get; } = name;
}
