using System.Reflection;

namespace TasksTeams.Teams;

internal static class ModuleInfo
{
    public const string Name = "Teams";
    public const string Schema = "teams";
}

public static class TeamsModule
{
    public static Assembly Assembly => typeof(TeamsModule).Assembly;

    public static IServiceCollection AddTeamsModule(this IServiceCollection services) => services;
}
