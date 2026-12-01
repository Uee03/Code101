using Code101.Kit;
using Code101.TeamsService.Data;
using Microsoft.EntityFrameworkCore;

namespace Code101.TeamsService.Sagas;

public static class SagaEndpoints
{
    // Additive endpoints (not in the platform contract): the saga state is visible to admins, so "where is my deletion?" has an answer.
    public static IEndpointRouteBuilder MapSagas(this IEndpointRouteBuilder app)
    {
        var sagas = app.MapGroup("/v1/admin/sagas");
        sagas.MapGet("", ListAsync).RequireAuthorization(AccessPolicies.AdminOnly);
        sagas.MapGet("/{sagaId}", GetAsync).RequireAuthorization(AccessPolicies.AdminOnly);
        return app;
    }

    // GET /v1/admin/sagas?state=holding&teamId=...&overdue=true&limit=20: the newest sagas first (no cursor: an operator's view, not a data feed).
    private static async Task<IResult> ListAsync(string? state, Guid? teamId, bool? overdue, int? limit, TeamsDbContext db, CancellationToken ct)
    {
        var size = Paging.CheckLimit(limit);
        if (state is not null && state is not (SagaStates.Holding or SagaStates.Completed or SagaStates.Compensated))
        {
            throw ProblemException.BadRequest("state must be holding, completed or compensated.");
        }
        var query = db.Sagas.AsNoTracking();
        if (state is not null)
        {
            query = query.Where(s => s.State == state);
        }
        if (teamId is not null)
        {
            query = query.Where(s => s.TeamId == teamId);
        }
        if (overdue == true)
        {
            var now = DateTimeOffset.UtcNow;
            query = query.Where(s => s.State == SagaStates.Holding && s.DeadlineAt < now);
        }
        var items = await query.OrderByDescending(s => s.StartedAt).Take(size).Select(SagaProjections.ToSaga).ToListAsync(ct);
        return Results.Ok(new Paged<SagaDto>(items, new PageInfo(size, null)));
    }

    // GET /v1/admin/sagas/{sagaId}: the id comes from the X-Saga-Id header of the DELETE that started it.
    private static async Task<IResult> GetAsync(Guid sagaId, TeamsDbContext db, CancellationToken ct)
    {
        var saga = await db.Sagas.AsNoTracking().Where(s => s.Id == sagaId).Select(SagaProjections.ToSaga).SingleOrDefaultAsync(ct)
                   ?? throw ProblemException.NotFound("Saga");
        return Results.Ok(saga);
    }
}
