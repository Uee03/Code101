using Microsoft.AspNetCore.Diagnostics;

namespace Code101.Kit;

// A service registers mappers for the exceptions only it knows about (database errors, for example).
public interface IProblemMapper
{
    ProblemException? Map(Exception exception);
}

public sealed class ProblemExceptionHandler(IEnumerable<IProblemMapper> mappers, ILogger<ProblemExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        var problem = exception as ProblemException ?? mappers.Select(m => m.Map(exception)).FirstOrDefault(p => p is not null);
        if (problem is not null)
        {
            if (problem.Status == StatusCodes.Status503ServiceUnavailable)
            {
                context.Response.Headers.RetryAfter = "5";
            }
            await ProblemResponses.WriteAsync(context, problem.Status, problem.Message, problem.Code, problem.Errors);
        }
        else if (exception is BadHttpRequestException bad)
        {
            await ProblemResponses.WriteAsync(context, bad.StatusCode,
                bad.StatusCode == StatusCodes.Status413PayloadTooLarge
                    ? "The request body is larger than the 1 MB limit."
                    : "The request could not be read.");
        }
        else
        {
            logger.LogError(exception, "Unhandled exception for {Method} {Path}", context.Request.Method, context.Request.Path);
            await ProblemResponses.WriteAsync(context, StatusCodes.Status500InternalServerError, "An unexpected error occurred.");
        }
        return true;
    }
}
