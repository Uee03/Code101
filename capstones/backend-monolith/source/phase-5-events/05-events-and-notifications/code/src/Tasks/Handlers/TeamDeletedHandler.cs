using Microsoft.EntityFrameworkCore;
using TasksTeams.BuildingBlocks.Messaging;
using TasksTeams.SharedKernel;
using TasksTeams.Tasks.Data;
using TasksTeams.Teams.Contracts;

namespace TasksTeams.Tasks.Handlers;

// Reacts to TeamDeleted: the team's projects (and, by the database cascade inside this schema, their tasks and comments) go away.
// This is what the platform's foreign key (projects.team_id ON DELETE CASCADE) did for free. Now it is eventual and idempotent:
// handling the event twice finds no projects the second time.
internal sealed class TeamDeletedHandler(TasksDbContext db) : InboxHandler<TeamDeleted, TasksDbContext>(db)
{
    protected override async Task HandleCoreAsync(TeamDeleted integrationEvent, MessageContext message, CancellationToken ct)
    {
        var projects = await Db.Projects.Where(p => p.TeamId == integrationEvent.TeamId).ToListAsync(ct);
        foreach (var project in projects)
        {
            Db.Projects.Remove(project);
            Db.Publish(EntityChanged.Create("project", project.Id, AuditActions.Delete, integrationEvent.ActorId,
                new { teamId = project.TeamId, key = project.Key, name = project.Name, reason = "team deleted" }));
        }
    }
}
