using FastEndpoints;

namespace TasksTeams.Host.Endpoints;

public sealed record LiveResponse(string Status);

// GET /health/live: the process is running and can answer. No database: if the database is down, restarting this process
// would not help, so a liveness probe must not depend on it.
public sealed class LiveEndpoint : EndpointWithoutRequest<LiveResponse>
{
    public override void Configure()
    {
        Get("/health/live");
        AllowAnonymous();
    }

    public override Task HandleAsync(CancellationToken ct) => Send.OkAsync(new LiveResponse("ok"), ct);
}
