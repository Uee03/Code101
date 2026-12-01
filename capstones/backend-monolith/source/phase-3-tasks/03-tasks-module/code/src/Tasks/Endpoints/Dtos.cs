using System.Linq.Expressions;
using TasksTeams.Identity.Contracts;
using TasksTeams.Tasks.Data;

namespace TasksTeams.Tasks.Endpoints;

internal sealed record ProjectDto(
    Guid Id,
    Guid TeamId,
    string Key,
    string Name,
    string Description,
    bool Archived,
    int Version,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

internal sealed record TaskDto(
    Guid Id,
    Guid ProjectId,
    string Title,
    string Description,
    string Status,
    string Priority,
    Guid? AssigneeId,
    DateOnly? DueDate,
    DateTimeOffset? CompletedAt,
    Guid CreatedBy,
    int Version,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

internal sealed record CommentDto(Guid Id, Guid TaskId, UserSummary Author, string Body, DateTimeOffset CreatedAt);

// A comment row before the author's name is added from the Identity module.
internal sealed record CommentRow(Guid Id, Guid TaskId, Guid AuthorId, string Body, DateTimeOffset CreatedAt);

// Requests that carry only an id from the route, or the route id plus the paging query parameters.
internal sealed class ProjectIdRequest
{
    public Guid ProjectId { get; set; }
}

internal sealed class TaskIdRequest
{
    public Guid TaskId { get; set; }
}

internal sealed class CommentIdRequest
{
    public Guid CommentId { get; set; }
}

internal sealed class CommentPageRequest
{
    public Guid TaskId { get; set; }
    public int? Limit { get; set; }
    public string? Cursor { get; set; }
}

// The allowed values; they match the CHECK constraints on the tasks table.
internal static class TaskRules
{
    public static readonly string[] Statuses = ["todo", "in_progress", "blocked", "done", "cancelled"];
    public static readonly string[] Priorities = ["low", "medium", "high", "urgent"];

    public static bool IsTitle(string? title) => title is not null && title.Trim().Length is >= 1 and <= 200;

    public static bool IsDescription(string? text) => text is not null && text.Length <= 10000;
}

// Entity to DTO mappings written as expression trees, so EF Core turns them into a SELECT of just those columns.
internal static class TaskProjections
{
    public static readonly Expression<Func<Project, ProjectDto>> ToProject = p =>
        new ProjectDto(p.Id, p.TeamId, p.Key, p.Name, p.Description, p.Archived, p.Version, p.CreatedAt, p.UpdatedAt);

    public static readonly Expression<Func<TaskItem, TaskDto>> ToTask = t =>
        new TaskDto(t.Id, t.ProjectId, t.Title, t.Description, t.Status, t.Priority, t.AssigneeId, t.DueDate,
            t.CompletedAt, t.CreatedBy, t.Version, t.CreatedAt, t.UpdatedAt);

    public static readonly Expression<Func<Comment, CommentRow>> ToCommentRow = c =>
        new CommentRow(c.Id, c.TaskId, c.AuthorId, c.Body, c.CreatedAt);
}
