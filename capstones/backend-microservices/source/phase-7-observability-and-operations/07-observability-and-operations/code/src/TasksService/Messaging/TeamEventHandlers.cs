using System.Text.Json;
using Code101.Kit;
using Code101.TasksService.Data;
using Microsoft.EntityFrameworkCore;

namespace Code101.TasksService.Messaging;

// What tasks-service reads from the team events. These are tasks-service's OWN records: only the fields it needs.
// Fields the producer adds later are ignored (a tolerant reader), which is what lets the producer grow without a lockstep release.
public sealed record TeamCreatedEvent(Guid TeamId);

public sealed record MemberUpsertedEvent(Guid TeamId, Guid UserId, string Role);

public sealed record MemberRemovedEvent(Guid TeamId, Guid UserId);

// Keeps team_refs and member_refs (the local copy of what teams-service owns) up to date. Every statement is idempotent
// (an upsert or a delete), so even without the inbox a repeated message would change nothing.
public sealed class TeamEventHandlers : IMessageHandler<TasksDbContext>
{
    public IReadOnlyCollection<string> Types { get; } = ["team.created", "member.upserted", "member.removed"];

    public async Task HandleAsync(TasksDbContext db, Incoming message, CancellationToken ct)
    {
        switch (message.Type)
        {
            case "team.created":
                var created = Read<TeamCreatedEvent>(message);
                await db.Database.ExecuteSqlAsync($"INSERT INTO team_refs (team_id) VALUES ({created.TeamId}) ON CONFLICT DO NOTHING", ct);
                break;
            case "member.upserted":
                var upserted = Read<MemberUpsertedEvent>(message);
                await db.Database.ExecuteSqlAsync($"INSERT INTO team_refs (team_id) VALUES ({upserted.TeamId}) ON CONFLICT DO NOTHING", ct);
                await db.Database.ExecuteSqlAsync(
                    $"""
                     INSERT INTO member_refs (team_id, user_id, role) VALUES ({upserted.TeamId}, {upserted.UserId}, {upserted.Role})
                     ON CONFLICT (team_id, user_id) DO UPDATE SET role = EXCLUDED.role
                     """, ct);
                break;
            case "member.removed":
                var removed = Read<MemberRemovedEvent>(message);
                await db.Database.ExecuteSqlAsync(
                    $"DELETE FROM member_refs WHERE team_id = {removed.TeamId} AND user_id = {removed.UserId}", ct);
                break;
        }
    }

    private static T Read<T>(Incoming message) =>
        JsonSerializer.Deserialize<T>(message.Payload, JsonSerializerOptions.Web)
        ?? throw new InvalidOperationException($"The {message.Type} message has no body.");
}
