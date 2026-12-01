using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TasksTeams.BuildingBlocks.Data;
using TasksTeams.BuildingBlocks.Messaging;
using TasksTeams.Tasks.Data;
using TasksTeams.Tasks.Handlers;
using TasksTeams.Teams.Contracts;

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
        services.AddSingleton(new OutboxSource(ModuleInfo.Schema));
        services.AddEventHandler<TeamDeleted, TeamDeletedHandler>();
        return services;
    }
}
