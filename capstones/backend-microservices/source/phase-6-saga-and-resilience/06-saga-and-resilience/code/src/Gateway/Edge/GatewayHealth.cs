namespace Code101.Gateway;

public sealed class HealthTarget
{
    public string Url { get; init; } = "";
    public bool Critical { get; init; } = true;
}

public sealed record HealthBody(string Status, string Version, string Database);

public static class GatewayHealth
{
    public static IServiceCollection AddGatewayHealth(this IServiceCollection services)
    {
        // Short timeout: a health answer that takes seconds is already an answer.
        services.AddHttpClient("health", client => client.Timeout = TimeSpan.FromSeconds(2));
        return services;
    }

    // GET /health is the contract's health operation. The gateway has no database, so it asks every service it routes to.
    // A critical service that is down gives 503 and "database": "down"; a non-critical one only gives "degraded".
    public static IEndpointRouteBuilder MapGatewayHealth(this IEndpointRouteBuilder app)
    {
        app.MapGet("/health", async (IHttpClientFactory clients, IConfiguration configuration, CancellationToken ct) =>
        {
            var targets = configuration.GetSection("Health:Services").Get<Dictionary<string, HealthTarget>>() ?? [];
            var client = clients.CreateClient("health");
            var results = await Task.WhenAll(targets.Select(async pair =>
                (pair.Value.Critical, Up: await ProbeAsync(client, pair.Value.Url, ct))));
            var criticalDown = results.Any(result => result.Critical && !result.Up);
            var anyDown = results.Any(result => !result.Up);
            return Results.Json(new HealthBody(anyDown ? "degraded" : "ok", "1.0.0", criticalDown ? "down" : "up"),
                statusCode: criticalDown ? StatusCodes.Status503ServiceUnavailable : StatusCodes.Status200OK);
        }).AllowAnonymous();
        return app;
    }

    private static async Task<bool> ProbeAsync(HttpClient client, string url, CancellationToken ct)
    {
        try
        {
            using var response = await client.GetAsync(url, ct);
            return response.IsSuccessStatusCode;
        }
        catch (Exception) when (!ct.IsCancellationRequested)
        {
            return false;
        }
    }
}
