using TasksTeams.BuildingBlocks.Messaging;
using TasksTeams.Notifications.Data;
using TasksTeams.Notifications.Sending;
using TasksTeams.Tasks.Contracts;

namespace TasksTeams.Notifications.Handlers;

// Tells the person who created the task that someone else completed it.
internal sealed class TaskCompletedHandler(NotificationsDbContext db, INotificationSender sender)
    : InboxHandler<TaskCompleted, NotificationsDbContext>(db)
{
    protected override async Task HandleCoreAsync(TaskCompleted integrationEvent, MessageContext message, CancellationToken ct)
    {
        if (integrationEvent.CreatedBy == integrationEvent.CompletedBy)
        {
            return;
        }
        var notification = new Notification
        {
            Id = Guid.CreateVersion7(),
            UserId = integrationEvent.CreatedBy,
            Kind = "task-completed",
            TaskId = integrationEvent.TaskId,
            Message = $"\"{integrationEvent.Title}\" was completed.",
        };
        Db.Notifications.Add(notification);
        await sender.SendAsync(notification, ct);
    }
}
