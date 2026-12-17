---
track: capstone
level: 301
phase: 4
phase_name: identity
lesson: 04
title: "Identity and authorization: Keycloak tokens, policies and team scoping"
time: 120 min
prerequisites: [capstone-backend-monolith-03, capstone-platform-03]
versions: { dotnet_sdk: "11.0.100", jwtbearer: "11.0.0", keycloak: "26.8.2", owasp_api_top10: "2023" }
verified: 2026-12-07 on Windows 11
source: capstones/backend-monolith/source/phase-4-identity/04-identity-and-authorization/
assets: []
---

# 04. Identity and authorization: Keycloak tokens, policies and team scoping


## What you will be able to do
By the end of this lesson you will be able to:
- **explain** the three layers of authorization of this API (token, policy, object) and which module owns each;
- **write** JWT bearer validation for the Keycloak realm with the exact issuer, audience and algorithm rules of the platform;
- **add** user provisioning, rate limits, security headers and CORS as a thin pipeline in the Host;
- **predict** 401, 403 or 404 for a request, and **prove** with a test that only the Identity module reads claims.

## Recap
1. What does `Decide(isAdmin, level)` return for a non-member who is not an admin? <details><summary>Answer</summary>`NotFound`: strangers get 404 so ids cannot be probed.</details>
2. Which class turns claims into an `ICurrentUser`? <details><summary>Answer</summary>`CurrentUser.From(ClaimsPrincipal)` in the Identity module (chapter 2).</details>
3. Why was the `Dev` sign-in guarded by the environment name? <details><summary>Answer</summary>It trusts a header, so it must never run outside local development.</details>

> **Identity provider:** Keycloak is the default; Authentik is an alternative: see [IDENTITY-PROVIDERS.md](../../../IDENTITY-PROVIDERS.md), sections 4 and 6.

## Why it matters
A building has three kinds of check. The front door asks "is your badge real, from our company and not expired?" (**authentication**). A sign on each corridor says "badge holders with the *finance* sticker only" (**role and scope**). The office door asks "is this *your* department's room?" (**object-level**). The platform contract demands all three, and they sit in three different places in a modular monolith: the Host pipeline and the Identity module do the first two; every module does the third for its own objects. This chapter completes the first two and shows why nobody but Identity may read a token.

## What you will build
- **Identity:** `JwtSetup` (Keycloak token validation), `ProblemAuthorizationHandler` (403 as a problem that names the missing scope or role), `UserProvisioningMiddleware` (a `users` row for every new Keycloak user), and the module entry that picks `Jwt` (default) or `Dev`.
- **Host:** `RateLimitMiddleware` (`RateLimit-*` headers, 429), `SecurityHeadersMiddleware`, CORS for the two web clients, the pipeline order, and `appsettings.json` with the platform's setting names.
- **Tests:** one architecture rule: only Identity may use `System.Security.Claims`.

Expected state at the end: the conformance script prints `16 passed, 2 failed`. The two failures are the checks that need `GET /v1/audit-log`, which chapter 5 adds.

## Before you start
- **Previous work:** chapter 03 finished, so `monolith` builds, `dotnet test` passes and the conformance script printed `14 passed, 4 failed`. If you skipped it, copy the finished chapter 03 project into `monolith` (PowerShell; replace `<repo>` with your clone of https://github.com/Uee03/Code101, for example `C:\code\Code101`; see the [README, section 2](../../README.md#2-get-the-code)):
  ```powershell
  New-Item -ItemType Directory -Force monolith | Out-Null
  Copy-Item -Recurse -Force "<repo>\capstones\backend-monolith\source\phase-3-tasks\03-tasks-module\code\*" monolith\
  ```
  macOS and Linux: `mkdir -p monolith && cp -R "<repo>/capstones/backend-monolith/source/phase-3-tasks/03-tasks-module/code/." monolith/`. Then, in `monolith`, create `.env` (`Copy-Item .env.example .env`; macOS and Linux `cp .env.example .env`).
- **Where you work:** the folder `monolith` (the realm file and the scripts are already in it from chapter 02). Shell: PowerShell on Windows; macOS and Linux use the same commands with `curl` instead of `curl.exe` and `python3` instead of `python`.
- **Tools** ([README, section 1](../../README.md#1-what-to-install)): .NET SDK 11.0.x (`dotnet --version` starts with `11.0`), Docker Desktop with the engine running (`docker info` prints a `Server:` section), Python 3.10 or newer (`python --version`; macOS and Linux `python3 --version`).
- **Ports:** 5432, 8180 and 8000 free apart from your own stack.
- **Time:** about 120 minutes; break after Step 3 (tokens work), resume at Step 4.
- **Source pack (optional):** every new or changed file is shown in full; unchanged ones are not repeated. The finished code, the exercise starter and the solution are in the repository under `capstones/backend-monolith/source/phase-4-identity/04-identity-and-authorization/`.
- **Recommended reading, not required:** [platform chapter 03, Identity with Keycloak](../../../platform/tutorials/phase-3-identity/03-keycloak-identity.md).

New terms (see the [glossary](../../GLOSSARY.md)): **bearer token**, **JWT**, **issuer**, **audience**, **JWKS**, **scope**, **realm role**, **fixed-window rate limit**, **CORS**, **provisioning**.

## Steps
In `monolith`, create the one new folder of this chapter. Windows PowerShell: `New-Item -ItemType Directory -Force src/Host/Middleware | Out-Null`; macOS and Linux: `mkdir -p src/Host/Middleware`. Expected: no output.

### Step 1. Token validation
**File: `src/Identity/Security/JwtSetup.cs`**
```csharp
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using TasksTeams.BuildingBlocks.Problems;

namespace TasksTeams.Identity.Security;

internal sealed class AuthOptions
{
    public string Issuer { get; init; } = "";
    public string MetadataAddress { get; init; } = "";
    public string Audience { get; init; } = "tasks-api";
    public bool RequireHttpsMetadata { get; init; } = true;
}

internal static class JwtSetup
{
    // Validates Keycloak access tokens: signature (keys fetched and cached from the discovery document), issuer, audience, lifetime.
    public static IServiceCollection AddKeycloakJwt(this IServiceCollection services, IConfiguration configuration)
    {
        var auth = configuration.GetSection("Auth").Get<AuthOptions>() ?? new AuthOptions();
        if (auth.Issuer.Length == 0 || auth.MetadataAddress.Length == 0)
        {
            throw new InvalidOperationException("Auth:Issuer and Auth:MetadataAddress are required when Auth:Mode is Jwt.");
        }
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
        {
            options.MetadataAddress = auth.MetadataAddress;
            options.RequireHttpsMetadata = auth.RequireHttpsMetadata;
            options.MapInboundClaims = false;
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = auth.Issuer,
                ValidateAudience = true,
                ValidAudience = auth.Audience,
                ValidateLifetime = true,
                RequireExpirationTime = true,
                ClockSkew = TimeSpan.FromSeconds(30),
                RequireSignedTokens = true,
                ValidateIssuerSigningKey = true,
                ValidAlgorithms = [SecurityAlgorithms.RsaSha256],
            };
            options.Events = new JwtBearerEvents
            {
                // JwtBearer also trusts the issuer written in the discovery document. We want exactly the configured one.
                OnTokenValidated = context =>
                {
                    if (context.Principal?.FindFirstValue("iss") != auth.Issuer)
                    {
                        context.Fail("The token issuer is not the configured issuer.");
                    }
                    return Task.CompletedTask;
                },
                // Logs why a token was refused (expired, wrong audience, ...) by exception type only; never the token itself.
                OnAuthenticationFailed = context =>
                {
                    context.HttpContext.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("TasksTeams.Identity.Auth")
                        .LogWarning("Access token rejected: {Reason}", context.Exception.GetType().Name);
                    return Task.CompletedTask;
                },
                OnChallenge = async context =>
                {
                    context.HandleResponse();
                    var invalid = context.AuthenticateFailure is not null;
                    context.Response.Headers.WWWAuthenticate = invalid
                        ? "Bearer realm=\"tasksteams\", error=\"invalid_token\""
                        : "Bearer realm=\"tasksteams\"";
                    await ProblemResponses.WriteAsync(context.HttpContext, StatusCodes.Status401Unauthorized,
                        invalid ? "The access token is invalid or has expired." : "A bearer access token is required.");
                },
            };
        });
        return services;
    }
}
```
A **JWT** (JSON Web Token) is three base64 parts: header, claims, signature. Keycloak signs it with a private key; the API only holds the matching **public** keys, published in a **JWKS** document that the discovery document points to (`MetadataAddress`). The first request downloads and caches the keys. The rules, in order of the platform TDD: sign check with `RS256` only (never `none`), the `iss` claim must equal `Auth:Issuer` **exactly** (`OnTokenValidated` re-checks it because JwtBearer would also accept the issuer from the discovery document, which is a different address inside Docker), the `aud` claim must contain `tasks-api`, and `exp` is required, with 30 seconds of clock skew. `MapInboundClaims = false` keeps the claim names Keycloak sends (`sub`, `realm_access`) instead of renaming them to long .NET URIs. The log line records only the **type** of the failure, never the token.

**File: `src/Identity/Security/ProblemAuthorizationHandler.cs`**
```csharp
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using TasksTeams.BuildingBlocks.Problems;

namespace TasksTeams.Identity.Security;

// Writes the 403 as a problem that says which scope or role was missing. A 401 is left to the default handler,
// which asks the JWT scheme to challenge (see OnChallenge in JwtSetup).
internal sealed class ProblemAuthorizationHandler(ILogger<ProblemAuthorizationHandler> logger) : IAuthorizationMiddlewareResultHandler
{
    private readonly AuthorizationMiddlewareResultHandler _default = new();

    public async Task HandleAsync(RequestDelegate next, HttpContext context, AuthorizationPolicy policy,
        PolicyAuthorizationResult result)
    {
        if (result.Forbidden)
        {
            var reason = result.AuthorizationFailure?.FailureReasons.FirstOrDefault()?.Message
                         ?? "You are not allowed to do this.";
            logger.LogWarning("Access denied for user {UserId} on {Method} {Path}: {Reason}",
                context.User.FindFirstValue("sub"), context.Request.Method, context.Request.Path.Value, reason);
            await ProblemResponses.WriteAsync(context, StatusCodes.Status403Forbidden, reason);
            return;
        }
        await _default.HandleAsync(next, context, policy, result);
    }
}
```
**401 versus 403.** 401 means "I do not know who you are" (no token, a bad one, an expired one); the response says how to authenticate (`WWW-Authenticate: Bearer`). 403 means "I know who you are and you may not": here the reason names the missing scope or role (`The 'admin' role is required.`) and the refusal is logged with the user id.

**File: `src/Identity/Security/UserProvisioningMiddleware.cs`**
```csharp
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
```
**Provisioning** means creating our own row for a person Keycloak already knows. The `sub` claim is the primary key of `identity.users`; no lookup table is needed. Other modules never see this code: they ask `IIdentityApi.ExistsAsync` and `GetUsersAsync` and rely on the row being there. The static dictionary only avoids an `INSERT` on every request; `ON CONFLICT DO NOTHING` makes the insert safe if two requests race.

**File: `src/Identity/IdentityModule.cs`** (replaces the chapter 2 file)
```csharp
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
```
The default is now `Jwt`: forgetting to set the mode gives the **safe** behaviour. A misspelled mode stops start-up.

### Step 2. The Host pipeline: rate limit and headers
**File: `src/Host/Middleware/RateLimitMiddleware.cs`**
```csharp
using System.Collections.Concurrent;
using System.Security.Claims;
using Microsoft.Extensions.Options;
using TasksTeams.BuildingBlocks.Problems;

namespace TasksTeams.Host.Middleware;

public sealed class RateLimitOptions
{
    public int AuthenticatedLimit { get; init; } = 100;
    public int AnonymousLimit { get; init; } = 30;
    public int WindowSeconds { get; init; } = 60;
}

// A fixed-window limiter: 100 requests per 60 seconds per signed-in user, 30 per client address when anonymous (R-14).
// ASP.NET Core also ships a limiter (AddRateLimiter), but it cannot tell us how many requests are left or when the
// window ends, and the contract wants RateLimit-Limit, RateLimit-Remaining and RateLimit-Reset on every response.
// The counters live in memory, so with several API instances each one counts separately; use a shared store then.
public sealed class RateLimitMiddleware(RequestDelegate next, IOptions<RateLimitOptions> options,
    ILogger<RateLimitMiddleware> logger, TimeProvider time)
{
    private sealed class Window(DateTimeOffset start)
    {
        public DateTimeOffset Start = start;
        public int Count;
    }

    private readonly RateLimitOptions _options = options.Value;
    private readonly ConcurrentDictionary<string, Window> _windows = new();
    private long _requests;

    public async Task InvokeAsync(HttpContext context)
    {
        if (context.Request.Path.StartsWithSegments("/health"))
        {
            await next(context);
            return;
        }
        var subject = context.User.FindFirstValue("sub");
        var key = subject is null ? $"ip:{context.Connection.RemoteIpAddress}" : $"user:{subject}";
        var limit = subject is null ? _options.AnonymousLimit : _options.AuthenticatedLimit;
        var span = TimeSpan.FromSeconds(_options.WindowSeconds);
        var now = time.GetUtcNow();
        SweepSometimes(now, span);

        var window = _windows.GetOrAdd(key, _ => new Window(now));
        int count;
        DateTimeOffset start;
        lock (window)
        {
            if (now - window.Start >= span)
            {
                window.Start = now;
                window.Count = 0;
            }
            count = ++window.Count;
            start = window.Start;
        }
        var reset = Math.Max(1, (int)Math.Ceiling((start + span - now).TotalSeconds));
        var remaining = Math.Max(0, limit - count);
        context.Response.OnStarting(() =>
        {
            var headers = context.Response.Headers;
            headers["RateLimit-Limit"] = limit.ToString();
            headers["RateLimit-Remaining"] = remaining.ToString();
            headers["RateLimit-Reset"] = reset.ToString();
            if (count > limit)
            {
                headers.RetryAfter = reset.ToString();
            }
            return Task.CompletedTask;
        });

        if (count > limit)
        {
            logger.LogWarning("Rate limit exceeded for {Key} on {Method} {Path}", key, context.Request.Method, context.Request.Path);
            await ProblemResponses.WriteAsync(context, StatusCodes.Status429TooManyRequests,
                $"Too many requests. Try again in {reset} seconds.");
            return;
        }
        await next(context);
    }

    // Forget windows that ended long ago, so one-off visitors do not fill the dictionary forever.
    private void SweepSometimes(DateTimeOffset now, TimeSpan span)
    {
        if (Interlocked.Increment(ref _requests) % 1000 != 0)
        {
            return;
        }
        foreach (var (key, window) in _windows)
        {
            if (now - window.Start > span * 2)
            {
                _windows.TryRemove(key, out _);
            }
        }
    }
}
```
A **fixed-window rate limit** counts requests per caller per time window. This limiter sits in the Host **after** authentication (so it can count per user) and **before** authorization (so even refused requests count and a flood of 403s cannot hide). It keeps its counters in memory: with several instances each counts alone. `/health` is exempt so probes never burn a budget. Why not ASP.NET Core's built-in limiter? It cannot tell us how many requests remain, and the contract wants `RateLimit-Remaining` on every answer.

**File: `src/Host/Middleware/SecurityHeadersMiddleware.cs`**
```csharp
namespace TasksTeams.Host.Middleware;

// Adds the browser-facing protections to every response, including errors (OnStarting runs when the response begins).
public sealed class SecurityHeadersMiddleware(RequestDelegate next)
{
    public Task InvokeAsync(HttpContext context)
    {
        context.Response.OnStarting(() =>
        {
            var headers = context.Response.Headers;
            headers.XContentTypeOptions = "nosniff";
            headers.XFrameOptions = "DENY";
            headers.ContentSecurityPolicy = "default-src 'none'; frame-ancestors 'none'";
            headers["Referrer-Policy"] = "no-referrer";
            headers.CacheControl = "no-store";
            if (context.Request.IsHttps)
            {
                headers.StrictTransportSecurity = "max-age=31536000; includeSubDomains";
            }
            return Task.CompletedTask;
        });
        return next(context);
    }
}
```
An API returns JSON, not pages, so the policy is strict: no content may load (`default-src 'none'`), no framing, no sniffing, no referrer, no caching of answers that hold personal data.

**File: `src/Host/Program.cs`** (replaces the chapter 2 file)
```csharp
using System.Text.Json.Serialization;
using FastEndpoints;
using TasksTeams.BuildingBlocks.Data;
using TasksTeams.BuildingBlocks.Problems;
using TasksTeams.Host.Middleware;
using TasksTeams.Host.Problems;
using TasksTeams.Identity;
using TasksTeams.Notifications;
using TasksTeams.Tasks;
using TasksTeams.Teams;

var builder = WebApplication.CreateBuilder(args);

// Logs as one JSON object per line, easy for a log collector to read.
builder.Logging.ClearProviders();
builder.Logging.AddJsonConsole();

// Limits that stop one client from using all the server's memory or connections (OWASP API4).
builder.WebHost.ConfigureKestrel(kestrel =>
{
    kestrel.AddServerHeader = false;
    kestrel.Limits.MaxRequestBodySize = 1_048_576;
    kestrel.Limits.MaxRequestHeadersTotalSize = 32 * 1024;
    kestrel.Limits.RequestHeadersTimeout = TimeSpan.FromSeconds(15);
});

// Shared services first: the database and the migrator, which must finish before anything else starts.
builder.Services.AddBuildingBlocks(builder.Configuration);

// Each module registers itself with one call. The Host never reaches into a module's internals.
builder.Services.AddIdentityModule(builder.Configuration, builder.Environment)
    .AddTeamsModule()
    .AddTasksModule()
    .AddNotificationsModule();

builder.Services.Configure<RateLimitOptions>(builder.Configuration.GetSection("RateLimit"));
builder.Services.AddSingleton(TimeProvider.System);

// Only the two local web clients may call the API from a browser.
builder.Services.AddCors(cors => cors.AddDefaultPolicy(policy => policy
    .WithOrigins(builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? [])
    .WithMethods("GET", "POST", "PUT", "PATCH", "DELETE")
    .WithHeaders("Authorization", "Content-Type", "If-Match", "If-None-Match", "Idempotency-Key")
    .WithExposedHeaders("ETag", "Location", "RateLimit-Limit", "RateLimit-Remaining", "RateLimit-Reset", "Retry-After",
        "Idempotent-Replayed")));

// FastEndpoints scans these assemblies for endpoint classes: the Host's own and one per module.
builder.Services.AddFastEndpoints(options => options.Assemblies =
[
    typeof(Program).Assembly,
    IdentityModule.Assembly,
    TeamsModule.Assembly,
    TasksModule.Assembly,
    NotificationsModule.Assembly,
]);
builder.Services.AddExceptionHandler<ProblemExceptionHandler>();
builder.Services.AddProblemDetails();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages(ProblemResponses.WriteStatusCodeAsync);
app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseCors();
app.UseAuthentication();
app.UseMiddleware<RateLimitMiddleware>();
app.UseAuthorization();
app.UseUserProvisioning();
app.UseFastEndpoints(config =>
{
    config.Errors.StatusCode = StatusCodes.Status422UnprocessableEntity;
    config.Errors.ContentType = "application/problem+json";
    config.Errors.ResponseBuilder = ValidationProblems.Build;
    config.Serializer.Options.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
});

app.Run();
```
The pipeline order is the design: errors first (so everything below is wrapped), security headers, CORS, **who are you** (`UseAuthentication`), **how often** (rate limit), **may you** (`UseAuthorization`), **make sure we know you** (provisioning), then the endpoints. CORS allows only the two local origins, never `*` (OWASP API8).

**File: `src/Host/appsettings.json`** (replaces the chapter 2 file)
```json
{
  "Urls": "http://127.0.0.1:8000",
  "ConnectionStrings": {
    "App": "Host=127.0.0.1;Port=5432;Database=tasksteams;Username=tasks_app;Password=tasks_app_local_only;Timeout=5",
    "Migrations": "Host=127.0.0.1;Port=5432;Database=tasksteams;Username=tasks_admin;Password=tasks_admin_local_only;Timeout=5"
  },
  "Database": {
    "RunMigrations": true,
    "Seed": true
  },
  "Auth": {
    "Mode": "Jwt",
    "Issuer": "http://localhost:8180/realms/tasksteams",
    "MetadataAddress": "http://127.0.0.1:8180/realms/tasksteams/.well-known/openid-configuration",
    "Audience": "tasks-api",
    "RequireHttpsMetadata": false
  },
  "RateLimit": {
    "AuthenticatedLimit": 100,
    "AnonymousLimit": 30,
    "WindowSeconds": 60
  },
  "Cors": {
    "Origins": [ "http://localhost:4200", "http://localhost:5173" ]
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning",
      "Microsoft.AspNetCore.DataProtection": "Error",
      "Microsoft.EntityFrameworkCore": "Warning"
    }
  },
  "AllowedHosts": "localhost;127.0.0.1"
}
```
These setting names are **exactly** those of the other backends (`Auth:Issuer`, `Auth:MetadataAddress`, `Auth:Audience`, `Auth:RequireHttpsMetadata`, `RateLimit:*`, `Cors:Origins`), so the same environment variables (`Auth__Issuer` and so on) configure any of them. The issuer is `http://localhost:8180/...` (what appears in the token) while the metadata is fetched from `127.0.0.1:8180` (inside Docker it will be `http://keycloak:8080/...`): the two differ on purpose. `RequireHttpsMetadata` is `false` **only** because the local Keycloak speaks http.

### Step 3. The rule that only Identity reads claims
**File: `tests/ArchitectureTests/AuthorizationRulesTests.cs`**
```csharp
using NetArchTest.Rules;
using TasksTeams.Notifications;
using TasksTeams.Tasks;
using TasksTeams.Teams;

namespace TasksTeams.ArchitectureTests;

// Authorization rules as tests. Only the Identity module turns a token into a user; every other module receives an ICurrentUser.
// If a Teams or Tasks endpoint read claims itself, two modules would interpret the token in two ways.
public sealed class AuthorizationRulesTests
{
    [Fact]
    public void Only_the_identity_module_reads_claims()
    {
        foreach (var module in new[] { TeamsModule.Assembly, TasksModule.Assembly, NotificationsModule.Assembly })
        {
            var result = Types.InAssembly(module)
                .That().AreClasses().Or().AreInterfaces()
                .ShouldNot().HaveDependencyOnAny("System.Security.Claims", "Microsoft.AspNetCore.Authentication")
                .GetResult();
            Assert.True(result.IsSuccessful,
                $"{module.GetName().Name} reads claims or authentication types: {string.Join(", ", result.FailingTypeNames ?? [])}");
        }
    }
}
```
No other file changes. The Keycloak realm and the scripts were copied in chapter 2.

## Run it
Folder: `monolith`. Shell: PowerShell on Windows (macOS and Linux: `curl` instead of `curl.exe`, `python3` instead of `python`).

1. Start Postgres and Keycloak (if they are not up), run the tests and start the Host. The Host keeps running and uses this terminal; leave it open:
   ```powershell
   docker compose -p monolith up -d --wait
   dotnet test
   dotnet run --project src/Host
   ```
2. Open a **second** terminal, `cd` into `monolith`, and run the calls one after the other. `--as` asks Keycloak for a token for that user first (the scripts use the realm's fake local passwords):
   ```powershell
   curl.exe -s http://127.0.0.1:8000/health
   curl.exe -s -i http://127.0.0.1:8000/v1/me
   python scripts/call.py --token abc.def.ghi GET /v1/teams
   python scripts/call.py --as alice GET /v1/me
   python scripts/call.py --as bob GET /v1/teams
   python scripts/call.py --as bob POST /v1/teams name=Nope
   python scripts/call.py --as bob GET /v1/teams/7ea00000-0000-4000-8000-0000000000aa
   python scripts/conformance.py
   ```
3. Stop the Host with Ctrl+C. Keep the containers for chapter 5, or remove everything (this deletes the data): `docker compose -p monolith down -v --remove-orphans`.

**Predict before you run.** (1) Which status and headers does the anonymous call show? (2) What does the fake token answer, and what does the log say? (3) Which teams does bob see? (4) What does bob's `POST /v1/teams` answer and which file wrote the sentence? (5) What does the script print at the end?

Expected output (typical): (1) `HTTP/1.1 401 Unauthorized`, `RateLimit-Limit: 30` (anonymous callers get 30 per window), `X-Content-Type-Options: nosniff`, `Cache-Control: no-store`, `WWW-Authenticate: Bearer realm="tasksteams"`. (2) `HTTP 401 Unauthorized`, `WWW-Authenticate: Bearer realm="tasksteams", error="invalid_token"`, detail `The access token is invalid or has expired.`; the Host log shows a warning `Access token rejected: SecurityTokenMalformedException` or a similar exception type, never the token. (3) Alice's `/v1/me` (fourth call) shows `"roles":["admin"]` and the team Platform Team with role `lead`; bob's `/v1/teams` (fifth call) lists "Mobile Team" and "Platform Team" (he is a member of both). (4) `HTTP 403 Forbidden` and the detail `The 'admin' role is required.`, written by `TokenRequirementHandler` (chapter 2) and delivered by `ProblemAuthorizationHandler`. The unknown team gives `HTTP 404 Not Found`. (5) The last line is `16 passed, 2 failed`; the failures are `403 for member on admin route` and `audit log`, both `got 404` because `/v1/audit-log` does not exist yet.

Expected output (typical), the tail of `dotnet build` and `dotnet test`, the health call, alice's `/v1/me` and the conformance lines of this chapter (the other lines pass as in chapter 03):
```text
    0 Error(s)
Passed!  - Failed: 0, Passed: <total>, Skipped: 0, Total: <total>
{"status":"ok","version":"1.0.0","database":"up"}
HTTP 200 OK
{"id":"a11ce000-0000-4000-8000-000000000001","username":"alice","roles":["admin"],...}
PASS  me (alice is admin, RateLimit headers present)
PASS  401 without token (401 problem details with a Bearer challenge)
FAIL  403 for member on admin route: expected HTTP 403, got 404
FAIL  audit log: expected HTTP 200, got 404
16 passed, 2 failed
```

## How it works
1. **Authentication** (is this token real?) is `JwtSetup`. It needs nothing from the database.
2. **Policy** (scope and role) is `TokenRequirementHandler`: the **intersection** of the token's scope and the user's role. Bob's token carries the `tasks:admin` scope from the smoke client but not the `admin` role, so admin routes still refuse him.
3. **Object-level** (is this *your* team?) is `TeamGuard` and `TaskAccess` from chapters 2 and 3, which call the one `Decide` rule.
4. **Provisioning** keeps `identity.users` filled; the `sub` is the id everywhere.
5. **Why only Identity reads claims.** A token can change shape (a new Keycloak mapper, another provider such as Authentik). One module that interprets it means one place to fix. The architecture test makes the rule permanent.
6. **OWASP API Security Top 10 (2023), what this chapter answers.** API1: guards in every module and 404 for strangers. API2: exact issuer, audience, algorithm, expiry; no token in logs. API4: rate limit, body and header limits. API5: policies named in `Identity.Contracts`. API8: security headers, exact CORS origins, `AllowedHosts`, the Dev guard.
7. **Misconception to drop:** "a valid token means the user may do it". A token only says who the caller is and what the *client* was granted. Roles, scopes and membership decide what the *user* may do.

## Try it
Starter in `exercise/starter`, solution in `exercise/solution`.

1. **Guided.** Copy `exercise/starter/src/Host/Middleware/SecurityHeadersMiddleware.cs` over yours and fill the `TODO`: send `Permissions-Policy: geolocation=(), camera=(), microphone=()`. Stop the Host (Ctrl+C), start it again with `dotnet run --project src/Host`, and in the second terminal run `curl.exe -s -i http://127.0.0.1:8000/health`. Expected: the response headers include `Permissions-Policy: geolocation=(), camera=(), microphone=()`.
2. **Change.** Stop the Host. Set the limit for this terminal only, then start the Host. Windows PowerShell: `$env:RateLimit__AnonymousLimit = "3"` and then `dotnet run --project src/Host`. macOS and Linux: `RateLimit__AnonymousLimit=3 dotnet run --project src/Host`. In the second terminal call `curl.exe -s -i http://127.0.0.1:8000/v1/me` four times without a token. What do you get on the fourth call, which headers come with it, and is `/health` affected? When you are done, stop the Host and (PowerShell) run `Remove-Item Env:RateLimit__AnonymousLimit` so the limit returns to 30.
3. **Stretch (no single answer).** Two instances of the Host run behind a load balancer. Describe what breaks in `RateLimitMiddleware` and compare three fixes: a shared store (Redis), the proxy's limiter, or sticky sessions. Which numbers would you measure before choosing?

<details><summary>Solution</summary>

**File: `src/Host/Middleware/SecurityHeadersMiddleware.cs`**
```csharp
namespace TasksTeams.Host.Middleware;

// Adds the browser-facing protections to every response, including errors (OnStarting runs when the response begins).
public sealed class SecurityHeadersMiddleware(RequestDelegate next)
{
    public Task InvokeAsync(HttpContext context)
    {
        context.Response.OnStarting(() =>
        {
            var headers = context.Response.Headers;
            headers.XContentTypeOptions = "nosniff";
            headers.XFrameOptions = "DENY";
            headers.ContentSecurityPolicy = "default-src 'none'; frame-ancestors 'none'";
            headers["Referrer-Policy"] = "no-referrer";
            headers["Permissions-Policy"] = "geolocation=(), camera=(), microphone=()";
            headers.CacheControl = "no-store";
            if (context.Request.IsHttps)
            {
                headers.StrictTransportSecurity = "max-age=31536000; includeSubDomains";
            }
            return Task.CompletedTask;
        });
        return next(context);
    }
}
```
For step 2 of "Try it" the fourth anonymous call answers `429 Too Many Requests` with a problem body, `RateLimit-Limit: 3`, `RateLimit-Remaining: 0` and a `Retry-After` header; `/health` is exempt and still answers 200. For the stretch: with two instances a client may send up to twice the limit; a shared store gives exact counts at the cost of a network hop and a new failure mode (what happens when Redis is down: fail open or closed?).

</details>

## Check yourself
1. A token for bob has the scope `tasks:admin`. May he read `GET /v1/audit-log`? <details><summary>Answer</summary>No: `AdminOnly` needs the scope **and** the role `admin`. He gets 403 with "The 'admin' role is required."</details>
2. Why is the issuer compared twice (`ValidIssuer` and `OnTokenValidated`)? <details><summary>Answer</summary>JwtBearer also accepts the issuer announced by the discovery document; inside Docker that address differs from the token's. The extra check demands exactly the configured one.</details>
3. **Find the bug:** a developer adds `User.FindFirst("realm_access")` to a Tasks endpoint "to be quick". Which test fails and what is the better change? <details><summary>Answer</summary>`Only_the_identity_module_reads_claims`. Use `ICurrentUser.Roles` (or add a member to the contract if a fact is missing).</details>
4. Why does the limiter run before `UseAuthorization`? <details><summary>Answer</summary>Refused requests must count too; otherwise a flood of 403s would be free.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| `401` with `error="invalid_token"` for a good-looking token | Wrong issuer (`127.0.0.1` instead of `localhost` in the token request), expired token (5 minutes), or wrong audience | Request the token from `http://localhost:8180/...` as the scripts do; get a fresh one |
| `Auth:Issuer and Auth:MetadataAddress are required when Auth:Mode is Jwt.` (our own message) | A setting is missing or an environment variable has the wrong name (`Auth__Issuer`) | Add it; double underscores for nesting |
| `IDX20803` or "Unable to obtain configuration from ..." (typical message) in the log | The Host cannot reach Keycloak at `MetadataAddress` | `docker compose -p monolith ps`; wait until Keycloak is healthy |
| `403` for a user who "should" be allowed | Scope or role missing; the detail says which | Request the scopes `tasks:read tasks:write tasks:admin` (the scripts do) |
| `404` instead of `403` for a team | The caller is not a member and not an admin: by design | Use alice or a team member |
| `429 Too Many Requests` while testing | More than 100 calls in a minute (30 anonymous) | Wait for `RateLimit-Reset` seconds |
| `Auth:Mode=Dev is allowed only in the Development environment.` (our own message) | `Auth__Mode=Dev` outside `dotnet run` | Use the real mode, or run with the launch profile |

## Best practice
Validate every claim you rely on, trust only the configured issuer, and put identity rules in one module behind a small interface. Source: ASP.NET Core, JWT bearer authentication https://learn.microsoft.com/aspnet/core/security/authentication/ and OWASP API Security Top 10 2023 https://owasp.org/API-Security/editions/2023/en/0x11-t10/.

## Going further
- Platform TDD section 7 draws the same validation as a sequence diagram; compare with the steps of `JwtSetup`.
- If your organisation uses Authentik instead of Keycloak (free choice), [IDENTITY-PROVIDERS.md](../../../IDENTITY-PROVIDERS.md) and the [Authentik guide](../../../../tutorials/authentik/GUIDE.md) show how to switch this Host by configuration only (issuer, audience and metadata address; the lesson's `roles` scope mapping keeps `realm_access.roles` in the token), which is a payoff of keeping claim reading in one module.
- [Design 301 security architecture](../../../../tutorials/design/301-super-hero-to-legendary/phase-5-resilience-and-operations/16-security-architecture.md).

## Summary
- You validated Keycloak tokens with the platform's exact rules and wrote 401 and 403 as problem documents.
- You separated three layers of authorization and named the module that owns each.
- You added provisioning, a rate limiter with `RateLimit-*` headers, security headers and CORS in the Host.
- You turned "only Identity reads claims" into a test.

## Next lesson
05. Events, outbox and the Notifications module: deliver the events, make handlers idempotent, store the audit trail and the notifications, and reach `18 passed, 0 failed`.
