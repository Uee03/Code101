using System.Text.Json;
using Code101.Kit;
using Code101.NotificationsService.Data;

namespace Code101.NotificationsService.Messaging;

// What notifications-service reads: its OWN records, only the fields it needs.
public sealed record MemberUpsertedEvent(Guid TeamId, string TeamName, Guid UserId, string Role, Guid AddedBy);

public sealed record TaskAssignedEvent(Guid TaskId, string Title, Guid AssigneeId, Guid AssignedBy);

public sealed record TaskCompletedEvent(Guid TaskId, string Title, Guid CompletedBy, Guid CreatedBy);

// Turns events into notifications. Nobody is told about their own action. The inbox row (written by the consumer host in the
// same transaction) stops a duplicate delivery before it gets here; the unique key of the table is a second guard.
public sealed class NotificationHandlers : IMessageHandler<NotificationsDbContext>
{
    public IReadOnlyCollection<string> Types { get; } = ["member.upserted", "task.assigned", "task.completed"];

    public Task HandleAsync(NotificationsDbContext db, Incoming message, CancellationToken ct)
    {
        switch (message.Type)
        {
            case "member.upserted":
                var member = Read<MemberUpsertedEvent>(message);
                if (string.IsNullOrWhiteSpace(member.TeamName))
                {
                    return Task.CompletedTask;
                }
                if (member.UserId != member.AddedBy)
                {
                    var isLead = member.Role == "lead";
                    db.Notifications.Add(Make(member.UserId, "member-added",
                        isLead ? $"You now lead {member.TeamName}" : $"You are now in {member.TeamName}",
                        isLead ? "You can add members and projects." : $"Your role: {member.Role}.", message));
                }
                break;
            case "task.assigned":
                var assigned = Read<TaskAssignedEvent>(message);
                if (assigned.AssigneeId != assigned.AssignedBy)
                {
                    db.Notifications.Add(Make(assigned.AssigneeId, "task-assigned", $"Assigned to you: {assigned.Title}", "", message));
                }
                break;
            case "task.completed":
                var completed = Read<TaskCompletedEvent>(message);
                if (completed.CreatedBy != completed.CompletedBy)
                {
                    db.Notifications.Add(Make(completed.CreatedBy, "task-completed", $"Completed: {completed.Title}", "", message));
                }
                break;
        }
        return Task.CompletedTask;
    }

    private static Notification Make(Guid userId, string kind, string title, string body, Incoming message) =>
        new() { UserId = userId, Kind = kind, Title = Trim(title, 200), Body = body, SourceMessageId = message.MessageId };

    private static string Trim(string text, int max) => text.Length <= max ? text : text[..max];

    private static T Read<T>(Incoming message) =>
        JsonSerializer.Deserialize<T>(message.Payload, JsonSerializerOptions.Web)
        ?? throw new InvalidOperationException($"The {message.Type} message has no body.");
}
