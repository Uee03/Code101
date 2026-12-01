using Code101.Kit;

namespace Code101.TasksService.Data;

// Plain classes that mirror the tables in db/tasks.sql. The database owns the schema; EF Core only maps to it.

public sealed class Project : ICreated
{
    public Guid Id { get; set; }
    public Guid TeamId { get; set; }
    public string Key { get; set; } = "";
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public bool Archived { get; set; }
    public Guid CreatedBy { get; set; }

    // Set while a team deletion saga holds the project (chapter 6): it is invisible to every read from then on.
    public DateTimeOffset? HeldAt { get; set; }
    public int Version { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

// Named TaskItem so it never clashes with System.Threading.Tasks.Task.
public sealed class TaskItem : ICreated
{
    public Guid Id { get; set; }
    public Guid ProjectId { get; set; }
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public string Status { get; set; } = "todo";
    public string Priority { get; set; } = "medium";
    public Guid? AssigneeId { get; set; }
    public DateOnly? DueDate { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public Guid CreatedBy { get; set; }
    public int Version { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

public sealed class Comment : ICreated
{
    public Guid Id { get; set; }
    public Guid TaskId { get; set; }
    public Guid AuthorId { get; set; }
    public string Body { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public UserRef? Author { get; set; }
}

// Copies of facts owned by teams-service. They are written by events and by the guarded read-through, never by a client request.
public sealed class TeamRef
{
    public Guid TeamId { get; set; }
}

public sealed class MemberRef
{
    public Guid TeamId { get; set; }
    public Guid UserId { get; set; }
    public string Role { get; set; } = "member";
}

public sealed class UserRef
{
    public Guid Id { get; set; }
    public string Username { get; set; } = "";
    public string DisplayName { get; set; } = "";
}
