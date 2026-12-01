using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Code101.Kit;

// Turns a database error into the problem the contract promises.
public sealed class DbErrorMapper : IProblemMapper
{
    // Custom SQLSTATE codes raised by the stored functions in the schema files.
    public const string NotFound = "TS404";
    public const string RuleViolated = "TS409";
    public const string StaleVersion = "TS412";
    public const string InvalidInput = "TS422";

    public ProblemException? Map(Exception exception)
    {
        if (exception is DbUpdateConcurrencyException)
        {
            return ProblemException.PreconditionFailed("The resource changed since you read it. Fetch it again and retry.");
        }
        for (var inner = exception; inner is not null; inner = inner.InnerException)
        {
            if (inner is PostgresException pg)
            {
                return pg.SqlState switch
                {
                    // Our own functions write messages meant for callers; Postgres messages are not shown.
                    NotFound => new ProblemException(StatusCodes.Status404NotFound, pg.MessageText),
                    RuleViolated => ProblemException.Conflict(pg.MessageText),
                    StaleVersion => ProblemException.PreconditionFailed(pg.MessageText),
                    InvalidInput => ProblemException.Unprocessable(pg.MessageText),
                    PostgresErrorCodes.UniqueViolation => ProblemException.Conflict("A resource with the same name or key already exists."),
                    PostgresErrorCodes.ForeignKeyViolation => ProblemException.Unprocessable("A referenced resource does not exist."),
                    PostgresErrorCodes.CheckViolation => ProblemException.Unprocessable("A value breaks a rule of the database."),
                    _ => null,
                };
            }
        }
        return null;
    }
}

// Ready means the database answers.
public sealed class DbReadinessProbe<TDb>(TDb db) : IReadinessProbe where TDb : ServiceDbContext
{
    public string Name => "database";

    public async Task<bool> CheckAsync(CancellationToken ct)
    {
        await db.Database.ExecuteSqlAsync($"SELECT 1", ct);
        return true;
    }
}

public static class DataSetup
{
    // The database of one service: its connection string (a secret, from the environment), the error mapping and the readiness probe.
    public static IServiceCollection AddKitData<TDb>(this IServiceCollection services, IConfiguration configuration)
        where TDb : ServiceDbContext
    {
        services.AddDbContext<TDb>(options => options.UseNpgsql(configuration.GetConnectionString("Default")));
        services.AddSingleton<IProblemMapper, DbErrorMapper>();
        services.AddScoped<IReadinessProbe, DbReadinessProbe<TDb>>();
        return services;
    }
}
