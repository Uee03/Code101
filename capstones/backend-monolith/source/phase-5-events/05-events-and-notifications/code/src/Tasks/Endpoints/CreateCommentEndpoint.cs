using FastEndpoints;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using TasksTeams.BuildingBlocks.Data;
using TasksTeams.BuildingBlocks.Http;
using TasksTeams.BuildingBlocks.Messaging;
using TasksTeams.Identity.Contracts;
using TasksTeams.SharedKernel;
using TasksTeams.Tasks.Data;
using TasksTeams.Teams.Contracts;

namespace TasksTeams.Tasks.Endpoints;

internal sealed class CreateCommentRequest
{
    public Guid TaskId { get; set; }

    public string Body { get; set; } = "";

    [FromHeader("Idempotency-Key", IsRequired = false)]
    public string? IdempotencyKey { get; set; }
}

internal sealed class CreateCommentValidator : Validator<CreateCommentRequest>
{
    public CreateCommentValidator()
    {
        RuleFor(x => x.Body).Must(body => body.Trim().Length is >= 1 and <= 2000)
            .WithMessage("must be between 1 and 2000 characters");
    }
}

// POST /v1/tasks/{taskId}/comments (any member): the author is always the caller.
internal sealed class CreateCommentEndpoint(TasksDbContext db, ICurrentUser user, TaskAccess access, IIdentityApi identity)
    : Endpoint<CreateCommentRequest, CommentDto>
{
    public override void Configure()
    {
        Post("/v1/tasks/{taskId}/comments");
        Policies(AccessPolicies.Write);
    }

    public override async Task HandleAsync(CreateCommentRequest req, CancellationToken ct)
    {
        await access.RequireTaskAsync(req.TaskId, TeamLevel.Member, ct);
        var authors = await identity.GetUsersAsync([user.Id], ct);
        var author = authors.GetValueOrDefault(user.Id) ?? new UserSummary(user.Id, user.Username, user.DisplayName ?? user.Username);
        var (comment, replayed) = await TasksTeams.BuildingBlocks.Data.Idempotency.RunAsync(db, user.Id, HttpContext, req.IdempotencyKey, req, async () =>
        {
            var entity = new Comment { TaskId = req.TaskId, AuthorId = user.Id, Body = req.Body.Trim() };
            db.Comments.Add(entity);
            db.Publish(EntityChanged.Create("comment", entity.Id, AuditActions.Create, user.Id, new { taskId = entity.TaskId }));
            await db.SaveChangesAsync(ct);
            return new CommentDto(entity.Id, entity.TaskId, author, entity.Body, entity.CreatedAt);
        }, ct);
        ResponseHeaders.Created(HttpContext, $"/v1/comments/{comment.Id}", null, replayed);
        await Send.ResponseAsync(comment, StatusCodes.Status201Created, ct);
    }
}
