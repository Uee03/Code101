using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TasksTeams.BuildingBlocks.Data;
using TasksTeams.BuildingBlocks.Messaging;
using TasksTeams.Teams.Contracts;
using TasksTeams.Teams.Data;

namespace TasksTeams.Teams;

internal static class ModuleInfo
{
    public const string Name = "Teams";
    public const string Schema = "teams";
}

public static class TeamsModule
{
    public static Assembly Assembly => typeof(TeamsModule).Assembly;

    public static IServiceCollection AddTeamsModule(this IServiceCollection services)
    {
        services.AddDbContext<TeamsDbContext>((provider, options) =>
            options.UseNpgsql(provider.GetRequiredService<NpgsqlDataSource>()));
        services.AddScoped<ITeamsApi, TeamsApi>();
        services.AddScoped<TeamGuard>();
        services.AddSingleton(new ModuleMigrations(ModuleInfo.Schema, Assembly));
        services.AddSingleton(new OutboxSource(ModuleInfo.Schema));
        return services;
    }
}
