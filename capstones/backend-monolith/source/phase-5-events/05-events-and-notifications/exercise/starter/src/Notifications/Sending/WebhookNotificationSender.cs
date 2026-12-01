using Microsoft.Extensions.Options;
using TasksTeams.Notifications.Data;

namespace TasksTeams.Notifications.Sending;

internal sealed class WebhookOptions
{
    public string Url { get; init; } = "";
}

// Posts a small JSON document to the webhook address from the settings.
internal sealed class WebhookNotificationSender(HttpClient http, IOptions<WebhookOptions> options) : INotificationSender
{
    public async Task SendAsync(Notification notification, CancellationToken ct)
    {
        // TODO 1: POST { kind, userId, taskId } as JSON to options.Value.Url (use http.PostAsJsonAsync).
        // Do NOT send the message text: it contains a task title chosen by a user.
        // TODO 2: throw when the answer is not a success status (response.EnsureSuccessStatusCode()), so that the dispatcher retries.
        await Task.CompletedTask;
        throw new NotImplementedException();
    }
}

// TODO 3 (in NotificationsModule.AddNotificationsModule): add a case "Webhook" to the switch.
// Read Notifications:Webhook:Url, refuse to start unless it is an absolute https address, configure WebhookOptions and register
// the sender with services.AddHttpClient<INotificationSender, WebhookNotificationSender>(client => client.Timeout = TimeSpan.FromSeconds(5)).
