using Npgsql;

namespace TasksTeams.BuildingBlocks.Data;

public static class BuildingBlocksServices
{
    // Registers what every module shares: one pooled data source for the runtime user and the migrator.
    // Call it first: hosted services start in registration order, so the migrator finishes before anything that uses the tables.
    public static IServiceCollection AddBuildingBlocks(this IServiceCollection services, IConfiguration configuration)
    {
        var app = configuration.GetConnectionString("App")
                  ?? throw new InvalidOperationException("ConnectionStrings:App is required.");
        services.AddSingleton(_ => NpgsqlDataSource.Create(app));
        services.Configure<DatabaseOptions>(configuration.GetSection("Database"));
        services.AddHostedService<SqlMigrator>();
        return services;
    }
}
