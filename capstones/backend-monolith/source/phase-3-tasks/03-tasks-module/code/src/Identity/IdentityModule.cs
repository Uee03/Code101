using System.Reflection;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TasksTeams.BuildingBlocks.Data;
using TasksTeams.Identity.Contracts;
using TasksTeams.Identity.Data;
using TasksTeams.Identity.Security;

namespace TasksTeams.Identity;

internal static class ModuleInfo
{
    public const string Name = "Identity";
    public const string Schema = "identity";
}

// The public entry of the module: the Host calls it once at start-up. Everything else in this assembly is internal,
// even the endpoint classes: FastEndpoints finds them by scanning the assembly and does not need them to be public.
public static class IdentityModule
{
    public static Assembly Assembly => typeof(IdentityModule).Assembly;

    public static IServiceCollection AddIdentityModule(this IServiceCollection services, IConfiguration configuration,
        IHostEnvironment environment)
    {
        services.AddDbContext<IdentityDbContext>((provider, options) =>
            options.UseNpgsql(provider.GetRequiredService<NpgsqlDataSource>()));
        services.AddScoped<IIdentityApi, IdentityApi>();
        services.AddSingleton(new ModuleMigrations(ModuleInfo.Schema, Assembly));

        // FastEndpoints creates every endpoint once at startup, when there is no request yet, so the user may be missing here.
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser>(provider =>
            CurrentUser.From(provider.GetRequiredService<IHttpContextAccessor>().HttpContext?.User ?? new ClaimsPrincipal()));

        services.AddAuthorization(AccessPolicyRegistration.Add);
        services.AddSingleton<IAuthorizationHandler, TokenRequirementHandler>();

        // Chapter 4 adds the real thing (Keycloak tokens) next to this stand-in and makes it the default.
        if (configuration["Auth:Mode"] != "Dev")
        {
            throw new InvalidOperationException("Until chapter 4 the only sign-in is the stand-in: set Auth:Mode to Dev.");
        }
        if (!environment.IsDevelopment())
        {
            throw new InvalidOperationException("Auth:Mode=Dev is allowed only in the Development environment.");
        }
        services.AddAuthentication(DevAuthenticationHandler.SchemeName)
            .AddScheme<AuthenticationSchemeOptions, DevAuthenticationHandler>(DevAuthenticationHandler.SchemeName, _ => { });
        return services;
    }
}
