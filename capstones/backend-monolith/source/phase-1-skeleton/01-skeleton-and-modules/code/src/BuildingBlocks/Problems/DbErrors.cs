using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace TasksTeams.BuildingBlocks.Problems;

// Turns a database error into the problem the contract promises. There are no stored functions in this capstone,
// so there are no custom SQLSTATE codes: only the standard ones and the concurrency check of EF Core.
public static class DbErrors
{
    public static ProblemException? Map(Exception exception)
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
