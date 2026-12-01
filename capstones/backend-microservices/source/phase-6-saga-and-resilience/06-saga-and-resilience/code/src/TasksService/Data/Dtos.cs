using System.Linq.Expressions;

namespace Code101.TasksService.Data;

public sealed record UserSummaryDto(Guid Id, string Username, string DisplayName);

public sealed record ProjectDto(
    Guid Id,
    Guid TeamId,
    string Key,
    string Name,
    string Description,
    bool Archived,
    int Version,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record TaskDto(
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

public sealed record CommentDto(Guid Id, Guid TaskId, UserSummaryDto Author, string Body, DateTimeOffset CreatedAt);

// Entity to DTO mappings written as expression trees, so EF Core turns them into a SELECT of just those columns.
public static class Projections
{
    public static readonly Expression<Func<Project, ProjectDto>> ToProject = p =>
        new ProjectDto(p.Id, p.TeamId, p.Key, p.Name, p.Description, p.Archived, p.Version, p.CreatedAt, p.UpdatedAt);

    public static readonly Expression<Func<TaskItem, TaskDto>> ToTask = t =>
        new TaskDto(t.Id, t.ProjectId, t.Title, t.Description, t.Status, t.Priority, t.AssigneeId, t.DueDate,
            t.CompletedAt, t.CreatedBy, t.Version, t.CreatedAt, t.UpdatedAt);

    public static readonly Expression<Func<Comment, CommentDto>> ToComment = c =>
        new CommentDto(c.Id, c.TaskId, new UserSummaryDto(c.Author!.Id, c.Author.Username, c.Author.DisplayName), c.Body,
            c.CreatedAt);
}
