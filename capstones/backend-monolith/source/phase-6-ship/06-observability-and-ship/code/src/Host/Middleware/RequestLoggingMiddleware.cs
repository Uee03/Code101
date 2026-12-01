using System.Diagnostics;
using System.Security.Claims;

namespace TasksTeams.Host.Middleware;

// One log line per request, as structured fields: method, path, status, time, user id and trace id; the correlation id is
// attached to every log line written while the request runs (a logging scope). It logs the path but never the query string,
// headers or body, so tokens, search terms and personal data stay out of the logs.
public sealed class RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
{
    public const string HeaderName = "X-Correlation-Id";

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = ReadOrCreate(context);
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[HeaderName] = correlationId;
            return Task.CompletedTask;
        });
        Activity.Current?.SetTag("correlation.id", correlationId);
        using (logger.BeginScope(new Dictionary<string, object> { ["CorrelationId"] = correlationId }))
        {
            var started = Stopwatch.GetTimestamp();
            try
            {
                await next(context);
            }
            finally
            {
                // Probes call /health every few seconds: keep them out of the information level.
                var level = context.Request.Path.StartsWithSegments("/health") ? LogLevel.Debug : LogLevel.Information;
                logger.Log(level, "{Method} {Path} {Status} {ElapsedMs}ms user={UserId} trace={TraceId}",
                    context.Request.Method, context.Request.Path.Value, context.Response.StatusCode,
                    (long)Stopwatch.GetElapsedTime(started).TotalMilliseconds,
                    context.User.FindFirstValue("sub") ?? "-", Activity.Current?.TraceId.ToString() ?? context.TraceIdentifier);
            }
        }
    }

    // A caller may bring its own correlation id so that one id follows a request through several systems.
    // It is accepted only when it is short and made of safe characters; anything else could forge log lines.
    private static string ReadOrCreate(HttpContext context)
    {
        var supplied = context.Request.Headers[HeaderName].FirstOrDefault();
        return supplied is { Length: >= 8 and <= 64 } && supplied.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or '.')
            ? supplied
            : Guid.NewGuid().ToString("N");
    }
}
