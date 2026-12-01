using FastEndpoints;

namespace TasksTeams.Host.Endpoints;

public sealed record HealthResponse(string Status, string Version);

// GET /health: public, so Docker and load balancers can call it without a token. Chapter 2 adds the database check.
public sealed class HealthEndpoint : EndpointWithoutRequest<HealthResponse>
{
    public override void Configure()
    {
        Get("/health");
        AllowAnonymous();
    }

    public override Task HandleAsync(CancellationToken ct) =>
        Send.OkAsync(new HealthResponse("ok", "1.0.0"), ct);
}
