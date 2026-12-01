namespace Code101.Kit;

// A readiness probe answers one question: can this service do its job right now? (database reachable, consumer connected, ...)
public interface IReadinessProbe
{
    string Name { get; }

    Task<bool> CheckAsync(CancellationToken ct);
}

public static class HealthEndpoints
{
    // /health/live: the process runs (Docker restarts it when this fails). /health/ready: its dependencies work (the gateway and Compose wait for it).
    public static IEndpointRouteBuilder MapKitHealth(this IEndpointRouteBuilder app)
    {
        app.MapGet("/health/live", () => Results.Json(new { status = "ok" })).AllowAnonymous();
        app.MapGet("/health/ready", async (IEnumerable<IReadinessProbe> probes, CancellationToken ct) =>
        {
            var checks = new Dictionary<string, string>();
            foreach (var probe in probes)
            {
                bool up;
                try
                {
                    up = await probe.CheckAsync(ct);
                }
                catch (Exception) when (!ct.IsCancellationRequested)
                {
                    up = false;
                }
                checks[probe.Name] = up ? "up" : "down";
            }
            var ready = checks.Values.All(value => value == "up");
            return Results.Json(new { status = ready ? "ok" : "degraded", checks },
                statusCode: ready ? StatusCodes.Status200OK : StatusCodes.Status503ServiceUnavailable);
        }).AllowAnonymous();
        return app;
    }
}
