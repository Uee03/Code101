using Code101.Kit;
using Code101.TeamsService.Access;
using Code101.TeamsService.Data;
using Code101.TeamsService.Messaging;
using Microsoft.EntityFrameworkCore;

namespace Code101.TeamsService.Endpoints;

public sealed record ListTeamsQuery(string? Q, string? Sort, int? Limit, string? Cursor);

public sealed class CreateTeamRequest
{
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public Guid? LeadUserId { get; set; }
}

public sealed class UpdateTeamRequest
{
    public Optional<string> Name { get; set; }
    public Optional<string> Description { get; set; }
}

public static class TeamEndpoints
{
    public static IEndpointRouteBuilder MapTeams(this IEndpointRouteBuilder app)
    {
        var teams = app.MapGroup("/v1/teams");
        teams.MapGet("", ListAsync).RequireAuthorization(AccessPolicies.Read);
        teams.MapPost("", CreateAsync).RequireAuthorization(AccessPolicies.AdminWrite);
        teams.MapGet("/{teamId}", GetAsync).RequireAuthorization(AccessPolicies.Read);
        teams.MapPatch("/{teamId}", UpdateAsync).RequireAuthorization(AccessPolicies.Write);
        teams.MapDelete("/{teamId}", DeleteTeamEndpoint.HandleAsync).RequireAuthorization(AccessPolicies.AdminOnly);
        return app;
    }

    // GET /v1/teams: the caller's teams (admins see every team), filtered by name prefix and paged by cursor.
    private static async Task<IResult> ListAsync([AsParameters] ListTeamsQuery q, TeamsDbContext db, CurrentUser user, CancellationToken ct)
    {
        var limit = Paging.CheckLimit(q.Limit);
        var descending = Paging.CheckSort(q.Sort) == "-createdAt";
        var query = db.Teams.AsNoTracking().Visible();
        if (!user.IsAdmin)
        {
            query = query.Where(t => t.Members.Any(m => m.UserId == user.Id));
        }
        if (!string.IsNullOrWhiteSpace(q.Q))
        {
            var pattern = Like.Prefix(q.Q.Trim());
            query = query.Where(t => EF.Functions.ILike(t.Name, pattern, Like.EscapeChar));
        }
        var ordered = query.AfterCreatedCursor(q.Cursor, descending).OrderByCreated(descending);
        var page = await Paging.ToPageAsync(ordered.Select(Projections.ToTeam), limit,
            t => Paging.CreatedCursor(t.CreatedAt, t.Id), ct);
        return Results.Ok(page);
    }

    // GET /v1/teams/{teamId}: a team the caller belongs to (or any team for an admin), with its ETag.
    private static async Task<IResult> GetAsync(Guid teamId, HttpContext http, TeamsDbContext db, TeamAccess access, CancellationToken ct)
    {
        await access.RequireTeamAsync(teamId, TeamLevel.Member, ct);
        var team = await db.Teams.AsNoTracking().Where(t => t.Id == teamId).Select(Projections.ToTeam).SingleAsync(ct);
        ETags.Set(http, team.Version);
        return Results.Ok(team);
    }

    // POST /v1/teams (admin): the stored function create_team inserts the team and its first lead in one step.
    // Two events are recorded in the same transaction: the team exists, and the lead is a member.
    private static async Task<IResult> CreateAsync(HttpContext http, TeamsDbContext db, CurrentUser user, CancellationToken ct)
    {
        var request = await Bodies.ReadAsync<CreateTeamRequest>(http);
        new Validator()
            .Check(request.Name.Trim().Length is >= 1 and <= 80, "/name", "must be between 1 and 80 characters")
            .Check(request.Description is null || request.Description.Length <= 500, "/description", "must be at most 500 characters")
            .ThrowIfInvalid();
        var leadId = request.LeadUserId ?? user.Id;
        var (team, replayed) = await Idempotency.RunAsync(db, http, user.Id, http.Key(), request, async () =>
        {
            var created = await db.Teams
                .FromSql($"SELECT * FROM create_team({request.Name.Trim()}, {request.Description ?? ""}, {leadId}, {user.Id})")
                .AsNoTracking()
                .ToListAsync(ct);
            db.Emit("team.created", new TeamCreated(created[0].Id, created[0].Name, user.Id));
            db.Emit("member.upserted", new MemberUpserted(created[0].Id, created[0].Name, leadId, "lead", user.Id));
            return await db.Teams.AsNoTracking().Where(t => t.Id == created[0].Id).Select(Projections.ToTeam).SingleAsync(ct);
        }, ct);
        ResponseHeaders.Created(http, $"/v1/teams/{team.Id}", team.Version, replayed);
        return Results.Json(team, statusCode: StatusCodes.Status201Created);
    }

    // PATCH /v1/teams/{teamId} (lead or admin): JSON Merge Patch guarded by If-Match.
    private static async Task<IResult> UpdateAsync(Guid teamId, HttpContext http, TeamsDbContext db, CurrentUser user,
        TeamAccess access, CancellationToken ct)
    {
        await access.RequireTeamAsync(teamId, TeamLevel.Lead, ct);
        var expected = ETags.RequireIfMatch(http.Request.Headers.IfMatch.FirstOrDefault());
        var request = await Bodies.ReadAsync<UpdateTeamRequest>(http);
        new Validator()
            .Check(request.Name.IsSet || request.Description.IsSet, "", "send at least one of name and description")
            .Check(!request.Name.IsSet || request.Name.Value is { } n && n.Trim().Length is >= 1 and <= 80, "/name",
                "must be between 1 and 80 characters")
            .Check(!request.Description.IsSet || request.Description.Value is { Length: <= 500 }, "/description",
                "must be at most 500 characters")
            .ThrowIfInvalid();
        var updated = await db.WriteAsync(user.Id, async () =>
        {
            var team = await db.Teams.SingleAsync(t => t.Id == teamId, ct);
            ETags.EnsureCurrent(team.Version, expected, "team");
            if (request.Name.IsSet)
            {
                team.Name = request.Name.Value!.Trim();
            }
            if (request.Description.IsSet)
            {
                team.Description = request.Description.Value!;
            }
            await db.SaveChangesAsync(ct);
            return await db.Teams.AsNoTracking().Where(t => t.Id == teamId).Select(Projections.ToTeam).SingleAsync(ct);
        }, ct);
        ETags.Set(http, updated.Version);
        return Results.Ok(updated);
    }
}
