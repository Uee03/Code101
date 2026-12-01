using Code101.Kit;
using Code101.TeamsService.Data;
using Microsoft.EntityFrameworkCore;

namespace Code101.TeamsService.Endpoints;

public sealed record ListUsersQuery(string? Q, int? Limit, string? Cursor);

public static class PlatformEndpoints
{
    public static IEndpointRouteBuilder MapPlatform(this IEndpointRouteBuilder app)
    {
        app.MapGet("/v1/me", MeAsync).RequireAuthorization(AccessPolicies.Read);
        app.MapGet("/v1/users", ListUsersAsync).RequireAuthorization(AccessPolicies.Read);
        return app;
    }

    // GET /v1/me: who is calling, with the roles and scopes of the token and the teams the user belongs to.
    private static async Task<IResult> MeAsync(TeamsDbContext db, CurrentUser user, CancellationToken ct)
    {
        var row = await db.Users.AsNoTracking()
            .Where(u => u.Id == user.Id)
            .Select(u => new { u.Username, u.Email, u.DisplayName })
            .SingleAsync(ct);
        var teams = await db.TeamMembers.AsNoTracking()
            .Where(m => m.UserId == user.Id && m.Team!.DeletingSince == null)
            .OrderBy(m => m.Team!.Name)
            .Select(m => new MeTeamDto(m.TeamId, m.Team!.Name, m.Role))
            .ToListAsync(ct);
        var roles = user.Roles.Where(role => role is "admin" or "member").Order().ToList();
        return Results.Ok(new MeDto(user.Id, row.Username, row.Email, row.DisplayName, roles, user.Scopes.Order().ToList(), teams));
    }

    // GET /v1/users: find users, for example to add a team member. Ordered by id, so the cursor is just the last id.
    private static async Task<IResult> ListUsersAsync([AsParameters] ListUsersQuery q, TeamsDbContext db, CancellationToken ct)
    {
        var limit = Paging.CheckLimit(q.Limit);
        var query = db.Users.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q.Q))
        {
            var pattern = Like.Prefix(q.Q.Trim());
            query = query.Where(u => EF.Functions.ILike(u.Username, pattern, Like.EscapeChar)
                                     || EF.Functions.ILike(u.DisplayName, pattern, Like.EscapeChar));
        }
        if (q.Cursor is not null)
        {
            var after = Paging.ParseId(Paging.Decode(q.Cursor).Id);
            query = query.Where(u => u.Id.CompareTo(after) > 0);
        }
        var page = await Paging.ToPageAsync(query.OrderBy(u => u.Id).Select(Projections.ToUser), limit,
            u => Paging.Encode(null, u.Id.ToString()), ct);
        return Results.Ok(page);
    }
}
