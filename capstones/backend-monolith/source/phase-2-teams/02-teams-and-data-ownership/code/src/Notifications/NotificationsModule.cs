using System.Reflection;

namespace TasksTeams.Notifications;

internal static class ModuleInfo
{
    public const string Name = "Notifications";
    public const string Schema = "notifications";
}

public static class NotificationsModule
{
    public static Assembly Assembly => typeof(NotificationsModule).Assembly;

    public static IServiceCollection AddNotificationsModule(this IServiceCollection services) => services;
}
