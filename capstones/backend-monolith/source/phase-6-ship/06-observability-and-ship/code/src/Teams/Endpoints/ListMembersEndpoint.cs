using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using TasksTeams.BuildingBlocks.Http;
using TasksTeams.Identity.Contracts;
using TasksTeams.Teams.Contracts;
using TasksTeams.Teams.Data;

namespace TasksTeams.Teams.Endpoints;

// GET /v1/teams/{teamId}/members: ordered by join time, then user id; the cursor holds both.
// The names come from the Identity contract: this module stores only the user id.
internal sealed class ListMembersEndpoint(TeamsDbContext db, TeamGuard guard, IIdentityApi identity)
    : Endpoint<MemberPageRequest, Paged<MemberDto>>
{
    public override void Configure()
    {
        Get("/v1/teams/{teamId}/members");
        Policies(AccessPolicies.Read);
    }

    public override async Task HandleAsync(MemberPageRequest req, CancellationToken ct)
    {
        var limit = Paging.CheckLimit(req.Limit);
        await guard.RequireAsync(req.TeamId, TeamLevel.Member, ct);
        var query = db.Members.AsNoTracking().Where(m => m.TeamId == req.TeamId);
        if (req.Cursor is not null)
        {
            var data = Paging.Decode(req.Cursor);
            var joined = Paging.ParseTime(data.Value);
            var userId = Paging.ParseId(data.Id);
            query = query.Where(m => m.JoinedAt > joined || (m.JoinedAt == joined && m.UserId.CompareTo(userId) > 0));
        }
        var rows = await Paging.ToPageAsync(
            query.OrderBy(m => m.JoinedAt).ThenBy(m => m.UserId).Select(m => new MemberRow(m.UserId, m.Role, m.JoinedAt)),
            limit, m => Paging.Encode(Paging.FormatTime(m.JoinedAt), m.UserId.ToString()), ct);
        var users = await identity.GetUsersAsync(rows.Items.Select(m => m.UserId), ct);
        var items = rows.Items
            .Select(m => new MemberDto(m.UserId, users.GetValueOrDefault(m.UserId)?.Username ?? "unknown",
                users.GetValueOrDefault(m.UserId)?.DisplayName ?? "Unknown user", m.Role, m.JoinedAt))
            .ToList();
        await Send.OkAsync(new Paged<MemberDto>(items, rows.Page), ct);
    }
}
