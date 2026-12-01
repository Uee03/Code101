using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using TasksTeams.BuildingBlocks.Data;
using TasksTeams.BuildingBlocks.Http;
using TasksTeams.Identity.Contracts;
using TasksTeams.Teams.Data;

namespace TasksTeams.Teams.Endpoints;

internal sealed class ListTeamsRequest
{
    public string? Q { get; set; }
    public string? Sort { get; set; }
    public int? Limit { get; set; }
    public string? Cursor { get; set; }
}

// GET /v1/teams: the caller's teams (admins see every team), filtered by name prefix and paged by cursor.
internal sealed class ListTeamsEndpoint(TeamsDbContext db, ICurrentUser user) : Endpoint<ListTeamsRequest, Paged<TeamDto>>
{
    public override void Configure()
    {
        Get("/v1/teams");
        Policies(AccessPolicies.Read);
    }

    public override async Task HandleAsync(ListTeamsRequest req, CancellationToken ct)
    {
        var limit = Paging.CheckLimit(req.Limit);
        var descending = Paging.CheckSort(req.Sort) == "-createdAt";
        var query = db.Teams.AsNoTracking();
        if (!user.IsAdmin)
        {
            var userId = user.Id;
            query = query.Where(t => t.Members.Any(m => m.UserId == userId));
        }
        if (!string.IsNullOrWhiteSpace(req.Q))
        {
            var pattern = Like.Prefix(req.Q.Trim());
            query = query.Where(t => EF.Functions.ILike(t.Name, pattern, Like.EscapeChar));
        }
        var ordered = query.AfterCreatedCursor(req.Cursor, descending).OrderByCreated(descending);
        var page = await Paging.ToPageAsync(ordered.Select(TeamProjections.ToTeam), limit,
            t => Paging.CreatedCursor(t.CreatedAt, t.Id), ct);
        await Send.OkAsync(page, ct);
    }
}
