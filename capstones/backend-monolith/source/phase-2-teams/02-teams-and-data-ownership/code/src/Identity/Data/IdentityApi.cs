using Microsoft.EntityFrameworkCore;
using TasksTeams.Identity.Contracts;

namespace TasksTeams.Identity.Data;

// The implementation of the Identity contract: three read-only questions answered from identity.users.
internal sealed class IdentityApi(IdentityDbContext db) : IIdentityApi
{
    public async Task<IReadOnlyDictionary<Guid, UserSummary>> GetUsersAsync(IEnumerable<Guid> ids, CancellationToken ct)
    {
        var wanted = ids.Distinct().ToArray();
        return await db.Users.AsNoTracking()
            .Where(u => wanted.Contains(u.Id))
            .Select(u => new UserSummary(u.Id, u.Username, u.DisplayName))
            .ToDictionaryAsync(u => u.Id, ct);
    }

    public Task<UserProfile?> GetProfileAsync(Guid id, CancellationToken ct) =>
        db.Users.AsNoTracking()
            .Where(u => u.Id == id)
            .Select(u => new UserProfile(u.Id, u.Username, u.Email, u.DisplayName))
            .SingleOrDefaultAsync(ct);

    public Task<bool> ExistsAsync(Guid id, CancellationToken ct) => db.Users.AnyAsync(u => u.Id == id, ct);
}
