using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore;
using TasksTeams.Identity.Contracts;
using TasksTeams.Identity.Data;

namespace TasksTeams.Identity.Security;

// Creates the users row the first time a signed-in user calls the API (R-03). Rows made for the three seed users already exist.
// The Identity module owns the users table, so this lives here and nothing outside the module knows about it.
internal sealed class UserProvisioningMiddleware(RequestDelegate next)
{
    private static readonly ConcurrentDictionary<Guid, bool> Known = new();

    public async Task InvokeAsync(HttpContext context, IdentityDbContext db, ICurrentUser user)
    {
        if (context.User.Identity?.IsAuthenticated == true && user.Id != Guid.Empty && !Known.ContainsKey(user.Id))
        {
            var username = Truncate(user.Username, 100);
            var email = user.Email ?? $"{user.Id}@users.invalid";
            var displayName = Truncate(user.DisplayName ?? user.Username, 120);
            await db.Database.ExecuteSqlAsync(
                $"""
                 INSERT INTO identity.users (id, username, email, display_name)
                 VALUES ({user.Id}, {username}, {email}, {displayName})
                 ON CONFLICT DO NOTHING
                 """, context.RequestAborted);
            Known[user.Id] = true;
        }
        await next(context);
    }

    private static string Truncate(string value, int length) => value.Length <= length ? value : value[..length];
}
