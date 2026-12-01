using Microsoft.AspNetCore.Authorization;
using TasksTeams.Identity.Contracts;

namespace TasksTeams.Identity.Security;

// What each policy name from Identity.Contracts means. Effective permission is the intersection of scope and role.
internal static class AccessPolicyRegistration
{
    public static void Add(AuthorizationOptions options)
    {
        options.AddPolicy(AccessPolicies.Read, p => p.RequireAuthenticatedUser().AddRequirements(new TokenRequirement("tasks:read")));
        options.AddPolicy(AccessPolicies.Write, p => p.RequireAuthenticatedUser().AddRequirements(new TokenRequirement("tasks:write")));
        options.AddPolicy(AccessPolicies.AdminWrite,
            p => p.RequireAuthenticatedUser().AddRequirements(new TokenRequirement("tasks:write", "admin")));
        options.AddPolicy(AccessPolicies.AdminOnly,
            p => p.RequireAuthenticatedUser().AddRequirements(new TokenRequirement("tasks:admin", "admin")));
    }
}

internal sealed record TokenRequirement(string Scope, string? Role = null) : IAuthorizationRequirement;

internal sealed class TokenRequirementHandler : AuthorizationHandler<TokenRequirement>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, TokenRequirement requirement)
    {
        var user = CurrentUser.From(context.User);
        if (!user.Scopes.Contains(requirement.Scope))
        {
            context.Fail(new AuthorizationFailureReason(this, $"The scope '{requirement.Scope}' is required."));
        }
        else if (requirement.Role is not null && !user.Roles.Contains(requirement.Role))
        {
            context.Fail(new AuthorizationFailureReason(this, $"The '{requirement.Role}' role is required."));
        }
        else
        {
            context.Succeed(requirement);
        }
        return Task.CompletedTask;
    }
}
