using TasksTeams.Notifications.Data;

namespace TasksTeams.Notifications.Sending;

// Where a notification goes after it is stored. The handlers only know this interface; which implementation runs is
// a setting (Notifications:Sender). Only "Log" ships in the code; the exercise adds a webhook.
internal interface INotificationSender
{
    Task SendAsync(Notification notification, CancellationToken ct);
}

// Writes a line to the log: kind and ids only. The message text may contain a task title, so it stays out of the log.
internal sealed class LogNotificationSender(ILogger<LogNotificationSender> logger) : INotificationSender
{
    public Task SendAsync(Notification notification, CancellationToken ct)
    {
        logger.LogInformation("Notification {Kind} for user {UserId} about task {TaskId}",
            notification.Kind, notification.UserId, notification.TaskId);
        return Task.CompletedTask;
    }
}
