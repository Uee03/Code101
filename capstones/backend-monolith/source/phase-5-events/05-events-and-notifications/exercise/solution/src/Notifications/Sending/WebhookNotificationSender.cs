using System.Net.Http.Json;
using Microsoft.Extensions.Options;
using TasksTeams.Notifications.Data;

namespace TasksTeams.Notifications.Sending;

internal sealed class WebhookOptions
{
    public string Url { get; init; } = "";
}

// Posts a small JSON document to the webhook address from the settings. The message text is not sent: it contains a task title.
internal sealed class WebhookNotificationSender(HttpClient http, IOptions<WebhookOptions> options) : INotificationSender
{
    public async Task SendAsync(Notification notification, CancellationToken ct)
    {
        using var response = await http.PostAsJsonAsync(options.Value.Url,
            new { kind = notification.Kind, userId = notification.UserId, taskId = notification.TaskId }, ct);
        response.EnsureSuccessStatusCode();
    }
}
