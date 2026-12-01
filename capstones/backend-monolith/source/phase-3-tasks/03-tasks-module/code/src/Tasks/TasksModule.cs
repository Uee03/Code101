using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TasksTeams.BuildingBlocks.Data;
using TasksTeams.Tasks.Data;

namespace TasksTeams.Tasks;

internal static class ModuleInfo
{
    public const string Name = "Tasks";
    public const string Schema = "tasks";
}

public static class TasksModule
{
    public static Assembly Assembly => typeof(TasksModule).Assembly;

    public static IServiceCollection AddTasksModule(this IServiceCollection services)
    {
        services.AddDbContext<TasksDbContext>((provider, options) =>
            options.UseNpgsql(provider.GetRequiredService<NpgsqlDataSource>()));
        services.AddScoped<TaskAccess>();
        services.AddSingleton(new ModuleMigrations(ModuleInfo.Schema, Assembly));
        return services;
    }
}
