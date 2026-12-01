using System.Diagnostics;
using System.Security.Claims;

namespace Code101.Kit;

// One log line per request: method, path, status, time, user id, trace id. Never the query string, headers or body,
// so tokens, search terms and personal data stay out of the logs.
public sealed class RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var started = Stopwatch.GetTimestamp();
        try
        {
            await next(context);
        }
        finally
        {
            logger.LogInformation("{Method} {Path} {Status} {ElapsedMs}ms user={UserId} trace={TraceId}",
                context.Request.Method, context.Request.Path.Value, context.Response.StatusCode,
                (long)Stopwatch.GetElapsedTime(started).TotalMilliseconds,
                context.User.FindFirstValue("sub") ?? "-", Activity.Current?.TraceId.ToString() ?? context.TraceIdentifier);
        }
    }
}
