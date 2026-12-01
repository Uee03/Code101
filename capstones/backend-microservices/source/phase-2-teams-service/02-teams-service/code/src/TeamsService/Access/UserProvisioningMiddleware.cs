using System.Collections.Concurrent;
using Code101.Kit;
using Code101.TeamsService.Data;
using Microsoft.EntityFrameworkCore;

namespace Code101.TeamsService.Access;

// Creates the users row the first time a signed-in user calls the API. Rows made for the three seed users already exist.
// The identity provider owns who a user is; this service keeps the small copy that memberships point at.
public sealed class UserProvisioningMiddleware(RequestDelegate next)
{
    private static readonly ConcurrentDictionary<Guid, bool> Known = new();

    public async Task InvokeAsync(HttpContext context, TeamsDbContext db, CurrentUser user)
    {
        if (context.User.Identity?.IsAuthenticated == true && user.Id != Guid.Empty && !Known.ContainsKey(user.Id))
        {
            var username = Truncate(user.Username, 100);
            var email = user.Email ?? $"{user.Id}@users.invalid";
            var displayName = Truncate(user.DisplayName ?? user.Username, 120);
            await db.Database.ExecuteSqlAsync(
                $"""
                 INSERT INTO users (id, username, email, display_name)
                 VALUES ({user.Id}, {username}, {email}, {displayName})
                 ON CONFLICT DO NOTHING
                 """, context.RequestAborted);
            Known[user.Id] = true;
        }
        await next(context);
    }

    private static string Truncate(string value, int max) => value.Length <= max ? value : value[..max];
}
