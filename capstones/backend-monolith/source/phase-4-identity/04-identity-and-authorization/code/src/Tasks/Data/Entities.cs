using TasksTeams.BuildingBlocks.Data;

namespace TasksTeams.Tasks.Data;

// Plain classes that mirror the tables of the schema "tasks" (V001_init.sql). Nobody outside this module can see them.

internal sealed class Project : ICreated
{
    public Guid Id { get; set; }
    public Guid TeamId { get; set; }
    public string Key { get; set; } = "";
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public bool Archived { get; set; }
    public Guid CreatedBy { get; set; }
    public int Version { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
}

// Named TaskItem so it never clashes with System.Threading.Tasks.Task.
internal sealed class TaskItem : ICreated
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
    public Project? Project { get; set; }
}

internal sealed class Comment : ICreated
{
    public Guid Id { get; set; }
    public Guid TaskId { get; set; }
    public Guid AuthorId { get; set; }
    public string Body { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public TaskItem? TaskItem { get; set; }
}
