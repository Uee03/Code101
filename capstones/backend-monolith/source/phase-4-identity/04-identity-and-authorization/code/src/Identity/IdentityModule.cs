using System.Reflection;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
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
        services.AddSingleton<IAuthorizationMiddlewareResultHandler, ProblemAuthorizationHandler>();

        switch (configuration["Auth:Mode"] ?? "Jwt")
        {
            case "Jwt":
                services.AddKeycloakJwt(configuration);
                break;
            case "Dev":
                // The stand-in of chapters 2 and 3 is still here for local experiments, but never outside Development.
                if (!environment.IsDevelopment())
                {
                    throw new InvalidOperationException("Auth:Mode=Dev is allowed only in the Development environment.");
                }
                services.AddAuthentication(DevAuthenticationHandler.SchemeName)
                    .AddScheme<AuthenticationSchemeOptions, DevAuthenticationHandler>(DevAuthenticationHandler.SchemeName, _ => { });
                break;
            default:
                throw new InvalidOperationException("Auth:Mode must be Jwt or Dev.");
        }
        return services;
    }

    // Adds the provisioning step to the pipeline: call it after UseAuthorization.
    public static IApplicationBuilder UseUserProvisioning(this IApplicationBuilder app) =>
        app.UseMiddleware<UserProvisioningMiddleware>();
}
