using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TasksTeams.BuildingBlocks.Data;
using TasksTeams.BuildingBlocks.Messaging;
using TasksTeams.Notifications.Data;
using TasksTeams.Notifications.Handlers;
using TasksTeams.Notifications.Sending;
using TasksTeams.SharedKernel;
using TasksTeams.Tasks.Contracts;

namespace TasksTeams.Notifications;

internal static class ModuleInfo
{
    public const string Name = "Notifications";
    public const string Schema = "notifications";
}

public static class NotificationsModule
{
    public static Assembly Assembly => typeof(NotificationsModule).Assembly;

    public static IServiceCollection AddNotificationsModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<NotificationsDbContext>((provider, options) =>
            options.UseNpgsql(provider.GetRequiredService<NpgsqlDataSource>()));
        services.AddSingleton(new ModuleMigrations(ModuleInfo.Schema, Assembly));

        // Which sender runs is a setting. A wrong value stops start-up instead of silently dropping notifications.
        switch (configuration["Notifications:Sender"] ?? "Log")
        {
            case "Log":
                services.AddScoped<INotificationSender, LogNotificationSender>();
                break;
            case "Webhook":
                // The address comes from configuration only, never from a request or an event (OWASP API7).
                var url = configuration["Notifications:Webhook:Url"];
                if (!Uri.TryCreate(url, UriKind.Absolute, out var address) || address.Scheme != Uri.UriSchemeHttps)
                {
                    throw new InvalidOperationException("Notifications:Webhook:Url must be an absolute https address.");
                }
                services.Configure<WebhookOptions>(configuration.GetSection("Notifications:Webhook"));
                services.AddHttpClient<INotificationSender, WebhookNotificationSender>(client => client.Timeout = TimeSpan.FromSeconds(5));
                break;
            default:
                throw new InvalidOperationException("Notifications:Sender must be Log or Webhook.");
        }

        // The module consumes three events and publishes none.
        services.AddEventHandler<EntityChanged, EntityChangedHandler>();
        services.AddEventHandler<TaskAssigned, TaskAssignedHandler>();
        services.AddEventHandler<TaskCompleted, TaskCompletedHandler>();
        return services;
    }
}
