using FastEndpoints;
using Npgsql;

namespace TasksTeams.Host.Endpoints;

public sealed record HealthResponse(string Status, string Version, string Database);

// GET /health (the contract's) and GET /health/ready (the same answer, for orchestrators): liveness plus a database check.
// Public, so Docker and load balancers can call it without a token. Migrations have finished before the first request
// is accepted (the migrator is the first hosted service), so "database up" also means "schema ready".
public sealed class HealthEndpoint(NpgsqlDataSource dataSource) : EndpointWithoutRequest<HealthResponse>
{
    public override void Configure()
    {
        Get("/health", "/health/ready");
        AllowAnonymous();
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var up = true;
        try
        {
            await using var command = dataSource.CreateCommand("SELECT 1");
            await command.ExecuteScalarAsync(ct);
        }
        catch (Exception) when (!ct.IsCancellationRequested)
        {
            up = false;
        }
        await Send.ResponseAsync(new HealthResponse(up ? "ok" : "degraded", "1.0.0", up ? "up" : "down"),
            up ? StatusCodes.Status200OK : StatusCodes.Status503ServiceUnavailable, ct);
    }
}
