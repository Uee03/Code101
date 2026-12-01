using TasksTeams.BuildingBlocks.Messaging;
using TasksTeams.Notifications.Data;
using TasksTeams.Notifications.Sending;
using TasksTeams.Tasks.Contracts;

namespace TasksTeams.Notifications.Handlers;

// Tells the new assignee. Nobody needs a notification for assigning a task to themselves.
internal sealed class TaskAssignedHandler(NotificationsDbContext db, INotificationSender sender)
    : InboxHandler<TaskAssigned, NotificationsDbContext>(db)
{
    protected override async Task HandleCoreAsync(TaskAssigned integrationEvent, MessageContext message, CancellationToken ct)
    {
        if (integrationEvent.AssigneeId == integrationEvent.ActorId)
        {
            return;
        }
        var notification = new Notification
        {
            Id = Guid.CreateVersion7(),
            UserId = integrationEvent.AssigneeId,
            Kind = "task-assigned",
            TaskId = integrationEvent.TaskId,
            Message = $"You were assigned to \"{integrationEvent.Title}\".",
        };
        Db.Notifications.Add(notification);
        await sender.SendAsync(notification, ct);
    }
}
