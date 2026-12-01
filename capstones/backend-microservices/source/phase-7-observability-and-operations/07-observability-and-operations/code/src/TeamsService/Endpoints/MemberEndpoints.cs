using Code101.Kit;
using Code101.TeamsService.Access;
using Code101.TeamsService.Data;
using Code101.TeamsService.Messaging;
using Microsoft.EntityFrameworkCore;

namespace Code101.TeamsService.Endpoints;

public sealed record ListMembersQuery(int? Limit, string? Cursor);

public sealed class PutMemberRequest
{
    public string Role { get; set; } = "";
}

public static class MemberEndpoints
{
    public static IEndpointRouteBuilder MapMembers(this IEndpointRouteBuilder app)
    {
        var members = app.MapGroup("/v1/teams/{teamId}/members");
        members.MapGet("", ListAsync).RequireAuthorization(AccessPolicies.Read);
        members.MapPut("/{userId}", PutAsync).RequireAuthorization(AccessPolicies.Write);
        members.MapDelete("/{userId}", RemoveAsync).RequireAuthorization(AccessPolicies.Write);
        return app;
    }

    // GET /v1/teams/{teamId}/members: ordered by join time, then user id; the cursor holds both.
    private static async Task<IResult> ListAsync(Guid teamId, [AsParameters] ListMembersQuery q, TeamsDbContext db,
        TeamAccess access, CancellationToken ct)
    {
        var limit = Paging.CheckLimit(q.Limit);
        await access.RequireTeamAsync(teamId, TeamLevel.Member, ct);
        var query = db.TeamMembers.AsNoTracking().Where(m => m.TeamId == teamId);
        if (q.Cursor is not null)
        {
            var data = Paging.Decode(q.Cursor);
            var joined = Paging.ParseTime(data.Value);
            var userId = Paging.ParseId(data.Id);
            query = query.Where(m => m.JoinedAt > joined || (m.JoinedAt == joined && m.UserId.CompareTo(userId) > 0));
        }
        var page = await Paging.ToPageAsync(query.OrderBy(m => m.JoinedAt).ThenBy(m => m.UserId).Select(Projections.ToMember),
            limit, m => Paging.Encode(Paging.FormatTime(m.JoinedAt), m.UserId.ToString()), ct);
        return Results.Ok(page);
    }

    // PUT /v1/teams/{teamId}/members/{userId} (lead or admin): adds the member (201) or changes the role (200).
    private static async Task<IResult> PutAsync(Guid teamId, Guid userId, HttpContext http, TeamsDbContext db, CurrentUser user,
        TeamAccess access, CancellationToken ct)
    {
        await access.RequireTeamAsync(teamId, TeamLevel.Lead, ct);
        var request = await Bodies.ReadAsync<PutMemberRequest>(http);
        new Validator().Check(request.Role is "lead" or "member", "/role", "must be lead or member").ThrowIfInvalid();
        if (!await db.Users.AnyAsync(u => u.Id == userId, ct))
        {
            throw ProblemException.NotFound("User");
        }
        var (dto, added) = await db.WriteAsync(user.Id, async () =>
        {
            var member = await db.TeamMembers.SingleOrDefaultAsync(m => m.TeamId == teamId && m.UserId == userId, ct);
            var isNew = member is null;
            if (member is null)
            {
                db.TeamMembers.Add(new TeamMember { TeamId = teamId, UserId = userId, Role = request.Role });
            }
            else
            {
                if (member.Role == "lead" && request.Role != "lead" && !await HasAnotherLeadAsync(db, teamId, userId, ct))
                {
                    throw ProblemException.Conflict("A team needs at least one lead.", "last_lead");
                }
                member.Role = request.Role;
            }
            await db.SaveChangesAsync(ct);
            var teamName = await db.Teams.Where(t => t.Id == teamId).Select(t => t.Name).SingleAsync(ct);
            db.Emit("member.upserted", new MemberUpserted(teamId, teamName, userId, request.Role, user.Id));
            var memberDto = await db.TeamMembers.AsNoTracking()
                .Where(m => m.TeamId == teamId && m.UserId == userId)
                .Select(Projections.ToMember)
                .SingleAsync(ct);
            return (memberDto, isNew);
        }, ct);
        return Results.Json(dto, statusCode: added ? StatusCodes.Status201Created : StatusCodes.Status200OK);
    }

    // DELETE /v1/teams/{teamId}/members/{userId} (lead or admin): the last lead of a team cannot be removed.
    private static async Task<IResult> RemoveAsync(Guid teamId, Guid userId, TeamsDbContext db, CurrentUser user,
        TeamAccess access, CancellationToken ct)
    {
        await access.RequireTeamAsync(teamId, TeamLevel.Lead, ct);
        await db.WriteAsync(user.Id, async () =>
        {
            var member = await db.TeamMembers.SingleOrDefaultAsync(m => m.TeamId == teamId && m.UserId == userId, ct)
                         ?? throw ProblemException.NotFound("Member");
            if (member.Role == "lead" && !await HasAnotherLeadAsync(db, teamId, userId, ct))
            {
                throw ProblemException.Conflict("A team needs at least one lead.", "last_lead");
            }
            db.TeamMembers.Remove(member);
            db.Emit("member.removed", new MemberRemoved(teamId, userId));
            return 0;
        }, ct);
        return Results.NoContent();
    }

    private static Task<bool> HasAnotherLeadAsync(TeamsDbContext db, Guid teamId, Guid userId, CancellationToken ct) =>
        db.TeamMembers.AnyAsync(m => m.TeamId == teamId && m.Role == "lead" && m.UserId != userId, ct);
}
