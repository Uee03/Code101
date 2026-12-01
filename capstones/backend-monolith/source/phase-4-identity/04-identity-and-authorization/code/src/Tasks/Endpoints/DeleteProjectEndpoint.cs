using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using TasksTeams.BuildingBlocks.Messaging;
using TasksTeams.Identity.Contracts;
using TasksTeams.SharedKernel;
using TasksTeams.Tasks.Data;
using TasksTeams.Teams.Contracts;

namespace TasksTeams.Tasks.Endpoints;

// DELETE /v1/projects/{projectId} (lead or admin): the database cascades to the project's tasks and comments (same schema).
internal sealed class DeleteProjectEndpoint(TasksDbContext db, ICurrentUser user, TaskAccess access) : Endpoint<ProjectIdRequest>
{
    public override void Configure()
    {
        Delete("/v1/projects/{projectId}");
        Policies(AccessPolicies.Write);
    }

    public override async Task HandleAsync(ProjectIdRequest req, CancellationToken ct)
    {
        await access.RequireProjectAsync(req.ProjectId, TeamLevel.Lead, ct);
        var project = await db.Projects.SingleAsync(p => p.Id == req.ProjectId, ct);
        db.Projects.Remove(project);
        db.Publish(EntityChanged.Create("project", project.Id, AuditActions.Delete, user.Id,
            new { teamId = project.TeamId, key = project.Key, name = project.Name }));
        await db.SaveChangesAsync(ct);
        await Send.NoContentAsync(ct);
    }
}
