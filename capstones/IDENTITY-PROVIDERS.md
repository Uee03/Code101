---
title: "Choose your identity provider: Keycloak or Authentik"
verified: not yet run
updated: 2026-12-11
---

# Choose your identity provider: Keycloak or Authentik

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

**You may choose.** Every capstone (any backend, any client) works with **Keycloak** or with **Authentik**. Keycloak is the default: the [platform](platform/README.md) capstone starts it with the realm `tasksteams` already imported, and every README and chapter is written against it. Authentik is an equal alternative: you only change a few settings (and for a few clients one or two code lines). Nothing in a backend's code depends on the brand of the provider, because both providers hand out the same kind of token: the **identity contract** in section 1.

Two tracks teach each provider on its own. Follow either one, then come back here to plug it into a capstone:

| | Keycloak | Authentik |
|---|---|---|
| Guide (your own project) | [Keycloak guide](../tutorials/keycloak/GUIDE.md) | [Authentik guide](../tutorials/authentik/GUIDE.md) |
| One lesson, click by click | [Keycloak: zero to hero](../tutorials/keycloak/101-zero-to-hero/phase-1-identity-with-keycloak/01-keycloak-zero-to-hero.md) | [Authentik: zero to hero](../tutorials/authentik/101-zero-to-hero/phase-1-identity-with-authentik/01-authentik-zero-to-hero.md), Step 15 swaps a capstone |
| Where the capstones teach it | [platform chapter 03](platform/tutorials/phase-3-identity/03-keycloak-identity.md) | not a capstone (the lesson above) |
| Honest comparison | the "Keycloak or Authentik?" section of the Keycloak guide | [guide section 2](../tutorials/authentik/GUIDE.md#2-authentik-or-keycloak) |

The Keycloak track is new; its pages are listed in its guide. Both tracks pin their own versions (Keycloak 26.8.2, Authentik 2026.8.7); this page repeats no version-specific click paths, it only maps the two.

**Diagram:** [identity-provider-choice.drawio](diagrams/identity-provider-choice.drawio) (open it at app.diagrams.net or in the VS Code draw.io extension). How to read it:
- Left, blue: the five clients. Each signs the user in with the authorization code flow and PKCE S256 and gets an access token (arrow 1).
- Top, yellow: the identity provider. You choose Keycloak or Authentik; the clients and the API never need both.
- Middle, grey: the contract. Whichever provider you choose, its tokens must follow it.
- Bottom, green: any one of the seven backends. Clients send the token as a bearer token (arrow 2). The API fetches the provider's public keys (JWKS) once and checks every token itself (arrow 3, dashed); it then reads and writes PostgreSQL.

## 1. The identity contract every capstone relies on

This is taken from the [platform TDD](platform/TDD.md) (sections 7 and 9 and the realm description) and the backend TDDs. A provider that produces tokens like this works with every backend and client.

| Item | Rule | Keycloak (realm `tasksteams`) | Authentik (lesson 01) |
|---|---|---|---|
| Algorithm | `RS256` only; `alg: none` and symmetric algorithms are refused | default | choose a **Signing Key** (the self-signed certificate) on the provider, otherwise Authentik signs with HS256 |
| `iss` | equals the configured issuer **exactly**, character for character | `http://localhost:8180/realms/tasksteams` | `http://localhost:9000/application/o/tasks-teams/` (**trailing slash**) |
| `aud` | a string or a list; **contains the configured audience** | `tasks-api`, added by the scope `tasks-api-audience` | the provider's **client ID**, `tasks-clients` |
| `sub` | the user's UUID (it is `users.id` in the database) | the user id of the realm file | set **Subject mode** to the user's UUID |
| `scope` | one space-separated string with `tasks:read`, `tasks:write` and, on request, `tasks:admin` | the client scopes of the realm | the scope mappings `Tasks scope tasks:read` and so on |
| Roles | `realm_access.roles` holds `admin` or `member` | realm roles | the scope mapping `Tasks scope roles` (scope `roles`) fills `realm_access.roles` (and a flat `roles`) from the groups `tasks-admins` and `tasks-members` |
| `exp`, `nbf` | checked with 30 seconds of clock skew | access token life 5 minutes | set `minutes=5` on the provider |
| Keys | JWKS downloaded once, cached, refetched for an unknown `kid` | `.../protocol/openid-connect/certs` | `.../jwks/` |
| Clients | public clients, authorization code + **PKCE S256**, no client secret, exact redirect URIs | `tasks-web`, `tasks-mobile`, `tasks-desktop` (imported by the desktop capstones) | one public provider, client ID `tasks-clients` |
| Redirect URIs | web: `http://localhost:4200/auth/callback` and `http://localhost:5173/auth/callback`; Flutter: `com.code101.tasks:/oauth2redirect` (logout `com.code101.tasks:/logout`); desktop: loopback `http://127.0.0.1:<port>/callback` | the realm file (web entries end in `/*`) | Step 11 of the lesson (a Regex entry for the loopback port) |

Effective permission is the **intersection** of scope and role: a member who holds the scope `tasks:admin` is still refused an admin route. The role decides what the *person* may do, the scope what the *application* may do. Both providers can issue both; the backend checks both.

The API never sees which provider issued a token. It sees three configuration values (issuer, audience, key address) and claims in a fixed shape.

## 2. Keycloak or Authentik? A short, honest decision table

| Question | Keycloak | Authentik |
|---|---|---|
| In this repository | The default: every capstone README, chapter, realm file and the 18-check conformance script are written and were run against it | An alternative: settings and code edits were derived by **reading the code**, not run (Step 15 of its lesson says so) |
| Day-1 setup | The realm is a JSON file imported at start; nothing to click | The lesson creates groups, users, scope mappings and the application in the admin interface (a configuration-as-code route exists: blueprints) |
| Audience | an audience mapper adds `tasks-api` | the client ID is the audience |
| Roles in the token | native, `realm_access.roles` | needs one scope mapping (provided in the lesson) |
| PKCE | a client attribute makes S256 mandatory | no switch; each client must send S256 (ours do) |
| Loopback redirect (desktop) | the port of `http://127.0.0.1/...` is ignored | a Regex redirect entry |
| Conformance script | runs unchanged (it gets tokens with the `tasks-smoke` password grant) | cannot get tokens; check with `GET /v1/me` and a PKCE token by hand |
| Client code edits | none | a few (Angular, Flutter, C, C++; see section 5) |
| Beyond OIDC | OIDC, OAuth 2.0, SAML, identity brokering | the same plus LDAP and proxy providers (outposts); see the Authentik guide |

**Opinion:** if you want the path that was run end to end, pick Keycloak. Pick Authentik when you want to shape login journeys yourself, or you already run it. For "sign in to my own apps" either is fine. Neither is secure by itself: the configuration is what matters. Both guides compare the two in more depth and make no speed or memory claim: measure your own workload.

## 3. The same idea in two vocabularies

| Concept | Keycloak | Authentik |
|---|---|---|
| A separate set of users and apps | **realm** `tasksteams` | the **tenant** (one installation, one brand) |
| An app that signs users in | **client** (`tasks-web`, `tasks-mobile`, `tasks-desktop`) | an **application** plus its **OAuth2/OpenID provider** (`Tasks and Teams`, `Tasks and Teams provider`) |
| What a person is | **realm role** `admin` or `member` | **group** `tasks-admins` or `tasks-members`, turned into role names by a scope mapping |
| What an app may do | **client scope** `tasks:read`, `tasks:write`, `tasks:admin` (default or optional per client) | **scope mapping** (a property mapping of type scope mapping) with the same names, selected on the provider |
| Putting the API in `aud` | **audience mapper** (client scope `tasks-api-audience`) | the provider's client ID is the audience; there is nothing to add |
| Role claim | `realm_access.roles` | the scope `roles` mapping returns `roles` and a copy `realm_access.roles` |
| Who may use the app | client and role configuration | **bindings** of groups or users to the application |
| Issuer | `http://localhost:8180/realms/tasksteams` | `http://localhost:9000/application/o/tasks-teams/` |
| Discovery document | `<issuer>/.well-known/openid-configuration` | `<issuer>.well-known/openid-configuration` (the issuer already ends in `/`) |
| Signing keys (JWKS) | `<issuer>/protocol/openid-connect/certs` | `<issuer>jwks/` |
| Authorize and token endpoints | inside the realm path | global: `/application/o/authorize/` and `/application/o/token/` |
| Configuration as code | realm JSON import | blueprints (YAML), the API or the admin interface |

## 4. Settings per backend

All backends read **three values**: issuer, audience and where the signing keys are. Only the names differ. They are the names the backends really read (their TDDs, and Step 15 of the Authentik lesson).

| Backend | Issuer | Audience | Key address | Where you set them |
|---|---|---|---|---|
| [backend-python](backend-python/README.md) | `TOKEN_ISSUER` | `TOKEN_AUDIENCE` | `JWKS_URL` | `.env` of the project (host run); `docker-compose.override.yml`, service `api` (container) |
| [backend-rust](backend-rust/README.md) | `TOKEN_ISSUER` | `TOKEN_AUDIENCE` | `JWKS_URL` | the same as Python (`.env`, read by `dotenvy`) |
| [backend-go](backend-go/README.md) | `KEYCLOAK_ISSUER` | `KEYCLOAK_AUDIENCE` | `KEYCLOAK_JWKS_URL` | environment variables of the terminal; the names still say Keycloak but hold whatever provider you use |
| [backend-dotnet](backend-dotnet/README.md) | `Auth__Issuer` | `Auth__Audience` | `Auth__MetadataAddress` (the discovery document; plus `Auth__RequireHttpsMetadata`) | section `Auth` of `src/TasksApi/appsettings.json`, or the environment variables (they win over the file) |
| [backend-monolith](backend-monolith/README.md) | `Auth__Issuer` | `Auth__Audience` | `Auth__MetadataAddress` (plus `Auth__RequireHttpsMetadata`; keep `Auth__Mode=Jwt`) | the Host's configuration |
| [backend-microservices](backend-microservices/README.md) | `Auth__Issuer` | `Auth__Audience` | `Auth__MetadataAddress` (plus `Auth__RequireHttpsMetadata`) | the gateway **and** every service: the same variables |
| [backend-supabase](backend-supabase/README.md) | `TOKEN_ISSUER` | `TOKEN_AUDIENCE` | `JWKS_URL` (plus `AUTH_MODE=oidc`) | `supabase/functions/.env`, copied from `.env.oidc.example` with `python scripts/use_mode.py oidc`; restart the stack afterwards |

The values:

| Value | Keycloak | Authentik |
|---|---|---|
| Issuer | `http://localhost:8180/realms/tasksteams` | `http://localhost:9000/application/o/tasks-teams/` |
| Audience | `tasks-api` | `tasks-clients` |
| Keys, API on your computer | `http://127.0.0.1:8180/realms/tasksteams/protocol/openid-connect/certs` | `http://127.0.0.1:9000/application/o/tasks-teams/jwks/` |
| Keys, API in a container of the capstone's Compose project | `http://keycloak:8080/realms/tasksteams/protocol/openid-connect/certs` | `http://server:9000/application/o/tasks-teams/jwks/`; the container must also join the Docker network `code101-authentik_default` (lesson Step 15 part A2) |
| Keys, Supabase function (a container) | `http://host.docker.internal:8180/realms/tasksteams/protocol/openid-connect/certs` | `http://host.docker.internal:9000/application/o/tasks-teams/jwks/` |
| Discovery document (ASP.NET `Auth__MetadataAddress`), on your computer | `http://127.0.0.1:8180/realms/tasksteams/.well-known/openid-configuration` | `http://127.0.0.1:9000/application/o/tasks-teams/.well-known/openid-configuration` |
| Discovery document, in a container | `http://keycloak:8080/realms/tasksteams/.well-known/openid-configuration` | `http://server:9000/application/o/tasks-teams/.well-known/openid-configuration` |
| `Auth__RequireHttpsMetadata` | `false` locally, `true` with https | `false` locally, `true` with https |

Three rules that explain every row:
1. **The issuer is a name; the key address is a place.** The issuer must equal the `iss` text of the token (so it says `localhost` and, for Authentik, ends in `/`). The key address only has to be reachable from the process that fetches it, so it uses `127.0.0.1`, a container name or `host.docker.internal`.
2. **Authentik builds the issuer from the address of the request.** Sign in through `http://localhost:9000` (not `127.0.0.1`), or the tokens will say `127.0.0.1`.
3. **No backend code changes** when you swap, provided the roles reach the token as `realm_access.roles` (Keycloak does it natively; the Authentik lesson's `roles` mapping does it, and the client must request the scope `roles`). The Supabase function in mode `oidc` reads the same claim. The Supabase example file lists no Authentik audience: set `TOKEN_AUDIENCE=tasks-clients` yourself, together with the two lines of its comment.

## 5. Settings per client

All clients are public clients (no secret, PKCE S256). Paths are relative to the client project (the final phase of each capstone has the files). The Authentik edits are those of the lesson's Step 15 part C.

| Client | Settings files | Keycloak | Authentik | Code edit for Authentik |
|---|---|---|---|---|
| [web-angular](web-angular/README.md) | `src/environments/environment.development.ts` and `src/environments/environment.ts` | `issuer: 'http://localhost:8180/realms/tasksteams'`, `clientId: 'tasks-web'`, `scopes: 'openid profile email tasks:read tasks:write'` | `issuer: 'http://localhost:9000/application/o/tasks-teams/'`, `clientId: 'tasks-clients'`, `scopes: 'openid profile email roles tasks:read tasks:write'`; container build: `--build-arg OIDC_ISSUER=...` and `--build-arg OIDC_CLIENT_ID=tasks-clients` | `src/app/auth/auth.config.ts`: `strictDiscoveryDocumentValidation: false` (Authentik's authorize and user-info endpoints are global, not under the issuer) |
| [web-react](web-react/README.md) | `.env` (from `.env.example`) and `src/config.ts` | `VITE_OIDC_AUTHORITY=http://localhost:8180/realms/tasksteams`, `VITE_OIDC_CLIENT_ID=tasks-web` | `VITE_OIDC_AUTHORITY=http://localhost:9000/application/o/tasks-teams/`, `VITE_OIDC_CLIENT_ID=tasks-clients`; in `src/config.ts` add `roles` to `scopes` | none for `npm run dev`; for the nginx container add `http://localhost:9000` to `connect-src` in `nginx.conf` |
| [mobile-flutter](mobile-flutter/README.md) | `config/dev.json` and `config/usb.json` | `"OIDC_ISSUER": "http://localhost:8180/realms/tasksteams"`, `"OIDC_CLIENT_ID": "tasks-mobile"`, redirect `com.code101.tasks:/oauth2redirect`, logout `com.code101.tasks:/logout`; `adb reverse tcp:8180 tcp:8180` | `"OIDC_ISSUER": "http://localhost:9000/application/o/tasks-teams/"`, `"OIDC_CLIENT_ID": "tasks-clients"` (keep both URIs); `adb reverse tcp:9000 tcp:9000` | `lib/core/config.dart`: add `'roles',` to `scopes` |
| [desktop-c](desktop-c/README.md) | environment variables | `TASKS_OIDC_ISSUER=http://localhost:8180/realms/tasksteams`, `TASKS_OIDC_CLIENT=tasks-desktop` (the client from `keycloak/tasks-desktop-client.json`, imported by hand) | `TASKS_OIDC_ISSUER=http://localhost:9000/application/o/tasks-teams/`, `TASKS_OIDC_CLIENT=tasks-clients` | `src/config.h`: add `roles` to `TS_SCOPES`; `src/auth.c` function `discover`: no double slash after the issuer's trailing slash (exact lines in the lesson) |
| [desktop-cpp](desktop-cpp/README.md) | environment variable and `src/core/Config.hpp` | `OIDC_ISSUER=http://localhost:8180/realms/tasksteams`; defaults `clientId{"tasks-desktop"}`, `scope{"openid profile email tasks:read tasks:write"}` (client from `keycloak/tasks-desktop-client.json`) | `OIDC_ISSUER=http://localhost:9000/application/o/tasks-teams/`; defaults `clientId{"tasks-clients"}` and `roles` added to `scope` | `src/auth/OidcClient.cpp` function `discover`: compare the discovery `issuer` without its trailing slash (exact line in the lesson) |

Why the client edits exist: Authentik's discovery document and issuer differ in shape from Keycloak's (trailing slash, global endpoints), and the role claim only appears when the client **requests** the scope `roles`. Sign in with the users of the provider you chose (alice, bob and carol exist in both after you follow the lesson, but they are separate users with separate passwords).

Not provider-specific, so unchanged: the API base URL `http://localhost:8000`, the backends' CORS list (`http://localhost:4200` and `http://localhost:5173`) and the contract.

## 6. ASP.NET Core: built-in JwtBearer with either provider

ASP.NET Core has token validation built in: the package `Microsoft.AspNetCore.Authentication.JwtBearer` (the capstone uses version 11.0.0). The handler downloads the **discovery document** (`MetadataAddress`, or `Authority` plus `/.well-known/openid-configuration`), takes the signing keys from it, caches them, refetches them when it meets an unknown `kid`, and checks signature, issuer, audience and lifetime. It does not need to know the provider: only the values change. The capstone's own chapter is [backend-dotnet, 03 Keycloak tokens, scopes and roles](backend-dotnet/tutorials/phase-3-identity/03-identity.md); the monolith and the microservices reuse the same setup.

### 6.1 The capstone's setup, unchanged for both providers

This is `src/TasksApi/Security/JwtSetup.cs` of the capstone, shortened: the `OnChallenge` handler that writes the 401 problem document is left out (it is in chapter 03, step 5, and is provider-neutral).

```csharp
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

namespace TasksApi.Security;

public sealed class AuthOptions
{
    public string Issuer { get; init; } = "";
    public string MetadataAddress { get; init; } = "";
    public string Audience { get; init; } = "tasks-api";
    public bool RequireHttpsMetadata { get; init; } = true;
}

public static class JwtSetup
{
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
                OnTokenValidated = context =>
                {
                    if (context.Principal?.FindFirstValue("iss") != auth.Issuer)
                    {
                        context.Fail("The token issuer is not the configured issuer.");
                    }
                    return Task.CompletedTask;
                },
            };
        });
        return services;
    }
}
```

What each line does for either provider:

| Line | Why |
|---|---|
| `MetadataAddress` | where **this process** fetches the discovery document and the keys; may differ from the issuer (container name, `127.0.0.1`) |
| `ValidIssuer = auth.Issuer` plus the `OnTokenValidated` comparison | the exact text of `iss`. JwtBearer also trusts the issuer written in the discovery document, so the extra comparison keeps the rule exact. For Authentik the text ends in `/` |
| `ValidAudience = auth.Audience` | `tasks-api` (Keycloak) or `tasks-clients` (Authentik); a token with a list in `aud` is fine |
| `ValidAlgorithms = [RsaSha256]` | RS256 only |
| `MapInboundClaims = false` | claim names stay as in the token (`sub`, `scope`, `realm_access`); without it .NET renames them to long Microsoft URIs |
| `RequireHttpsMetadata` | `false` only for the local http providers |

The name `AddKeycloakJwt` is historical; the method is provider-neutral. Rename it to `AddOidcJwt` in your own copy if you like (change the call in `Program.cs` too).

**The two configurations.** Only these values change. Keycloak (the capstone's `appsettings.json`):

```json
"Auth": {
  "Issuer": "http://localhost:8180/realms/tasksteams",
  "MetadataAddress": "http://127.0.0.1:8180/realms/tasksteams/.well-known/openid-configuration",
  "Audience": "tasks-api",
  "RequireHttpsMetadata": false
}
```
Authentik (the values of the lesson's Step 15):

```json
"Auth": {
  "Issuer": "http://localhost:9000/application/o/tasks-teams/",
  "MetadataAddress": "http://127.0.0.1:9000/application/o/tasks-teams/.well-known/openid-configuration",
  "Audience": "tasks-clients",
  "RequireHttpsMetadata": false
}
```
The same as environment variables (which win over the file; a double underscore stands for `:`): `Auth__Issuer`, `Auth__MetadataAddress`, `Auth__Audience`, `Auth__RequireHttpsMetadata`. In Docker Compose the metadata host becomes `keycloak:8080` or, with the Authentik network joined, `server:9000` (table in section 4).

### 6.2 Roles: `realm_access.roles` or something else

Keycloak writes the roles inside an **object**: `"realm_access": {"roles": ["admin"]}`. With `MapInboundClaims = false` the handler keeps that object as **one claim named `realm_access` whose value is the JSON text**; the capstone's `CurrentUser` parses it. This is `src/TasksApi/Security/CurrentUser.cs` of the capstone (the part that reads roles):

```csharp
Roles = RealmRoles(principal.FindFirstValue("realm_access")),
```
```csharp
private static HashSet<string> RealmRoles(string? realmAccess)
{
    var roles = new HashSet<string>();
    if (string.IsNullOrEmpty(realmAccess))
    {
        return roles;
    }
    using var document = JsonDocument.Parse(realmAccess);
    if (document.RootElement.TryGetProperty("roles", out var list) && list.ValueKind == JsonValueKind.Array)
    {
        foreach (var role in list.EnumerateArray())
        {
            if (role.GetString() is { } name)
            {
                roles.Add(name);
            }
        }
    }
    return roles;
}
```

| Your provider emits | What to do |
|---|---|
| Keycloak (capstone realm) | nothing: `realm_access.roles` is there |
| Authentik **with the lesson's `Tasks scope roles` mapping** (the client requests the scope `roles`) | nothing: the mapping returns `realm_access.roles` in the Keycloak shape, so `CurrentUser` works unchanged. It also returns a flat `roles` claim |
| Authentik **without** that mapping | Authentik puts group **names** in a `groups` claim (with the `profile` scope), for example `tasks-admins`. Either add the mapping (preferred: one place, no code), or let `CurrentUser` read the flat claim, as below |

A tolerant reader for your own project, reading the capstone shape and a flat `roles` claim. A JSON array claim (`"roles": ["admin"]`) arrives as **one claim per element** with the type `roles`, so `FindAll("roles")` returns each role:

```csharp
private static HashSet<string> ReadRoles(ClaimsPrincipal principal)
{
    var roles = new HashSet<string>();

    var realmAccess = principal.FindFirstValue("realm_access");
    if (!string.IsNullOrEmpty(realmAccess))
    {
        using var document = JsonDocument.Parse(realmAccess);
        if (document.RootElement.TryGetProperty("roles", out var list) && list.ValueKind == JsonValueKind.Array)
        {
            foreach (var role in list.EnumerateArray())
            {
                if (role.GetString() is { } name)
                {
                    roles.Add(name);
                }
            }
        }
    }

    foreach (var claim in principal.FindAll("roles"))
    {
        roles.Add(claim.Value);
    }

    return roles;
}
```
Replace `RealmRoles(principal.FindFirstValue("realm_access"))` by `ReadRoles(principal)` in `CurrentUser.From` (in the monolith the same reader belongs to the Identity module's `ICurrentUser` implementation, the only place that reads claims). If you read raw `groups` instead, translate the names yourself (`tasks-admins` to `admin`, `tasks-members` to `member`); never treat an arbitrary group name as a role.

**If you use the standard attributes** (`[Authorize(Roles = "admin")]`, `policy.RequireRole("admin")`, `User.IsInRole`) instead of the capstone's `CurrentUser`, the principal needs claims of its role claim type. For a flat claim (Authentik's `roles`) set it in the validation parameters:

```csharp
options.TokenValidationParameters.RoleClaimType = "roles";
options.TokenValidationParameters.NameClaimType = "preferred_username";
```
For Keycloak's nested claim a setting is not enough: copy the roles with a claims transformation. It must be safe to run more than once, so it works on a clone and checks for duplicates:

```csharp
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;

namespace TasksApi.Security;

public sealed class RealmRolesClaimsTransformation : IClaimsTransformation
{
    public Task<ClaimsPrincipal> TransformAsync(ClaimsPrincipal principal)
    {
        var clone = principal.Clone();
        if (clone.Identity is not ClaimsIdentity identity)
        {
            return Task.FromResult(principal);
        }

        var realmAccess = identity.FindFirst("realm_access")?.Value;
        if (string.IsNullOrEmpty(realmAccess))
        {
            return Task.FromResult(principal);
        }

        using var document = JsonDocument.Parse(realmAccess);
        if (document.RootElement.TryGetProperty("roles", out var list) && list.ValueKind == JsonValueKind.Array)
        {
            foreach (var role in list.EnumerateArray())
            {
                if (role.GetString() is { } name && !identity.HasClaim(identity.RoleClaimType, name))
                {
                    identity.AddClaim(new Claim(identity.RoleClaimType, name));
                }
            }
        }

        return Task.FromResult(clone);
    }
}
```
Register it with `builder.Services.AddSingleton<IClaimsTransformation, RealmRolesClaimsTransformation>();` (before `builder.Build()`). The capstone does not need it: its policies read `CurrentUser`.

### 6.3 A minimal setup for your own API

When you do not need the capstone's exact checks, the basic form is shorter. `Authority` is the issuer; the handler appends `/.well-known/openid-configuration`. This works for Keycloak and Authentik when the API can reach the issuer address itself; inside a container where `localhost` is wrong, set `MetadataAddress` as in 6.1.

```csharp
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.Authority = builder.Configuration["Auth:Issuer"];
        options.Audience = builder.Configuration["Auth:Audience"];
        options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
        options.MapInboundClaims = false;
        options.TokenValidationParameters.ValidAlgorithms = [SecurityAlgorithms.RsaSha256];
        options.TokenValidationParameters.NameClaimType = "preferred_username";
        options.TokenValidationParameters.RoleClaimType = "roles"; // Authentik; Keycloak needs the transformation of 6.2
    });

builder.Services.AddAuthorization();

var app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();
app.MapGet("/me", (HttpContext http) => new { sub = http.User.FindFirst("sub")?.Value }).RequireAuthorization();
app.Run();
```
Keep `UseAuthentication` before `UseAuthorization`.

### 6.4 ASP.NET Core Identity is not an OIDC provider

The name is confusing, so be exact:

| | ASP.NET Core Identity | Keycloak or Authentik (OIDC providers) |
|---|---|---|
| What it is | a **library inside your app**: a local user store (tables such as `AspNetUsers`), password hashing, `UserManager`, `SignInManager`, cookie sign-in, optional two-factor and lockout | a **separate server** that signs users in and issues standard OIDC tokens |
| Who holds the passwords | your API's database | the provider's database |
| What other apps get | nothing standard: other apps cannot sign users in against it | a discovery document, signing keys and tokens that any OIDC-aware app, in any language, can verify |
| JwtBearer's role | none | JwtBearer **validates** tokens the provider issued |

Use ASP.NET Core Identity when **one** application owns its users and you want a local login (a server-rendered app with cookies, or a small API that is its own sign-in server). Use an OIDC provider when **several** apps or clients share users (single sign-on), when the API should only verify tokens and never see passwords, when you need MFA or federation without writing it, or when the clients are in other languages (all five of ours). That is the capstones' design: the backends hold **no passwords**; `users` rows are created from the token's claims on first use. You can combine them (a library such as OpenIddict or Duende IdentityServer makes an ASP.NET Core app an OIDC provider), but that is building a provider yourself; check each project's licence and docs before choosing it. Do not mix the two by accident: `AddIdentityApiEndpoints` and `MapIdentityApi` issue their own bearer tokens, which are **not** the tokens of Keycloak or Authentik.

## 7. Plug it in: a step-by-step checklist

Use this for any capstone and either provider. Do one backend and one client at a time.

1. **Choose and start the provider.**
   - Keycloak: the platform capstone starts Postgres and Keycloak (`docker compose -p platform up -d --wait` in `capstones/platform`, see its [README](platform/README.md)). Learning path: the [Keycloak lesson](../tutorials/keycloak/101-zero-to-hero/phase-1-identity-with-keycloak/01-keycloak-zero-to-hero.md) and the [guide](../tutorials/keycloak/GUIDE.md), whose "connect your project" page applies to your own apps.
   - Authentik: lesson [Authentik: zero to hero](../tutorials/authentik/101-zero-to-hero/phase-1-identity-with-authentik/01-authentik-zero-to-hero.md), Steps 1 to 6 (it joins its own Docker network and listens on `127.0.0.1:9000`); the [guide](../tutorials/authentik/GUIDE.md) is the reference.
2. **Create the realm or application.**
   - Keycloak: nothing to click; the realm `tasksteams` is imported from `keycloak/realm-tasksteams.json` (desktop capstones: import `keycloak/tasks-desktop-client.json` once).
   - Authentik: Steps 7 to 12 of the lesson: groups `tasks-admins` and `tasks-members`, users alice, bob and carol, the four scope mappings (`roles`, `tasks:read`, `tasks:write`, `tasks:admin`), the application `tasks-teams` with the public PKCE provider `tasks-clients`, Subject mode = user UUID, a signing key, access token life 5 minutes.
3. **Read the discovery document** and compare the issuer with section 1 (Windows PowerShell: use `curl.exe`, because `curl` there is an alias):
   ```text
   curl.exe -s http://127.0.0.1:8180/realms/tasksteams/.well-known/openid-configuration
   curl.exe -s http://127.0.0.1:9000/application/o/tasks-teams/.well-known/openid-configuration
   ```
   The first is Keycloak, the second Authentik. The `issuer` field must be the text you will configure (Authentik: with the trailing slash).
4. **Set the three backend values** from section 4 (issuer, audience, key address), where the table says, and **restart** the API.
5. **Test `GET /v1/me` with a real token.** The token goes in the header `Authorization: Bearer <token>`.
   - Keycloak: the smoke client allows the password grant (fake users only, scripts only):
     ```text
     curl.exe -s -X POST http://127.0.0.1:8180/realms/tasksteams/protocol/openid-connect/token -d grant_type=password -d client_id=tasks-smoke -d username=alice -d password=alice-local-fake
     ```
     Copy the `access_token` from the answer. The conformance script does this for you: with Keycloak, `python scripts/conformance.py` should end with `18 passed, 0 failed`.
   - Authentik: do Step 14 of the lesson (a PKCE token by hand, valid 5 minutes; the password grant is deliberately off). The conformance script cannot run, because it asks Keycloak for its tokens.
   ```text
   curl.exe -s http://localhost:8000/v1/me -H "Authorization: Bearer <paste the access token here>"
   ```
   Expected (typical, not captured): JSON naming `alice`, the role `admin` and the scopes `tasks:read` and `tasks:write`. `401` with a log line about issuer or audience: one of the three values is wrong (compare with the token's `iss` and `aud`); `401` with a connection error to the keys: the API cannot reach the key address from where it runs; `403`: the token lacks a scope or a role (for Authentik: the client did not request `roles`).
6. **Set the client values** from section 5 (issuer or authority, client ID, scopes with `roles` for Authentik, and the listed code edits). Start the client, sign in with a user of the provider you chose and open the Teams screen.
7. **Clean up** when you are done: stop the backend first, then the provider (Authentik's lesson Step 17 explains the network order).

## 8. What stays the same, what changes

| Stays the same | Changes |
|---|---|
| the API contract (`openapi.yaml`), all 27 operations, the database | the three backend values |
| backend code (all seven backends read `realm_access.roles`) | which client IDs and redirect URIs exist |
| the clients' sign-in flow (code + PKCE S256) | a few client settings and, for four clients, one or two code edits (section 5) |
| role plus scope authorization, exact issuer, RS256 | where the test tokens come from (conformance script: Keycloak only) |
