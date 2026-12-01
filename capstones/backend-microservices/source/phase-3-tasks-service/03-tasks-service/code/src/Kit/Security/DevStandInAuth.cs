using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace Code101.Kit;

// A STAND-IN for sign-in, used only in chapters 2 and 3 so the services can be tried before Keycloak is wired in (chapter 4).
// It trusts a header, which anyone can forge: it must never run in a real system, and chapter 4 deletes it.
public sealed class DevStandInHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string Scheme = "DevStandIn";
    public const string Header = "X-Dev-User";

    // The same ids as the platform's seed data and Keycloak realm.
    private static readonly Dictionary<string, (string Id, string Name, string Role)> Users = new()
    {
        ["alice"] = ("a11ce000-0000-4000-8000-000000000001", "Alice Admin", "admin"),
        ["bob"] = ("b0b00000-0000-4000-8000-000000000002", "Bob Member", "member"),
        ["carol"] = ("ca401000-0000-4000-8000-000000000003", "Carol Member", "member"),
    };

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(Header, out var values) || !Users.TryGetValue(values.ToString(), out var user))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }
        var username = values.ToString();
        var claims = new[]
        {
            new Claim("sub", user.Id),
            new Claim("preferred_username", username),
            new Claim("name", user.Name),
            new Claim("email", $"{username}@tasksteams.test"),
            new Claim("realm_access", $"{{\"roles\":[\"{user.Role}\"]}}"),
            new Claim("scope", "openid tasks:read tasks:write tasks:admin"),
        };
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(new ClaimsIdentity(claims, Scheme)), Scheme);
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }

    protected override async Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.Headers.WWWAuthenticate = "Bearer realm=\"tasksteams\"";
        await ProblemResponses.WriteAsync(Context, StatusCodes.Status401Unauthorized,
            "A sign-in is required. Chapters 2 and 3 accept the header X-Dev-User: alice, bob or carol.");
    }
}

public static class DevStandInSetup
{
    public static IServiceCollection AddDevStandIn(this IServiceCollection services)
    {
        services.AddAuthentication(DevStandInHandler.Scheme)
            .AddScheme<AuthenticationSchemeOptions, DevStandInHandler>(DevStandInHandler.Scheme, null);
        return services;
    }
}
