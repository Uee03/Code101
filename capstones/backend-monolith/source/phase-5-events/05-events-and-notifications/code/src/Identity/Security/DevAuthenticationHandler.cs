using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace TasksTeams.Identity.Security;

// A stand-in for real sign-in, used only in chapters 2 and 3. The header X-Dev-User picks alice (default), bob or carol,
// with the same ids, roles and scopes the Keycloak realm gives them. Chapter 4 replaces it with real token validation.
// IdentityModule refuses to register it outside the Development environment.
internal sealed class DevAuthenticationHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger,
    UrlEncoder encoder) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "Dev";

    private sealed record DevUser(string Id, string Email, string DisplayName, string Role);

    private static readonly Dictionary<string, DevUser> Users = new()
    {
        ["alice"] = new("a11ce000-0000-4000-8000-000000000001", "alice@tasksteams.test", "Alice Admin", "admin"),
        ["bob"] = new("b0b00000-0000-4000-8000-000000000002", "bob@tasksteams.test", "Bob Member", "member"),
        ["carol"] = new("ca401000-0000-4000-8000-000000000003", "carol@tasksteams.test", "Carol Member", "member"),
    };

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var name = Request.Headers["X-Dev-User"].FirstOrDefault() ?? "alice";
        if (!Users.TryGetValue(name, out var user))
        {
            return Task.FromResult(AuthenticateResult.Fail("Unknown dev user."));
        }
        var identity = new ClaimsIdentity(
        [
            new Claim("sub", user.Id),
            new Claim("preferred_username", name),
            new Claim("email", user.Email),
            new Claim("name", user.DisplayName),
            new Claim("scope", "openid tasks:read tasks:write tasks:admin"),
            new Claim("realm_access", $$"""{"roles":["{{user.Role}}"]}""", "JSON"),
        ], SchemeName);
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName);
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
