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
            default:
                throw new InvalidOperationException("Notifications:Sender must be Log.");
        }

        // The module consumes three events and publishes none.
        services.AddEventHandler<EntityChanged, EntityChangedHandler>();
        services.AddEventHandler<TaskAssigned, TaskAssignedHandler>();
        services.AddEventHandler<TaskCompleted, TaskCompletedHandler>();
        return services;
    }
}
