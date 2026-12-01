using System.Reflection;

namespace TasksTeams.Tasks;

internal static class ModuleInfo
{
    public const string Name = "Tasks";
    public const string Schema = "tasks";
}

public static class TasksModule
{
    public static Assembly Assembly => typeof(TasksModule).Assembly;

    public static IServiceCollection AddTasksModule(this IServiceCollection services) => services;
}
