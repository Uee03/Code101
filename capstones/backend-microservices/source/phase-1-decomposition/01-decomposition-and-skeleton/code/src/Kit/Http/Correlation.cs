using System.Diagnostics;

namespace Code101.Kit;

// The correlation id ties together every log line, HTTP call and message that one client request causes.
public static class CorrelationContext
{
    public const string Header = "X-Correlation-Id";

    private static readonly AsyncLocal<string?> Holder = new();

    // AsyncLocal flows with the request's async calls, so any code on the request path can read it.
    public static string? Current
    {
        get => Holder.Value;
        set => Holder.Value = value;
    }
}

// Takes the id from the caller or makes one, puts it on the request and response and in the log scope.
public sealed class CorrelationMiddleware(RequestDelegate next, ILogger<CorrelationMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var id = context.Request.Headers[CorrelationContext.Header].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(id) || id.Length > 64)
        {
            id = Guid.NewGuid().ToString("N");
        }
        context.Request.Headers[CorrelationContext.Header] = id;
        // OnStarting runs when the response begins, after a proxy copied the upstream headers, so the header is set once.
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[CorrelationContext.Header] = id;
            return Task.CompletedTask;
        });
        CorrelationContext.Current = id;
        Activity.Current?.SetTag("correlation.id", id);
        using (logger.BeginScope(new Dictionary<string, object> { ["correlationId"] = id }))
        {
            await next(context);
        }
    }
}

// Adds the id to every outgoing HttpClient request (registered for all clients in ServiceDefaults).
public sealed class CorrelationHandler : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (CorrelationContext.Current is { } id && !request.Headers.Contains(CorrelationContext.Header))
        {
            request.Headers.TryAddWithoutValidation(CorrelationContext.Header, id);
        }
        return base.SendAsync(request, cancellationToken);
    }
}
