---
track: capstone
level: 301
phase: 4
phase_name: identity
lesson: 04
title: "Identity at the edge and between services"
time: 90 min
prerequisites: [capstone-backend-microservices-03, capstone-platform-03]
versions: { dotnet_sdk: "11.0.100", keycloak: "26.8.2", jwtbearer: "11.0.0", yarp: "2.3.0" }
verified: not yet run
source: capstones/backend-microservices/source/phase-4-identity/04-identity/
assets: []
---

# 04. Identity at the edge and between services

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

## What you will be able to do
By the end of this chapter you will be able to:
- Validate Keycloak tokens at the gateway **and** again in every service, and explain why the second check is not redundant.
- Decide what the edge decides (is this a valid token? how many requests?) and what the owner decides (may this user touch this object?).
- Explain how the internal call stays authorized (the caller's token is relayed) and name the two stronger options (service accounts, mTLS).
- Run the platform conformance script against the gateway and read its result.

## Recap
1. (Platform chapter 03) Which four things does a backend check on a token? <details><summary>Answer</summary>Signature (RS256, from the JWKS), issuer, audience <code>tasks-api</code>, expiry.</details>
2. (Chapter 2) What did the stand-in identity forge, and why was it dangerous? <details><summary>Answer</summary>It trusted the <code>X-Dev-User</code> header, which any client can set.</details>
3. (Chapter 3) Which header does <code>TeamsClient</code> relay to teams-service? <details><summary>Answer</summary>The caller's credentials (<code>Authorization</code> now).</details>

> **Identity provider:** Keycloak is the default; Authentik is an alternative: see [IDENTITY-PROVIDERS.md](../../../IDENTITY-PROVIDERS.md), sections 4 and 6.

## Why it matters
A building with a guard at the front door and unlocked doors inside is only as safe as the front door. With services behind a gateway the temptation is to check the token once at the edge and let the services trust whatever arrives. Then one misconfigured network rule, one container on the same network, or one developer port-forwarding a service makes every check disappear. **Zero trust** here means each service checks for itself. The gateway still earns its place: one place for rate limits, CORS, headers and a cheap early "no".

## What you will build
Real sign-in for the whole stack: a Keycloak container with the platform's realm; token validation in `Kit` used by the gateway and both services; the gateway's edge middleware (rate limit with `RateLimit-*` headers, security headers, CORS, 502 to 503 mapping); a call script that gets real tokens. The stand-in identity of chapters 2 and 3 is **deleted**.

```mermaid
sequenceDiagram
    autonumber
    participant C as Client
    participant G as gateway
    participant K as Keycloak
    participant T as tasks-service
    participant E as teams-service
    C->>K: sign in (code with PKCE, or the smoke client in tests)
    K-->>C: access token (5 minutes)
    C->>G: request with Authorization Bearer
    G->>G: signature, iss, aud, exp, RS256; rate limit by sub
    G->>T: the same request, token included
    T->>T: validate again; policy: scope and role
    T->>E: miss in the local copy: GET /internal/... with the same token
    E->>E: validate again; policy tasks:read
    E-->>T: role of the user in the team
    T-->>C: answer (through the gateway)
```

Conformance: with Keycloak in the stack, every one of the 18 checks can run. Expected result, **not yet run**: `18 passed, 0 failed`. Events do not matter for these 18 checks: the replica fills itself through the read-through of chapter 3.

## Before you start
- **Chapter 3 finished** in the folder `microservices` (or start here from `phase-3-tasks-service/03-tasks-service/code` in the clone `code101/Code101/capstones/backend-microservices/source/` or in `packs/backend-microservices.zip`; copy it to `code101/microservices` first).
- **Tools** (README, [section 2](../../README.md#2-what-to-install)): Docker Desktop running (`docker version`), Python 3.10 or newer (`python --version`; `python3` on macOS and Linux) for `scripts/call.py` and `scripts/conformance.py`, the .NET SDK 11.0.100 or newer 11.0.x only for the exercise build check (`dotnet --version`). Host ports 8000, 8180 and 5432 free (one stack of the platform family at a time; README, section 4, table "Ports").
- **Folder:** every command runs in `microservices`.
- **Time:** 90 minutes. Keycloak takes up to a minute to start the first time.
- **Files:** every file is shown in full. The finished code, the exercise starter and the solution are in `code101/Code101/capstones/backend-microservices/source/phase-4-identity/04-identity/`.
- Unchanged from chapter 3 (keep): all of `src/TeamsService` and `src/TasksService` except the three files below, `Kit` files not listed, `db/`, `requests/`, the gateway's route files and `Edge/GatewayHealth.cs`.
- Delete `src/Kit/Security/DevStandInAuth.cs` (Windows: `Remove-Item src\Kit\Security\DevStandInAuth.cs`; macOS and Linux: `rm src/Kit/Security/DevStandInAuth.cs`). Copy the Keycloak realm file byte for byte (the platform capstone chapter 03 explains it); folder `microservices`, with the clone as the sibling folder `Code101`: Windows `mkdir keycloak ; Copy-Item ..\Code101\capstones\platform\source\phase-4-conformance\04-conformance-script\code\keycloak\realm-tasksteams.json keycloak\realm-tasksteams.json`; macOS and Linux `mkdir -p keycloak && cp ../Code101/capstones/platform/source/phase-4-conformance/04-conformance-script/code/keycloak/realm-tasksteams.json keycloak/realm-tasksteams.json`. Check that the copy equals the original: Windows (PowerShell) `Get-FileHash keycloak\realm-tasksteams.json, ..\Code101\capstones\platform\source\phase-4-conformance\04-conformance-script\code\keycloak\realm-tasksteams.json -Algorithm SHA256`; macOS and Linux `shasum -a 256 keycloak/realm-tasksteams.json ../Code101/capstones/platform/source/phase-4-conformance/04-conformance-script/code/keycloak/realm-tasksteams.json`. You see two identical hashes.

New terms (see the [glossary](../../GLOSSARY.md)): **zero trust** (no request is trusted because of where it came from), **token relay** (pass the caller's token on), **service account** (an identity for a program, not a person), **mTLS** (both sides of a connection prove who they are with certificates).

## Steps
### Step 1. Predict
Three requests, all through the gateway: no `Authorization` header; `X-Dev-User: alice` (the old stand-in); a valid token of bob on `GET /v1/audit-log`. Which statuses, and which of the three is decided by the gateway, which by a service? Write them down (checked in Step 6).

### Step 2. Token validation in `Kit`
Kit now needs the JWT package, and `JwtSetup` is the platform's validation in one place for **all** processes. The settings are exactly those of the other backends: `Auth__Issuer` (what `iss` must be: `http://localhost:8180/realms/tasksteams`, the address the *client* uses), `Auth__MetadataAddress` (where the container fetches the keys: `http://keycloak:8080/...`, the address the *container* uses), `Auth__Audience` (`tasks-api`).

**File: `src/Kit/Kit.csproj`**
```xml
<Project Sdk="Microsoft.NET.Sdk">

  <ItemGroup>
    <FrameworkReference Include="Microsoft.AspNetCore.App" />
  </ItemGroup>

  <ItemGroup>
    <Using Include="Microsoft.AspNetCore.Builder" />
    <Using Include="Microsoft.AspNetCore.Hosting" />
    <Using Include="Microsoft.AspNetCore.Http" />
    <Using Include="Microsoft.AspNetCore.Routing" />
    <Using Include="Microsoft.Extensions.Configuration" />
    <Using Include="Microsoft.Extensions.DependencyInjection" />
    <Using Include="Microsoft.Extensions.Hosting" />
    <Using Include="Microsoft.Extensions.Logging" />
  </ItemGroup>

  <ItemGroup>
    <PackageReference Include="Microsoft.AspNetCore.Authentication.JwtBearer" />
    <PackageReference Include="Microsoft.EntityFrameworkCore" />
    <PackageReference Include="Npgsql.EntityFrameworkCore.PostgreSQL" />
    <PackageReference Include="Npgsql.OpenTelemetry" />
    <PackageReference Include="OpenTelemetry.Extensions.Hosting" />
    <PackageReference Include="OpenTelemetry.Exporter.OpenTelemetryProtocol" />
    <PackageReference Include="OpenTelemetry.Instrumentation.AspNetCore" />
    <PackageReference Include="OpenTelemetry.Instrumentation.Http" />
    <PackageReference Include="OpenTelemetry.Instrumentation.Runtime" />
  </ItemGroup>

</Project>
```
**File: `src/Kit/Security/JwtSetup.cs`**: read the validation parameters as a checklist: signed tokens required, **only RS256** (so `alg: none` and a downgrade to a shared-secret algorithm are refused), exact issuer, audience, lifetime with 30 seconds of clock skew. `OnTokenValidated` adds an exact comparison of `iss`, because the library also trusts the issuer written in the discovery document. `OnAuthenticationFailed` logs only the exception *type* (never the token). `OnChallenge` replaces the default empty 401 with a problem details body and `WWW-Authenticate: Bearer`.
```csharp
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

namespace Code101.Kit;

public sealed class AuthOptions
{
    public string Issuer { get; init; } = "";
    public string MetadataAddress { get; init; } = "";
    public string Audience { get; init; } = "tasks-api";
    public bool RequireHttpsMetadata { get; init; } = true;
}

public static class JwtSetup
{
    // Validates Keycloak access tokens: signature (keys fetched and cached from the discovery document), issuer, audience, lifetime.
    // The gateway and every service call this with the same settings, so a request that bypasses the gateway is still checked.
    public static IServiceCollection AddKeycloakJwt(this IServiceCollection services, IConfiguration configuration)
    {
        var auth = configuration.GetSection("Auth").Get<AuthOptions>() ?? new AuthOptions();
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
                    context.HttpContext.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("Code101.Auth")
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

### Step 3. The services use it
Two lines change in each service `Program.cs`: the stand-in registration becomes `AddKeycloakJwt`. Everything else (policies, `CurrentUser`, `TeamAccess`) works unchanged because `CurrentUser` only reads claims, whoever put them there.

**File: `src/TeamsService/Program.cs`**
```csharp
using Code101.Kit;
using Code101.TeamsService.Access;
using Code101.TeamsService.Data;
using Code101.TeamsService.Endpoints;

var builder = WebApplication.CreateBuilder(args);
builder.AddKitDefaults("teams-service");
builder.Services.AddKitData<TeamsDbContext>(builder.Configuration);
// Tokens are validated here again, even though the gateway did it: a request that bypasses the gateway is still checked (ADR-10).
builder.Services.AddKeycloakJwt(builder.Configuration);
builder.Services.AddKitAuthorization();
builder.Services.AddScoped<TeamAccess>();

var app = builder.Build();

app.UseKitDefaults();
app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<UserProvisioningMiddleware>();

app.MapKitHealth();
app.MapPlatform();
app.MapTeams();
app.MapMembers();
app.MapInternal();
app.MapKitAudit<TeamsDbContext>();

app.Run();
```
**File: `src/TasksService/Program.cs`**
```csharp
using Code101.Kit;
using Code101.TasksService.Access;
using Code101.TasksService.Data;
using Code101.TasksService.Endpoints;

var builder = WebApplication.CreateBuilder(args);
builder.AddKitDefaults("tasks-service");
builder.Services.AddKitData<TasksDbContext>(builder.Configuration);
// Tokens are validated here again, even though the gateway did it: a request that bypasses the gateway is still checked (ADR-10).
builder.Services.AddKeycloakJwt(builder.Configuration);
builder.Services.AddKitAuthorization();

// The one synchronous call to another service. Chapter 6 adds the resilience handler here.
builder.Services.AddHttpClient<TeamsClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Services:Teams:BaseUrl"] ?? "http://teams-service:8080");
    client.Timeout = TimeSpan.FromSeconds(5);
});
builder.Services.AddScoped<TeamDirectory>();
builder.Services.AddScoped<TeamAccess>();

var app = builder.Build();

app.UseKitDefaults();
app.UseAuthentication();
app.UseAuthorization();

app.MapKitHealth();
app.MapProjects();
app.MapTasks();
app.MapComments();
app.MapKitAudit<TasksDbContext>();

app.Run();
```
**File: `src/TasksService/Access/TeamsClient.cs`**: the internal call now relays the caller's **token** and nothing else. This is the answer to "how does service A authenticate to service B": *as the user*, with a token B can validate itself. B applies the same policy it applies to any request (`tasks:read`), so even a compromised tasks-service can only ask what that user could ask. The price: a background job with no user has no token to relay (it would need a service account, see below).
```csharp
using System.Net;
using Code101.Kit;

namespace Code101.TasksService.Access;

// The answer of teams-service's internal membership call. This is tasks-service's OWN copy of the shape (the consumer owns it);
// the contract test in chapter 7 checks that teams-service still produces it.
public sealed record MembershipReply(Guid TeamId, string TeamName, Guid UserId, string? Role);

// The only synchronous call tasks-service makes to another service (ADR-09). Chapter 6 adds timeouts, retries, a circuit breaker and a bulkhead to it.
public sealed class TeamsClient(HttpClient http, IHttpContextAccessor accessor)
{
    // Null when the team does not exist (or is being deleted). Otherwise the user's role in it, null when not a member.
    public async Task<MembershipReply?> GetMembershipAsync(Guid teamId, Guid userId, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/internal/teams/{teamId}/members/{userId}");
        // Relay the caller's own token, so the callee authorizes the same user (ADR-10). No second credential exists to leak.
        if (accessor.HttpContext?.Request.Headers.Authorization.ToString() is { Length: > 0 } authorization)
        {
            request.Headers.TryAddWithoutValidation("Authorization", authorization);
        }
        try
        {
            using var response = await http.SendAsync(request, ct);
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<MembershipReply>(ct);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !ct.IsCancellationRequested)
        {
            throw ProblemException.Unavailable("teams-service did not answer in time.");
        }
    }
}
```

### Step 4. The edge: rate limit, headers, errors, CORS
Three small middleware classes in `src/Gateway/Edge`.

**File: `src/Gateway/Edge/RateLimitMiddleware.cs`**: a fixed-window counter, 100 requests per 60 seconds per signed-in user (`sub`), 30 per client address when anonymous. It sets the three `RateLimit-*` headers on **every** response (the conformance check `me` reads them) and answers 429 with `Retry-After`. It lives in memory: with two gateway instances each would count separately, so a real deployment needs a shared store. That is a limit of this design, stated in the TDD.
```csharp
using System.Collections.Concurrent;
using System.Security.Claims;
using Code101.Kit;
using Microsoft.Extensions.Options;

namespace Code101.Gateway;

public sealed class RateLimitOptions
{
    public int AuthenticatedLimit { get; init; } = 100;
    public int AnonymousLimit { get; init; } = 30;
    public int WindowSeconds { get; init; } = 60;
}

// A fixed-window limiter: 100 requests per 60 seconds per signed-in user, 30 per client address when anonymous.
// The contract wants RateLimit-Limit, RateLimit-Remaining and RateLimit-Reset on every response, which the built-in limiter of
// ASP.NET Core cannot report. The counters live in memory, so with several gateway instances each one counts separately:
// a shared store (for example Redis) is needed then. Health endpoints are exempt.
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
**File: `src/Gateway/Edge/SecurityHeadersMiddleware.cs`**
```csharp
namespace Code101.Gateway;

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
**File: `src/Gateway/Edge/UpstreamErrorMiddleware.cs`**: closes the loose end of chapter 1. YARP says 502 (connection refused) or 504 (timeout); the contract wants **503 with `Retry-After`** for "a dependency is unavailable". The middleware changes the status after the proxy ran; the status-code-pages middleware (outermost) then writes the problem details body.
```csharp
namespace Code101.Gateway;

// YARP answers 502 when it cannot connect to a service and 504 when the service takes too long. The contract wants a 503 with
// Retry-After for "a dependency is unavailable"; this middleware turns the two statuses into it. The status-code pages middleware
// (registered earlier) then writes the problem details body.
public sealed class UpstreamErrorMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        await next(context);
        if (!context.Response.HasStarted
            && context.Response.StatusCode is StatusCodes.Status502BadGateway or StatusCodes.Status504GatewayTimeout)
        {
            context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            context.Response.Headers.RetryAfter = "5";
        }
    }
}
```
**File: `src/Gateway/Program.cs`**: the order is the design. Kit defaults (correlation, logging, errors) first; security headers; CORS (a browser preflight must be answered **before** authentication, because it carries no token); authentication; rate limit (after authentication so it can count per user); authorization (the route's policy `authenticated`); the upstream error mapper; then the proxy.
```csharp
using Code101.Gateway;
using Code101.Kit;

var builder = WebApplication.CreateBuilder(args);

// One routes file per service: a chapter that adds a service adds a file and one line here.
builder.Configuration.AddJsonFile("routes.teams.json", optional: false, reloadOnChange: false);
builder.Configuration.AddJsonFile("routes.tasks.json", optional: false, reloadOnChange: false);

builder.AddKitDefaults("gateway");
builder.Services.AddGatewayHealth();

// The edge checks that the token is a valid one (signature, issuer, audience, expiry). What the caller may do is decided
// by the service that owns the data: the gateway does not know teams or tasks.
builder.Services.AddKeycloakJwt(builder.Configuration);
builder.Services.AddAuthorization(options => options.AddPolicy("authenticated", policy => policy.RequireAuthenticatedUser()));
builder.Services.Configure<RateLimitOptions>(builder.Configuration.GetSection("RateLimit"));
builder.Services.AddSingleton(TimeProvider.System);

// Only the two local web clients may call the API from a browser.
builder.Services.AddCors(cors => cors.AddDefaultPolicy(policy => policy
    .WithOrigins(builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? [])
    .WithMethods("GET", "POST", "PUT", "PATCH", "DELETE")
    .WithHeaders("Authorization", "Content-Type", "If-Match", "If-None-Match", "Idempotency-Key", "X-Correlation-Id")
    .WithExposedHeaders("ETag", "Location", "RateLimit-Limit", "RateLimit-Remaining", "RateLimit-Reset", "Retry-After",
        "Idempotent-Replayed", "X-Correlation-Id", "X-Saga-Id")));

builder.Services.AddReverseProxy().LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));

var app = builder.Build();

app.UseKitDefaults();
app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseCors();
app.UseAuthentication();
app.UseMiddleware<RateLimitMiddleware>();
app.UseAuthorization();
app.UseMiddleware<UpstreamErrorMiddleware>();
app.MapKitHealth();
app.MapGatewayHealth();
app.MapReverseProxy();

app.Run();
```
**File: `src/Gateway/appsettings.json`**
```json
{
  "Auth": {
    "Issuer": "http://localhost:8180/realms/tasksteams",
    "MetadataAddress": "http://keycloak:8080/realms/tasksteams/.well-known/openid-configuration",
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
      "Yarp": "Warning"
    }
  },
  "AllowedHosts": "localhost;127.0.0.1"
}
```
`RequireHttpsMetadata: false` is a **local development** setting because Keycloak runs on plain http here; production uses https and the default `true`.

### Step 5. Compose and the call script
**File: `.env.example`** (adds Keycloak's admin login and port)
```text
# Disposable local practice only. Never reuse these values for a real system.
GATEWAY_PORT=8000
TASKS_NETWORK=tasksteams-net
POSTGRES_USER=tasks_admin
POSTGRES_PASSWORD=tasks_admin_local_only
POSTGRES_PORT=5432
TEAMS_DB_PASSWORD=teams_app_local_only
TASKS_DB_PASSWORD=tasks_app_local_only
NOTIFICATIONS_DB_PASSWORD=notifications_app_local_only
KEYCLOAK_ADMIN=kcadmin
KEYCLOAK_ADMIN_PASSWORD=kcadmin_local_only
KEYCLOAK_PORT=8180
```
**File: `docker-compose.yml`**: new are the `keycloak` service (the platform's, with the realm file mounted read-only and imported at first start; its health check asks the management port 9000 from inside the container), the shared `x-auth` block (the same three settings for the gateway and both services; **the issuer is what the client sees, the metadata address is what the container sees**), and `depends_on: keycloak` so the stack is up only when tokens can be validated.
```yaml
name: code101-ms

# Settings every service container shares (a YAML anchor): read-only file system, no capabilities, no new privileges.
x-service: &service
  restart: unless-stopped
  read_only: true
  tmpfs:
    - /tmp
  cap_drop:
    - ALL
  security_opt:
    - no-new-privileges:true
  networks:
    - tasksteams

# Token validation settings shared by the gateway and every service. The issuer is the address the CLIENT uses (localhost:8180);
# the metadata address is where the containers fetch the signing keys (the Keycloak container, port 8080).
x-auth: &auth
  Auth__Issuer: "http://localhost:${KEYCLOAK_PORT:-8180}/realms/tasksteams"
  Auth__MetadataAddress: "http://keycloak:8080/realms/tasksteams/.well-known/openid-configuration"
  Auth__RequireHttpsMetadata: "false"

services:
  db:
    image: postgres:17-alpine
    environment:
      POSTGRES_USER: ${POSTGRES_USER}
      POSTGRES_PASSWORD: ${POSTGRES_PASSWORD}
      TEAMS_DB_PASSWORD: ${TEAMS_DB_PASSWORD}
      TASKS_DB_PASSWORD: ${TASKS_DB_PASSWORD}
      NOTIFICATIONS_DB_PASSWORD: ${NOTIFICATIONS_DB_PASSWORD}
    ports:
      - "127.0.0.1:${POSTGRES_PORT:-5432}:5432"
    volumes:
      - pg_data:/var/lib/postgresql/data
      - ./db/init:/docker-entrypoint-initdb.d:ro
      - ./db:/schemas:ro
    healthcheck:
      test: ["CMD-SHELL", "pg_isready -h 127.0.0.1 -U $$POSTGRES_USER -d postgres"]
      interval: 3s
      timeout: 3s
      retries: 30
      start_period: 5s
    networks:
      - tasksteams

  keycloak:
    image: quay.io/keycloak/keycloak:26.8.2
    command: ["start-dev", "--import-realm"]
    environment:
      KC_BOOTSTRAP_ADMIN_USERNAME: ${KEYCLOAK_ADMIN}
      KC_BOOTSTRAP_ADMIN_PASSWORD: ${KEYCLOAK_ADMIN_PASSWORD}
      KC_HOSTNAME: http://localhost:${KEYCLOAK_PORT:-8180}
      KC_HOSTNAME_BACKCHANNEL_DYNAMIC: "true"
      KC_HEALTH_ENABLED: "true"
    ports:
      - "127.0.0.1:${KEYCLOAK_PORT:-8180}:8080"
    volumes:
      - ./keycloak/realm-tasksteams.json:/opt/keycloak/data/import/realm-tasksteams.json:ro
    healthcheck:
      test: ["CMD", "bash", "-c", "exec 3<>/dev/tcp/127.0.0.1/9000 && printf 'GET /health/ready HTTP/1.1\\r\\nHost: localhost\\r\\nConnection: close\\r\\n\\r\\n' >&3 && grep -q UP <&3"]
      interval: 5s
      timeout: 5s
      retries: 60
      start_period: 30s
    networks:
      - tasksteams

  teams-service:
    <<: *service
    build:
      context: .
      args:
        SERVICE: TeamsService
    image: code101/ms-teams-service:1.0
    environment:
      <<: *auth
      ConnectionStrings__Default: "Host=db;Port=5432;Database=teams;Username=teams_app;Password=${TEAMS_DB_PASSWORD};Timeout=5"
    depends_on:
      db:
        condition: service_healthy
      keycloak:
        condition: service_healthy
    healthcheck:
      test: ["CMD", "wget", "-q", "-O", "/dev/null", "http://127.0.0.1:8080/health/ready"]
      interval: 5s
      timeout: 3s
      retries: 12
      start_period: 5s

  tasks-service:
    <<: *service
    build:
      context: .
      args:
        SERVICE: TasksService
    image: code101/ms-tasks-service:1.0
    environment:
      <<: *auth
      ConnectionStrings__Default: "Host=db;Port=5432;Database=tasks;Username=tasks_app;Password=${TASKS_DB_PASSWORD};Timeout=5"
      Services__Teams__BaseUrl: "http://teams-service:8080"
    depends_on:
      db:
        condition: service_healthy
      keycloak:
        condition: service_healthy
      teams-service:
        condition: service_healthy
    healthcheck:
      test: ["CMD", "wget", "-q", "-O", "/dev/null", "http://127.0.0.1:8080/health/ready"]
      interval: 5s
      timeout: 3s
      retries: 12
      start_period: 5s

  gateway:
    <<: *service
    build:
      context: .
      args:
        SERVICE: Gateway
    image: code101/ms-gateway:1.0
    environment:
      <<: *auth
      Urls: "http://0.0.0.0:8000"
    ports:
      - "127.0.0.1:${GATEWAY_PORT:-8000}:8000"
    depends_on:
      keycloak:
        condition: service_healthy
      teams-service:
        condition: service_healthy
      tasks-service:
        condition: service_healthy
    healthcheck:
      test: ["CMD", "wget", "-q", "-O", "/dev/null", "http://127.0.0.1:8000/health/live"]
      interval: 5s
      timeout: 3s
      retries: 12
      start_period: 5s

networks:
  tasksteams:
    name: ${TASKS_NETWORK:-tasksteams-net}

volumes:
  pg_data:
```
**File: `scripts/call.py`** replaces chapter 2's: `--as alice` now signs in with the realm's **smoke client** (the password grant, allowed only for these fake users and never for an app) and sends a real bearer token; `--token` sends any token you give it (useful to see a forged one fail).
```python
#!/usr/bin/env python3
"""Call the API through the gateway with a real Keycloak access token. Standard library only.

  python scripts/call.py --as alice GET /v1/teams
  python scripts/call.py --as alice POST /v1/teams --body-file requests/new-team.json --key demo-key-0001
  python scripts/call.py --as alice PATCH /v1/teams/<id> --body-file requests/rename-team.json --if-match 1
  python scripts/call.py --token <access token> GET /v1/me

--as signs in as a test user of the realm with the smoke client (password grant: for the fake local users only, never for an app).
--if-match N sends If-Match: "N" and --if-none-match N sends If-None-Match: "N".
Exit code 0 for a status below 400, 1 otherwise.
"""
import argparse
import json
import os
import sys
import urllib.error
import urllib.parse
import urllib.request

BASE_URL = os.environ.get("BASE_URL", "http://127.0.0.1:8000").rstrip("/")
KEYCLOAK_URL = os.environ.get("KEYCLOAK_URL", "http://127.0.0.1:8180")
PASSWORDS = {"alice": "alice-local-fake", "bob": "bob-local-fake", "carol": "carol-local-fake"}
SHOWN = ("Content-Type", "ETag", "Location", "Idempotent-Replayed", "RateLimit-Remaining", "X-Correlation-Id", "X-Saga-Id", "Retry-After")


def token_for(username):
    form = urllib.parse.urlencode({
        "grant_type": "password",
        "client_id": "tasks-smoke",
        "username": username,
        "password": PASSWORDS[username],
        "scope": "openid tasks:read tasks:write tasks:admin",
    }).encode()
    url = f"{KEYCLOAK_URL}/realms/tasksteams/protocol/openid-connect/token"
    request = urllib.request.Request(url, data=form, headers={"Content-Type": "application/x-www-form-urlencoded"})
    with urllib.request.urlopen(request, timeout=15) as response:
        return json.load(response)["access_token"]


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("method")
    parser.add_argument("path")
    parser.add_argument("--as", dest="user", choices=sorted(PASSWORDS), help="test user: alice (admin), bob or carol")
    parser.add_argument("--token", help="an access token to send as it is")
    parser.add_argument("--body", help="request body as a JSON string")
    parser.add_argument("--body-file", help="request body from a file")
    parser.add_argument("--if-match", help="version number to send as If-Match")
    parser.add_argument("--if-none-match", help="version number to send as If-None-Match")
    parser.add_argument("--key", help="value for the Idempotency-Key header")
    parser.add_argument("-H", "--header", action="append", default=[], help='extra header, for example "X-Correlation-Id: demo-1"')
    args = parser.parse_args()

    headers = {"Accept": "application/json"}
    token = args.token or (token_for(args.user) if args.user else None)
    if token:
        headers["Authorization"] = f"Bearer {token}"
    if args.if_match:
        headers["If-Match"] = f'"{args.if_match}"'
    if args.if_none_match:
        headers["If-None-Match"] = f'"{args.if_none_match}"'
    if args.key:
        headers["Idempotency-Key"] = args.key
    for line in args.header:
        name, _, value = line.partition(":")
        headers[name.strip()] = value.strip()
    text = args.body
    if args.body_file:
        with open(args.body_file, encoding="utf-8") as handle:
            text = handle.read()
    data = None
    if text is not None:
        data = text.encode("utf-8")
        headers.setdefault("Content-Type", "application/json")

    request = urllib.request.Request(BASE_URL + args.path, data=data, headers=headers, method=args.method.upper())
    try:
        with urllib.request.urlopen(request, timeout=15) as response:
            status, reason, received, raw = response.status, response.reason, response.headers, response.read()
    except urllib.error.HTTPError as err:  # 4xx and 5xx arrive here
        status, reason, received, raw = err.code, err.reason, err.headers, err.read()

    print(f"HTTP {status} {reason}")
    for name in SHOWN:
        value = received.get(name)
        if value:
            print(f"{name}: {value}")
    body = raw.decode("utf-8", errors="replace")
    if body:
        try:
            print(json.dumps(json.loads(body), indent=2))
        except ValueError:
            print(body)
    return 0 if status < 400 else 1


if __name__ == "__main__":
    sys.exit(main())
```

### Step 6. Run it and check your predictions
Folder `microservices`. Start clean (the stack changed shape):
```powershell
docker compose -p code101-ms down -v --remove-orphans
Copy-Item .env.example .env -Force
docker compose -p code101-ms up -d --build --wait
```
```powershell
curl.exe -s -i http://127.0.0.1:8000/v1/me
curl.exe -s -i http://127.0.0.1:8000/v1/me -H "X-Dev-User: alice"
python scripts/call.py --as bob GET /v1/audit-log
python scripts/call.py --as alice GET /v1/me
```
Expected, in order: `HTTP/1.1 401 Unauthorized` with `WWW-Authenticate: Bearer realm="tasksteams"`, `RateLimit-Limit: 30` (anonymous), the security headers and a problem body `"detail":"A bearer access token is required."`; the same `401` for the forged header (it is simply ignored: the stand-in is gone); `HTTP 403 Forbidden` with `"detail": "The 'admin' role is required."` for bob (his token is valid, the *service* decided: the gateway let it through); `HTTP 200 OK` for alice with her roles, scopes and teams. The first two are decided by the gateway, the third by `teams-service`.

**Conformance.** From the folder `microservices`:
```powershell
python scripts/conformance.py
```
Expected, **not yet run** (the script prints one line per check, 18 in all; the details in brackets come from the script and the uuids differ on every run):
```text
PASS  keycloak discovery (issuer matches, PKCE S256 offered)
PASS  token for alice (iss, aud tasks-api, sub, role admin, three scopes)
PASS  token for bob (role member only)
PASS  postgres reachable (127.0.0.1:5432 answers the Postgres protocol)
PASS  health (200, status ok, no token needed)
PASS  me (alice is admin, RateLimit headers present)
PASS  create team (201, Location and ETag set, team <uuid>)
PASS  create project (201, project <uuid>)
PASS  create task with Idempotency-Key (created once, replay returned the same task, other body gave 422)
PASS  get task with ETag (ETag "1", If-None-Match gave 304)
PASS  update with If-Match (200, version 1 -> 2)
PASS  stale If-Match gives 412 (stale If-Match gave 412, missing If-Match gave 428)
PASS  cursor pagination (2 + 1 tasks, no overlap, last page has nextCursor null)
PASS  401 without token (401 problem details with a Bearer challenge)
PASS  403 for member on admin route (bob (member) gets 403 on the audit log and on creating a team)
PASS  problem details shape (422 with errors[/name], 404 with type, title and status)
PASS  audit log (task create and update are in the audit trail)
PASS  cleanup (team deleted, then 404)
18 passed, 0 failed
```
If one of them fails, read the line: it says what it expected (the conformance script is the contract's judge). Chapter 7 explains how each of the 18 passes although the data is split.

**Bypass drill.** Prove the services are not trusting the gateway. Services publish no port, so call one from inside the network (the gateway container has `wget`):
```powershell
docker compose -p code101-ms exec gateway wget -S -O- http://tasks-service:8080/v1/tasks/7a500000-0000-4000-8000-000000000001
```
Expected: the server answers `HTTP/1.1 401 Unauthorized` (wget prints it and exits with an error). **A request that bypasses the gateway is still refused.** Finally the 503 mapping: `docker compose -p code101-ms stop teams-service`, then `python scripts/call.py --as alice GET /v1/teams` gives `HTTP 503` with `Retry-After: 5` and a problem body, instead of chapter 1's bare 502. Start it again with `docker compose -p code101-ms start teams-service`.

**Expected output of the checks in detail (not yet run).** The gateway health answers `{"status":"ok","version":"1.0.0","database":"up"}`. A request without a token (`curl -s -i http://127.0.0.1:8000/v1/me`) shows, among other lines:
```text
HTTP/1.1 401 Unauthorized
Content-Type: application/problem+json
WWW-Authenticate: Bearer realm="tasksteams"
RateLimit-Limit: 30
X-Content-Type-Options: nosniff
```
`python scripts/call.py --token abc.def.ghi GET /v1/teams` prints `HTTP 401 Unauthorized`; with a real token for alice, `GET /v1/me` prints `HTTP 200 OK` and
```json
{
  "username": "alice",
  "roles": [
    "admin"
  ],
  ...
}
```
In the conformance output the three lines that depend most on this chapter read:
```text
PASS  create project (201, project 9a0e...)
PASS  401 without token (401 problem details with a Bearer challenge)
PASS  403 for member on admin route (bob (member) gets 403 on the audit log and on creating a team)
```
After you copy the solution of the exercise over the project, `dotnet build src/Gateway/Gateway.csproj --nologo` ends with `0 Error(s)`.

**Clean up** when you stop: `docker compose -p code101-ms down -v --remove-orphans`. The next chapter starts with `up` again.

## How it works
1. **Two checks, two jobs.** The gateway answers "valid token? too many requests? browser origin allowed?" for everyone, cheaply, before a service spends a connection. The service answers "may *this user* touch *this object*?" because only it has the data. If the gateway also tried the second question it would need every service's data (a distributed monolith in the front).
2. **The audience.** The realm issues `aud: tasks-api` to all four clients through a mapper, so the same token is accepted by the gateway and every service. A production system with stricter isolation would give each service its own audience and exchange tokens (RFC 8693); that is more moving parts and is listed under "Going further".
3. **What the relay gives and costs.** `teams-service` sees the *user's* token, so `/internal` is protected by the same scope check as anything else, and no extra secret exists. But a service acting on its own behalf (a job at night) has no user token: it needs an identity of its own.
4. **Misconception to correct.** "The gateway is the security boundary." It is the **first** boundary. Every container on the network is a possible caller, so every service validates, authorizes and logs for itself.

## Try it
Starter: `exercise/starter/src/Gateway/Edge/SecurityHeadersMiddleware.cs`; solution: `exercise/solution/src/Gateway/Edge/SecurityHeadersMiddleware.cs`. The starter is your `src/Gateway/Edge/SecurityHeadersMiddleware.cs` plus `TODO` comments, so edit your own file (folder `microservices`). After editing, rebuild the gateway: `docker compose -p code101-ms up -d --build --wait gateway`.
1. **Guided.** Add the header `Permissions-Policy: camera=(), microphone=(), geolocation=()` to every response (TODO 1). Check with `curl.exe -s -i http://127.0.0.1:8000/health` after rebuilding the gateway.
2. **Change.** Read the `Strict-Transport-Security` lines (TODO 2) and explain in two sentences why it is only sent for HTTPS requests and what would happen on `http://localhost` if it were always sent.
3. **Stretch (design, no code).** Replace the token relay on the internal call by a **service account**: a Keycloak client `tasks-service` with the client-credentials grant and a realm role `service`. Write down: what `/internal` must now check, how tasks-service caches its own token (lifetime, refresh), what happens when Keycloak is down, and what the audit trail would show.

<details><summary>Solution for rung 1</summary>

**File: `exercise/solution/src/Gateway/Edge/SecurityHeadersMiddleware.cs`**
```csharp
namespace Code101.Gateway;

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
            headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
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
HSTS tells a browser "use https only for this host for a year"; sent over plain http it would be ignored by browsers (and on `localhost` it could lock you out of other local http apps if it were honoured).
</details>

## Check yourself
1. Which component answers 403 for bob on `/v1/audit-log`, the gateway or teams-service? <details><summary>Answer</summary>teams-service: the gateway only knows the token is valid.</details>
2. **Predict:** you call `tasks-service` directly from another container with a valid token of bob but for an admin route. Status? <details><summary>Answer</summary>403: the service applies the same policies whoever calls.</details>
3. Why is the CORS middleware before authentication? <details><summary>Answer</summary>A browser preflight (<code>OPTIONS</code>) carries no token and must be answered.</details>
4. Why `Auth__Issuer` differs from the metadata address. <details><summary>Answer</summary>The issuer is the address the client used to get the token (<code>localhost:8180</code>); the container reaches Keycloak by its network name.</details>
5. What is the weakness of an in-memory rate limiter behind two gateway instances? <details><summary>Answer</summary>Each instance counts separately, so a user gets twice the limit; a shared store is needed.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| Every call is 401 `The access token is invalid or has expired.` | The token is expired (5 minutes), or from another realm or Keycloak, or `Auth__Issuer` is mistyped | Get a new token; compare the `iss` claim with `Auth__Issuer` (the realm fixes it to `http://localhost:8180/realms/tasksteams` even when you fetch the token through `127.0.0.1`) |
| `IDX10204: Unable to validate issuer` (typical, in the log) | `Auth__Issuer` differs from the token's `iss` | Make them equal, including the realm path |
| `IDX20803: Unable to obtain configuration from: 'http://keycloak:8080/...'` (typical) | The service started before Keycloak, or the metadata address is wrong | Wait for Keycloak healthy; check `Auth__MetadataAddress` |
| `/v1/me` works for alice and fails for a new user with 500 | The user row was not created (the provisioning middleware runs after authorization) | Check the log; the first call should insert the user |
| Keycloak container unhealthy for minutes | First start imports the realm; a very small machine is slow | Wait; `docker compose logs keycloak` shows `Listening on` when ready |
| `CORS` error in a browser from `http://localhost:3000` | Origin not in `Cors:Origins` | Add it to the `Cors` > `Origins` list in `src/Gateway/appsettings.json`, then `docker compose -p code101-ms up -d --build --wait gateway` (and think about why you need it) |
| After editing `realm-tasksteams.json` nothing changes | Realm is imported once | `down -v` and start again |

## Best practice
Validate tokens in **every** process that serves data, authorize next to the data, and never forward a trust decision as a plain header. Source: OWASP API Security Top 10 2023, API2 Broken Authentication <https://owasp.org/API-Security/editions/2023/en/0xa2-broken-authentication/>; OWASP Microservices Security Cheat Sheet <https://cheatsheetseries.owasp.org/cheatsheets/Microservices_Security_Cheat_Sheet.html>; ASP.NET Core JWT bearer authentication <https://learn.microsoft.com/aspnet/core/security/authentication/>.

## Going further
- Token exchange (RFC 8693) and per-service audiences; mTLS with a service mesh: not built here, described in TDD section 7.
- The Authentik variant (free choice): the same variables point at another issuer and audience ([IDENTITY-PROVIDERS.md](../../../IDENTITY-PROVIDERS.md), section 4; the [Authentik guide](../../../../tutorials/authentik/GUIDE.md)).
- Chapter 5 adds the broker; messages carry **no** user token, so the consumers are services acting on their own behalf. Think about what that implies for authorization.

## Summary
- You deleted the stand-in and validated Keycloak tokens in the gateway and in every service with one shared setup.
- You gave the gateway rate limits with `RateLimit-*` headers, security headers, CORS and a 502 to 503 mapping.
- You relayed the caller's token on the one internal call and named the stronger alternatives.
- You ran the conformance script against the gateway (expected `18 passed, 0 failed`; not yet run).

## Next lesson
[05. Events: broker, outbox, inbox and the notifications-service](../phase-5-events/05-events-and-notifications.md): RabbitMQ in the stack, a relay that publishes the outbox rows, consumers that ignore duplicates, and a third service.
