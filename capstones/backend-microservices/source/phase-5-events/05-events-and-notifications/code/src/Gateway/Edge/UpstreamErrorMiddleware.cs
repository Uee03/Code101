namespace Code101.Gateway;

// YARP answers 502 when it cannot connect to a service and 504 when the service takes too long. The contract wants a 503 with
// Retry-After for "a dependency is unavailable"; this middleware turns the two statuses into it. The status-code pages middleware
// (registered earlier) then writes the problem details body.
public sealed class UpstreamErrorMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        await next(context);
        if (!context.Response.HasStarted
            && context.Response.StatusCode is StatusCodes.Status502BadGateway or StatusCodes.Status504GatewayTimeout)
        {
            context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            context.Response.Headers.RetryAfter = "5";
        }
    }
}
