---
title: "Guide 04b: APIs and server-side apps with Keycloak (ASP.NET Core, FastAPI, Go, Rust, Node, Spring)"
verified: not yet run
updated: 2026-12-11
---

# Guide 04b: APIs and server-side apps

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

Back to the [guide](../GUIDE.md). Read [04 Connect your project](04-connect-your-project.md) first, especially sections 7 (audience and roles) and 9 (what an API checks, in order). Snippets are adapted from the libraries' own documentation or from the repository's Tasks and Teams backends (named in each section), use the values of [04](04-connect-your-project.md) (realm `myrealm`, audience `myapp-api`) and were **not run**. Versions checked on the package registries on 2026-12-11: PyJWT 2.15.1, FastAPI 0.167.0, `Microsoft.AspNetCore.Authentication.JwtBearer` 11.0.1 (11.0.0 is what the capstone pins), `jsonwebtoken` (Rust) 12.0.0, `reqwest` 0.13.5, `axum` 0.8.9, `tokio` 1.54.1, `go-oidc` v3.22.0, `jose` 6.3.1, `openid-client` 6.9.1, `express` 5.3.0, Spring Boot 4.2.0.

An **API (resource server)** never signs anyone in. It receives `Authorization: Bearer <access token>`, downloads Keycloak's public keys once, and verifies every token itself: signature, issuer, audience, expiry, then scope and role. Answer **401** when the token is missing or invalid and **403** when it is valid but not allowed.

What every API needs (the same values in every language):

| Setting | Example | Notes |
|---|---|---|
| Issuer | `https://sso.example.com/realms/myrealm` | Exactly as in the token: no trailing slash. |
| Audience | `myapp-api` | What the audience mapper of [04 section 7](04-connect-your-project.md) puts in `aud`. One issuer per realm, so a single value covers all clients of the realm. |
| JWKS address | `https://sso.example.com/realms/myrealm/protocol/openid-connect/certs` | Public keys. If your API runs in a container, this must be an address that **container** can reach (inside a container `localhost` is the container itself, for example `http://keycloak:8080/realms/myrealm/protocol/openid-connect/certs`), while the **issuer string stays the public one**. Keycloak needs its backchannel hostname setting for that ([02](02-https-and-proxy.md); the capstone compose file uses `KC_HOSTNAME_BACKCHANNEL_DYNAMIC`). |
| Role claim | `realm_access.roles` (a nested object), or `roles` if you added the flat mapper of [04 section 7](04-connect-your-project.md) | Client roles are in `resource_access.<client>.roles`. |
| Scope claim | `scope` (space-separated string) | `myapp:read`, ... the names of the client scopes with **Include in token scope** on. |

The repository's Tasks and Teams backends use these names for the same three values: Python and Rust `TOKEN_ISSUER`, `TOKEN_AUDIENCE`, `JWKS_URL`; Go `KEYCLOAK_ISSUER`, `KEYCLOAK_AUDIENCE`, `KEYCLOAK_JWKS_URL`; ASP.NET `Auth__Issuer`, `Auth__MetadataAddress`, `Auth__Audience`, `Auth__RequireHttpsMetadata`. Their full, verified versions are the identity chapters of `backend-python`, `backend-dotnet`, `backend-go` and `backend-rust`; the sections below are the short, generic versions.

## 1. ASP.NET Core with JwtBearer

Source: Microsoft Learn, *Configure JWT bearer authentication in ASP.NET Core* (read 2026-12-11; the page updated 2026-12-04) and the repository's `backend-dotnet` identity chapter, which validates the capstone realm's tokens this way. The basic form sets `Authority` and `Audience`; the explicit form sets `MetadataAddress` and `TokenValidationParameters` (`ValidateIssuer`, `ValidateAudience`, `ValidateIssuerSigningKey`, `ValidAudiences`, `ValidIssuers`) and `MapInboundClaims = false`. The Microsoft page says to validate the signature, the issuer, the audience and the expiry, to return 401 when they fail and 403 when the user lacks permission, and that an ID token "should never be used to access APIs". Install: `dotnet add package Microsoft.AspNetCore.Authentication.JwtBearer` (use the 11.0.x version if your project targets `net11.0`, the 10.0.x version for `net10.0`).

### 1.1 Which ASP.NET Core feature for which job

| You are building | Use | Keycloak client |
|---|---|---|
| A web API called with bearer tokens (this section) | `AddJwtBearer` | None needed; only the audience entry `myapp-api` |
| A server-rendered web app (MVC, Razor Pages, Blazor Server) where users sign in | `AddOpenIdConnect` + `AddCookie` (section 1.5) | Confidential client |
| A web app that stores its **own** user table and passwords, with no other app involved | ASP.NET Core Identity (section 1.4) | none |

### 1.2 The setup

**File: `appsettings.json`** (the `Auth` section; keep the rest of your file)

```json
{
  "Auth": {
    "Issuer": "https://sso.example.com/realms/myrealm",
    "MetadataAddress": "https://sso.example.com/realms/myrealm/.well-known/openid-configuration",
    "Audience": "myapp-api",
    "RequireHttpsMetadata": true
  }
}
```

`Issuer` is what the token says in `iss`. `MetadataAddress` is where **this process** can fetch the discovery document and the signing keys: the public address on a normal host, `http://keycloak:8080/realms/myrealm/.well-known/openid-configuration` inside Docker. `RequireHttpsMetadata` is `true` by default; set it to `false` only for a local plain-HTTP Keycloak (the capstone does, in development only). Environment variables use double underscores for the colon: `Auth__Issuer`.

**File: `KeycloakClaims.cs`**

```csharp
using System.Security.Claims;
using System.Text.Json;

namespace MyApi;

public static class KeycloakClaims
{
    // realm_access is a JSON object: {"roles":["admin","user"]}.
    // resource_access is a JSON object per client: {"myapp-api":{"roles":["editor"]}}.
    // The JWT handler turns each of them into ONE claim whose value is that JSON text.
    public static IReadOnlyCollection<string> Roles(ClaimsPrincipal user, string? clientId = null)
    {
        var roles = new HashSet<string>();
        AddRoles(roles, user.FindFirstValue("realm_access"), null);
        if (clientId is not null)
        {
            AddRoles(roles, user.FindFirstValue("resource_access"), clientId);
        }
        return roles;
    }

    public static bool HasScope(ClaimsPrincipal user, string scope) =>
        user.FindFirstValue("scope")?.Split(' ', StringSplitOptions.RemoveEmptyEntries).Contains(scope) == true;

    private static void AddRoles(HashSet<string> roles, string? json, string? clientId)
    {
        if (string.IsNullOrEmpty(json))
        {
            return;
        }
        using var document = JsonDocument.Parse(json);
        var element = document.RootElement;
        if (element.ValueKind != JsonValueKind.Object)
        {
            return;
        }
        if (clientId is not null && !element.TryGetProperty(clientId, out element))
        {
            return;
        }
        if (element.ValueKind == JsonValueKind.Object
            && element.TryGetProperty("roles", out var list)
            && list.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in list.EnumerateArray())
            {
                if (item.GetString() is { } name)
                {
                    roles.Add(name);
                }
            }
        }
    }
}
```

**File: `Program.cs`**

```csharp
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using MyApi;

var builder = WebApplication.CreateBuilder(args);

var issuer = builder.Configuration["Auth:Issuer"]!;
var audience = builder.Configuration["Auth:Audience"]!;

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MetadataAddress = builder.Configuration["Auth:MetadataAddress"]!;
        options.RequireHttpsMetadata = builder.Configuration.GetValue("Auth:RequireHttpsMetadata", true);
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = issuer,
            ValidateAudience = true,
            ValidAudience = audience,
            ValidateLifetime = true,
            RequireExpirationTime = true,
            RequireSignedTokens = true,
            ValidateIssuerSigningKey = true,
            ValidAlgorithms = [SecurityAlgorithms.RsaSha256],
            ClockSkew = TimeSpan.FromSeconds(30),
            NameClaimType = "preferred_username",
            RoleClaimType = "roles",
        };
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = context =>
            {
                // The handler also trusts the issuer written in the discovery document; require exactly ours.
                if (context.Principal?.FindFirstValue("iss") != issuer)
                {
                    context.Fail("The token issuer is not the configured issuer.");
                    return Task.CompletedTask;
                }
                // Copy the roles out of realm_access (and this API's client roles) into flat role claims.
                if (context.Principal?.Identity is ClaimsIdentity identity)
                {
                    foreach (var role in KeycloakClaims.Roles(context.Principal, audience))
                    {
                        identity.AddClaim(new Claim(identity.RoleClaimType, role));
                    }
                }
                return Task.CompletedTask;
            },
        };
    });

builder.Services.AddAuthorizationBuilder()
    .AddPolicy("Admin", policy => policy.RequireRole("admin"))
    .AddPolicy("Read", policy => policy.RequireAssertion(context => KeycloakClaims.HasScope(context.User, "myapp:read")))
    .AddPolicy("AdminWrite", policy => policy
        .RequireRole("admin")
        .RequireAssertion(context => KeycloakClaims.HasScope(context.User, "myapp:write")));

var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/me", (ClaimsPrincipal user) => new
{
    sub = user.FindFirstValue("sub"),
    name = user.Identity?.Name,
    roles = user.FindAll("roles").Select(claim => claim.Value),
}).RequireAuthorization();

app.MapGet("/data", () => Results.Ok(new { ok = true })).RequireAuthorization("Read");
app.MapPost("/admin/report", () => Results.Ok(new { started = true })).RequireAuthorization("AdminWrite");

app.Run();
```

| Piece | Why |
|---|---|
| `MetadataAddress` | Where the discovery document and keys come from. The handler downloads them once and refreshes them periodically. |
| `ValidIssuer` + the `OnTokenValidated` check | The Microsoft page and the capstone: the handler accepts the issuer of the downloaded document too; the extra comparison makes "exactly the configured issuer" true. |
| `ValidAudience` | Accepted `aud`. A string or a list in the token both work. This is the check that makes Keycloak's audience mapper matter. |
| `ValidAlgorithms` | Only RS256, the realm's default signature algorithm. |
| `MapInboundClaims = false` | Keeps claim names as in the token (`sub`, `scope`, `realm_access`) instead of mapping them to long Microsoft names. |
| `RoleClaimType = "roles"` | Makes `RequireRole("admin")` read claims named `roles`. |
| `OnTokenValidated`, `KeycloakClaims` | **The Keycloak-specific part.** `realm_access` is a nested JSON object, so `RequireRole` cannot see it. This code parses it and adds flat role claims. (A claims transformation, `IClaimsTransformation`, does the same job and runs on every request; doing it once when the token is validated is cheaper.) If you added the flat `roles` mapper of [04 section 7](04-connect-your-project.md), delete the role part of this event and keep `RoleClaimType = "roles"`: the claim is already an array and each value becomes a role claim. |
| `HasScope` | `scope` is one space-separated string: split it. |
| `AddAuthorizationBuilder` | Policies combine role and scope: effective permission is the **intersection**, as in the capstone contract. |

Default behaviour: a missing or invalid token gives **401** with a `WWW-Authenticate: Bearer` header; a failed policy gives **403**. The capstone chapter shows how to turn both into problem documents.

**Common mistakes**

1. **`Authority` or `ValidIssuer` differs from the token's issuer:** a trailing slash added (Keycloak's has none), `127.0.0.1` instead of `localhost`, or Keycloak's hostname setting naming another host. Typical message: `IDX10205: Issuer validation failed`.
2. **Audience missing:** the log shows `IDX10214: Audience validation failed` (the capstone chapter shows it). The cause is on the Keycloak side: no audience mapper linked to the client ([04 section 7](04-connect-your-project.md)). Decode the token and look at `aud`, or use **Evaluate**.
3. **Roles do not work (403 for everyone):** the roles are in `realm_access`, and nothing copies them. Use the event above or the flat mapper.
4. **`RequireHttpsMetadata` left on against an HTTP dev instance** (typical: `The MetadataAddress or Authority must use HTTPS unless disabled for development`), or switched off in production.
5. **No keys inside Docker:** the API cannot reach `MetadataAddress` (typical: `IDX10500: Signature validation failed. No security keys were provided`). Check the address from the API's own point of view.

### 1.3 Swagger and OpenAPI for the bearer scheme

Source: Microsoft Learn, *Customize OpenAPI documents* (the document transformer sample with `IAuthenticationSchemeProvider`; package `Microsoft.AspNetCore.OpenApi`). It declares the scheme `Bearer` as an HTTP bearer scheme in the document so that tools such as Swagger UI, Scalar or code generators know that the API takes a token. Adapted from that sample:

```csharp
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

// In Program.cs, before Build():
//   builder.Services.AddOpenApi(options => options.AddDocumentTransformer<BearerSecuritySchemeTransformer>());
// After Build():
//   if (app.Environment.IsDevelopment()) { app.MapOpenApi(); }

internal sealed class BearerSecuritySchemeTransformer(IAuthenticationSchemeProvider authenticationSchemeProvider)
    : IOpenApiDocumentTransformer
{
    public async Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken cancellationToken)
    {
        var authenticationSchemes = await authenticationSchemeProvider.GetAllSchemesAsync();
        if (authenticationSchemes.Any(authScheme => authScheme.Name == "Bearer"))
        {
            var securitySchemes = new Dictionary<string, IOpenApiSecurityScheme>
            {
                ["Bearer"] = new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    In = ParameterLocation.Header,
                    BearerFormat = "Json Web Token"
                }
            };
            document.Components ??= new OpenApiComponents();
            document.Components.SecuritySchemes = securitySchemes;
        }
    }
}
```

This declares the scheme; it does not mark each operation as requiring it. The Microsoft page's sample stops at the scheme, and I did not check the current way to add the per-operation requirement, so use an operation transformer from the same page or write the requirement in your hand-made `openapi.yaml` (section 8). The `Microsoft.OpenApi` types changed between major versions (the sample above uses `IOpenApiSecurityScheme`); build against the version your SDK brings.

### 1.4 ASP.NET Core Identity is not an OIDC provider

The names are confusing, so say it plainly: **ASP.NET Core Identity is a local user store with a sign-in UI; it is not a replacement for an OpenID Connect provider such as Keycloak.**

- **What it is:** a membership system inside your app. It keeps users, password hashes, roles, claims, lockout and two-factor settings in your own database tables (usually through EF Core) and signs users in with a **cookie** for that one app. It can also use external logins (Google and others) and passkeys.
- **What it is not:** an authorization server. It does not implement the authorization code flow for other clients, discovery, a JWKS, client registration or refresh-token rules. Microsoft's page *How to use Identity to secure a Web API backend for SPAs* says it plainly: the optional tokens of the Identity API endpoints "aren't standard JSON Web Tokens (JWTs)", they are "proprietary to the ASP.NET Core identity platform", and the option "isn't intended to be a full-featured identity service provider or token server". The same page recommends cookies for browser apps.

| | ASP.NET Core Identity | Keycloak |
|---|---|---|
| Fits | One ASP.NET Core app (or a few under one cookie domain) that owns its users; no SSO; no third-party or mobile clients that need standard tokens; the team wants no extra server | Several apps and APIs (SPA, mobile, desktop, backends in different languages) sharing users; SSO and single logout; MFA, passkeys, social login, LDAP or SAML federation; one admin console and audit trail |
| Token for other services | None that is standard | Signed JWTs (and opaque options) that any language can validate |
| Operations | Your app and your database | One more service to run, secure and back up ([06](06-operate-and-harden.md)) |
| Risk | You own password storage, reset flows, brute-force defence and every future sign-in method | You own an identity server's availability and upgrades |

Do not run both for the same people: two password stores means two places to breach and two resets. If you choose Keycloak, your ASP.NET Core API needs **no Identity tables at all**: it validates bearer tokens (section 1.2) and, if it wants a profile row per user, keys it by the token's `sub` (the capstone's `users.id` is the Keycloak `sub`). Choose Identity when the app is small and self-contained and will stay so; choose Keycloak as soon as a second client, a second app or enterprise sign-in appears, because moving users out of an Identity table later is the harder path.

### 1.5 A server-rendered ASP.NET Core app signing in to Keycloak

Where users sign in on pages of the ASP.NET Core app itself, use the cookie plus OpenID Connect handlers (Microsoft: *Configure OpenID Connect web authentication*, which the JWT page links to). The client in Keycloak is **confidential**; its **Valid redirect URIs** is `https://app.example.com/signin-oidc` (the default `CallbackPath`) and its **Valid post logout redirect URIs** is `https://app.example.com/signout-callback-oidc` (the default `SignedOutCallbackPath`).

```csharp
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;

builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = OpenIdConnectDefaults.AuthenticationScheme;
    })
    .AddCookie(options =>
    {
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    })
    .AddOpenIdConnect(options =>
    {
        options.Authority = builder.Configuration["Oidc:Issuer"];   // https://sso.example.com/realms/myrealm
        options.ClientId = builder.Configuration["Oidc:ClientId"];  // myapp-web-server
        options.ClientSecret = builder.Configuration["Oidc:ClientSecret"];
        options.ResponseType = "code";
        options.UsePkce = true;
        options.SaveTokens = true;
        options.MapInboundClaims = false;
        options.Scope.Add("profile");
        options.TokenValidationParameters.NameClaimType = "preferred_username";
    });
```

`SaveTokens = true` stores the tokens in the cookie ticket so `HttpContext.GetTokenAsync("access_token")` can call an API for the user (Microsoft's page). The secret belongs in a secret store or an environment variable, never in the repository. For a larger cookie, keep the tokens in a server-side ticket store.

## 2. Python: FastAPI with PyJWT

Source: the PyJWT documentation (`PyJWKClient`, `get_signing_key_from_jwt`, `jwt.decode` with `audience`, `issuer`, `leeway`, and the `require` option), FastAPI's `OAuth2AuthorizationCodeBearer`, and the repository's `backend-python` identity chapter (PyJWT 2.15.1, which uses `lifespan`, `cooldown_duration` and `timeout` on `PyJWKClient`). `PyJWKClient` caches the key set, re-fetches on an unknown `kid` after a cool-down, and only returns keys whose `use` is `sig` (or absent), so Keycloak's encryption key is skipped. Install: `pip install fastapi uvicorn "pyjwt[crypto]"` (RS256 needs the `cryptography` package, per the PyJWT docs).

**File: `auth.py`**

```python
import os

import jwt
from fastapi import Depends, HTTPException, status
from fastapi.security import OAuth2AuthorizationCodeBearer

ISSUER = os.environ["TOKEN_ISSUER"]
AUDIENCE = os.environ["TOKEN_AUDIENCE"]
JWKS_URL = os.environ["JWKS_URL"]
PUBLIC_REALM_URL = os.environ.get("PUBLIC_REALM_URL", ISSUER)

# Extracts "Authorization: Bearer <token>" and lets Swagger UI offer an Authorize button (section 8).
oauth2_scheme = OAuth2AuthorizationCodeBearer(
    authorizationUrl=PUBLIC_REALM_URL + "/protocol/openid-connect/auth",
    tokenUrl=PUBLIC_REALM_URL + "/protocol/openid-connect/token",
    scopes={"myapp:read": "Read data", "myapp:write": "Change data"},
    auto_error=False,
)

jwks_client = jwt.PyJWKClient(JWKS_URL, lifespan=300, cooldown_duration=30, timeout=5)


def current_claims(token: str | None = Depends(oauth2_scheme)) -> dict:
    if token is None:
        raise HTTPException(
            status.HTTP_401_UNAUTHORIZED,
            "missing bearer token",
            headers={"WWW-Authenticate": "Bearer"},
        )
    try:
        signing_key = jwks_client.get_signing_key_from_jwt(token)
        return jwt.decode(
            token,
            signing_key.key,
            algorithms=["RS256"],
            audience=AUDIENCE,
            issuer=ISSUER,
            leeway=30,
            options={"require": ["exp", "iss", "aud", "sub"]},
        )
    except jwt.PyJWKClientConnectionError:
        raise HTTPException(status.HTTP_503_SERVICE_UNAVAILABLE, "cannot fetch the signing keys")
    except jwt.PyJWTError:
        raise HTTPException(
            status.HTTP_401_UNAUTHORIZED,
            "invalid token",
            headers={"WWW-Authenticate": 'Bearer error="invalid_token"'},
        )


def realm_roles(claims: dict) -> list[str]:
    realm_access = claims.get("realm_access")
    roles = realm_access.get("roles", []) if isinstance(realm_access, dict) else []
    return [role for role in roles if isinstance(role, str)]


def require_role(role: str):
    def checker(claims: dict = Depends(current_claims)) -> dict:
        if role not in realm_roles(claims):
            raise HTTPException(status.HTTP_403_FORBIDDEN, "role required: " + role)
        return claims

    return checker


def require_scope(scope: str):
    def checker(claims: dict = Depends(current_claims)) -> dict:
        if scope not in claims.get("scope", "").split():
            raise HTTPException(status.HTTP_403_FORBIDDEN, "scope required: " + scope)
        return claims

    return checker
```

**File: `main.py`**

```python
from fastapi import Depends, FastAPI

from auth import current_claims, realm_roles, require_role, require_scope

app = FastAPI(
    swagger_ui_init_oauth={
        "clientId": "myapp-swagger",
        "usePkceWithAuthorizationCodeGrant": True,
    }
)


@app.get("/me")
def me(claims: dict = Depends(current_claims)) -> dict:
    return {"sub": claims["sub"], "roles": realm_roles(claims)}


@app.get("/data")
def data(claims: dict = Depends(require_scope("myapp:read"))) -> dict:
    return {"ok": True}


@app.post("/admin/report")
def report(claims: dict = Depends(require_role("admin"))) -> dict:
    return {"started": True}
```

Environment (local, API on the host): `TOKEN_ISSUER=http://localhost:8080/realms/myrealm`, `TOKEN_AUDIENCE=myapp-api`, `JWKS_URL=http://localhost:8080/realms/myrealm/protocol/openid-connect/certs`. In Docker, `JWKS_URL` becomes `http://keycloak:8080/realms/myrealm/protocol/openid-connect/certs` while `TOKEN_ISSUER` stays the public value. Run: `uvicorn main:app --port 8000`.

| Piece | Why |
|---|---|
| `def` (not `async def`) dependencies | `PyJWKClient` does a blocking HTTP request when its cache is empty. FastAPI runs plain `def` dependencies in a thread pool, so the event loop is not blocked. |
| `OAuth2AuthorizationCodeBearer(auto_error=False)` | Reads the bearer token and documents the OAuth2 scheme in `/docs`; with `auto_error=False` it returns `None` when there is no token, so we send our own 401 with `WWW-Authenticate`. |
| `algorithms=["RS256"]` | Hard-coded. The PyJWT docs warn never to compute `algorithms` from the token's own header (RFC 8725). |
| `audience=AUDIENCE`, `issuer=ISSUER` | `aud` may be a string or a list in the token; PyJWT accepts either. `issuer` compares exactly. |
| `options={"require": [...]}` | A token without `exp`, `iss`, `aud` or `sub` is rejected instead of silently accepted. |
| `leeway=30` | Seconds of clock difference tolerated (default 0). |
| 503 for `PyJWKClientConnectionError` | Keycloak being unreachable is not the caller's fault: do not answer 401. |
| `realm_roles` | The nested `realm_access.roles` claim; `isinstance` checks keep a malformed claim from raising `AttributeError` (a 500). |

**Common mistakes**

1. **No audience mapper in Keycloak:** the token has no `aud` for your API; `jwt.decode` raises `InvalidAudienceError` (the message is `Audience doesn't match`, typical) or `MissingRequiredClaimError`. Fix the client scope.
2. **JWKS URL not reachable from the container**, or the issuer set to the internal address: use the internal address for the key download and keep `TOKEN_ISSUER` public; typical error `PyJWKClientConnectionError`.
3. **Trusting the ID token or an unsigned/HS256 token:** pin RS256 and use the access token.
4. **Reading roles at the top level** (`claims["roles"]`): with the default `roles` scope they are in `realm_access.roles`.

## 3. Go with go-oidc

Source: the `coreos/go-oidc` v3 package on pkg.go.dev (`oidc.NewRemoteKeySet`, `oidc.NewVerifier(issuerURL, keySet, config)`, `oidc.Config` with `ClientID` and `SupportedSigningAlgs`, `IDTokenVerifier.Verify`). `NewRemoteKeySet(ctx, jwksURL)` downloads and caches the keys from the address you give; `NewVerifier` takes the **issuer as a plain string** and the key set separately, so no discovery request is needed and the JWKS address can differ from the issuer (the container case). The verifier checks the signature, `iss` (equal to the string), `aud` (must contain `ClientID`) and expiry; with `NewVerifier` the signing algorithms default to RS256, and `SupportedSigningAlgs` makes that explicit. The library is written for ID tokens; Keycloak's access tokens are JWTs with the same registered claims, so the check applies, but it does not look at the token type. The repository's `backend-go` chapter uses `golang-jwt/jwt/v5` with its own JWKS cache instead (and a cool-down for unknown `kid`s); both are fine. Install: `go get github.com/coreos/go-oidc/v3/oidc`.

**File: `auth/auth.go`**

```go
package auth

import (
	"context"
	"net/http"
	"slices"
	"strings"

	"github.com/coreos/go-oidc/v3/oidc"
)

type Claims struct {
	Subject     string `json:"sub"`
	Username    string `json:"preferred_username"`
	Scope       string `json:"scope"`
	RealmAccess struct {
		Roles []string `json:"roles"`
	} `json:"realm_access"`
}

func (c Claims) HasRole(role string) bool {
	return slices.Contains(c.RealmAccess.Roles, role)
}

func (c Claims) HasScope(scope string) bool {
	return slices.Contains(strings.Fields(c.Scope), scope)
}

type contextKey struct{}

type Verifier struct {
	verifier *oidc.IDTokenVerifier
}

// New does no network call. ctx must live as long as the process: the key set uses it for later downloads.
// issuer must equal the "iss" of the tokens exactly (no trailing slash for Keycloak).
func New(ctx context.Context, issuer, jwksURL, audience string) *Verifier {
	keys := oidc.NewRemoteKeySet(ctx, jwksURL)
	return &Verifier{verifier: oidc.NewVerifier(issuer, keys, &oidc.Config{
		ClientID:             audience,
		SupportedSigningAlgs: []string{oidc.RS256},
	})}
}

func (v *Verifier) Middleware(next http.Handler) http.Handler {
	return http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
		raw, ok := strings.CutPrefix(r.Header.Get("Authorization"), "Bearer ")
		if !ok || raw == "" {
			w.Header().Set("WWW-Authenticate", "Bearer")
			http.Error(w, "missing bearer token", http.StatusUnauthorized)
			return
		}
		token, err := v.verifier.Verify(r.Context(), raw)
		if err != nil {
			w.Header().Set("WWW-Authenticate", `Bearer error="invalid_token"`)
			http.Error(w, "invalid token", http.StatusUnauthorized)
			return
		}
		var claims Claims
		if err := token.Claims(&claims); err != nil {
			http.Error(w, "invalid claims", http.StatusUnauthorized)
			return
		}
		next.ServeHTTP(w, r.WithContext(context.WithValue(r.Context(), contextKey{}, claims)))
	})
}

func FromContext(ctx context.Context) (Claims, bool) {
	claims, ok := ctx.Value(contextKey{}).(Claims)
	return claims, ok
}

func RequireRole(role string, next http.Handler) http.Handler {
	return http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
		claims, ok := FromContext(r.Context())
		if !ok || !claims.HasRole(role) {
			http.Error(w, "role required: "+role, http.StatusForbidden)
			return
		}
		next.ServeHTTP(w, r)
	})
}

func RequireScope(scope string, next http.Handler) http.Handler {
	return http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
		claims, ok := FromContext(r.Context())
		if !ok || !claims.HasScope(scope) {
			http.Error(w, "scope required: "+scope, http.StatusForbidden)
			return
		}
		next.ServeHTTP(w, r)
	})
}
```

**File: `main.go`**

```go
package main

import (
	"context"
	"log"
	"net/http"
	"os"

	"example.com/myapi/auth"
)

func main() {
	verifier := auth.New(context.Background(),
		os.Getenv("KEYCLOAK_ISSUER"),   // https://sso.example.com/realms/myrealm
		os.Getenv("KEYCLOAK_JWKS_URL"), // https://sso.example.com/realms/myrealm/protocol/openid-connect/certs
		os.Getenv("KEYCLOAK_AUDIENCE")) // myapp-api

	mux := http.NewServeMux()
	mux.Handle("/data", auth.RequireScope("myapp:read", http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
		w.Write([]byte(`{"ok":true}`))
	})))
	mux.Handle("/admin/report", auth.RequireRole("admin", http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
		w.Write([]byte(`{"started":true}`))
	})))
	log.Fatal(http.ListenAndServe(":8000", verifier.Middleware(mux)))
}
```

(Go 1.21 or newer for `slices`; `strings.CutPrefix` needs 1.20. The module path `example.com/myapi` is a placeholder. The middleware wraps the whole mux; if some routes are public, such as `/health`, register them on a separate mux outside it.)

**Common mistakes**

1. **Issuer with a trailing slash** (or `127.0.0.1` for `localhost`): every token fails with an issuer error from `Verify` (the library message names both strings; the exact text is in its source).
2. **Audience missing from the token:** `Verify` fails with an audience error. The cause is the Keycloak client scope, not the Go code.
3. **Keys unreachable:** the first request fails because `NewRemoteKeySet` downloads lazily; there is no start-up failure to catch, so add a health check that decodes one token, or fetch the JWKS once at start-up yourself.
4. **Unknown `kid` flood:** each unknown key ID makes the key set ask Keycloak again; check the behaviour of your library version, and rate-limit unauthenticated traffic or use the capstone's cache with a cool-down.

## 4. Rust with jsonwebtoken, reqwest and axum

Source: the `jsonwebtoken` documentation and the repository's `backend-rust` identity chapter, which runs this validator against the capstone realm (it pins `jsonwebtoken` 12 with the `rust_crypto` feature, `reqwest` 0.13). Facts from them: `decode_header` reads the header (including `kid`) **without verifying anything**; `DecodingKey::from_jwk` builds the key from a JWK; `Validation::new(Algorithm::RS256)` fixes the algorithm; `set_issuer` and `set_audience` take lists; `set_required_spec_claims` makes `aud` and friends mandatory (**`aud` is validated only if the token has one** unless you require it); `leeway` is in seconds. Since version 10 the crate needs a crypto provider chosen by a feature (`rust_crypto` or `aws_lc_rs`); enable exactly one.

**File: `Cargo.toml`** (the dependencies)

```toml
[dependencies]
axum = "0.8"
jsonwebtoken = { version = "12", default-features = false, features = ["rust_crypto"] }
reqwest = { version = "0.13", default-features = false, features = ["json"] }
serde = { version = "1", features = ["derive"] }
tokio = { version = "1", features = ["macros", "net", "rt-multi-thread", "sync", "time"] }
```

`default-features = false` on `reqwest` removes TLS: for an `https` JWKS address add the feature `rustls` (`features = ["json", "rustls"]`, as the capstone chapter says).

**File: `src/auth.rs`**

```rust
use std::collections::HashMap;
use std::time::{Duration, Instant};

use jsonwebtoken::jwk::{JwkSet, KeyAlgorithm, PublicKeyUse};
use jsonwebtoken::{decode, decode_header, Algorithm, DecodingKey, Validation};
use serde::Deserialize;
use tokio::sync::{Mutex, RwLock};

/// Keycloak is asked for its keys again at most this often when a token names an unknown key.
const REFETCH_COOLDOWN: Duration = Duration::from_secs(10);

#[derive(Clone, Debug, Default, Deserialize)]
pub struct RealmAccess {
    #[serde(default)]
    pub roles: Vec<String>,
}

#[derive(Clone, Debug, Deserialize)]
pub struct Claims {
    pub sub: String,
    #[serde(default)]
    pub scope: String,
    #[serde(default)]
    pub realm_access: RealmAccess,
}

impl Claims {
    pub fn has_role(&self, role: &str) -> bool {
        self.realm_access.roles.iter().any(|r| r == role)
    }

    pub fn has_scope(&self, scope: &str) -> bool {
        self.scope.split_whitespace().any(|s| s == scope)
    }
}

pub enum AuthError {
    Invalid,
    Unavailable,
}

pub struct Authenticator {
    http: reqwest::Client,
    jwks_url: String,
    validation: Validation,
    keys: RwLock<HashMap<String, DecodingKey>>,
    last_fetch: Mutex<Option<Instant>>,
}

impl Authenticator {
    pub fn new(issuer: &str, audience: &str, jwks_url: &str) -> Self {
        // Only RS256 is accepted: a token with `alg: none` or an HMAC `alg` is rejected before any key is used.
        let mut validation = Validation::new(Algorithm::RS256);
        validation.set_issuer(&[issuer]);
        validation.set_audience(&[audience]);
        validation.set_required_spec_claims(&["exp", "iss", "aud", "sub"]);
        validation.validate_nbf = true;
        validation.leeway = 30;
        let http = reqwest::Client::builder()
            .timeout(Duration::from_secs(5))
            .build()
            .expect("HTTP client");
        Self {
            http,
            jwks_url: jwks_url.to_owned(),
            validation,
            keys: RwLock::default(),
            last_fetch: Mutex::default(),
        }
    }

    pub async fn verify(&self, token: &str) -> Result<Claims, AuthError> {
        let header = decode_header(token).map_err(|_| AuthError::Invalid)?;
        let kid = header.kid.ok_or(AuthError::Invalid)?;
        let key = self.key(&kid).await?;
        decode::<Claims>(token, &key, &self.validation)
            .map(|data| data.claims)
            .map_err(|_| AuthError::Invalid)
    }

    async fn key(&self, kid: &str) -> Result<DecodingKey, AuthError> {
        if let Some(key) = self.keys.read().await.get(kid) {
            return Ok(key.clone());
        }
        // Unknown key id: one task at a time asks Keycloak, and not more often than the cooldown allows.
        let mut last = self.last_fetch.lock().await;
        if let Some(key) = self.keys.read().await.get(kid) {
            return Ok(key.clone());
        }
        if last.is_some_and(|at| at.elapsed() < REFETCH_COOLDOWN) {
            return Err(AuthError::Invalid);
        }
        *last = Some(Instant::now());
        let fetched = self.fetch_keys().await.map_err(|_| AuthError::Unavailable)?;
        let key = fetched.get(kid).cloned();
        *self.keys.write().await = fetched;
        key.ok_or(AuthError::Invalid)
    }

    async fn fetch_keys(&self) -> Result<HashMap<String, DecodingKey>, reqwest::Error> {
        let set: JwkSet = self
            .http
            .get(&self.jwks_url)
            .send()
            .await?
            .error_for_status()?
            .json()
            .await?;
        // Keycloak's key set can hold an encryption key; keep only RS256 signing keys.
        let keys = set
            .keys
            .iter()
            .filter(|jwk| !matches!(jwk.common.public_key_use, Some(PublicKeyUse::Encryption)))
            .filter(|jwk| matches!(jwk.common.key_algorithm, None | Some(KeyAlgorithm::RS256)))
            .filter_map(|jwk| Some((jwk.common.key_id.clone()?, DecodingKey::from_jwk(jwk).ok()?)))
            .collect();
        Ok(keys)
    }
}
```

**File: `src/main.rs`**

```rust
mod auth;

use std::sync::Arc;

use axum::extract::{Request, State};
use axum::http::{header, StatusCode};
use axum::middleware::{self, Next};
use axum::response::Response;
use axum::routing::get;
use axum::{Extension, Router};

use auth::{AuthError, Authenticator, Claims};

async fn require_auth(
    State(authenticator): State<Arc<Authenticator>>,
    mut request: Request,
    next: Next,
) -> Result<Response, StatusCode> {
    let token = request
        .headers()
        .get(header::AUTHORIZATION)
        .and_then(|value| value.to_str().ok())
        .and_then(|value| value.strip_prefix("Bearer "))
        .ok_or(StatusCode::UNAUTHORIZED)?
        .to_owned();
    let claims = authenticator.verify(&token).await.map_err(|error| match error {
        AuthError::Invalid => StatusCode::UNAUTHORIZED,
        AuthError::Unavailable => StatusCode::SERVICE_UNAVAILABLE,
    })?;
    request.extensions_mut().insert(claims);
    Ok(next.run(request).await)
}

async fn me(Extension(claims): Extension<Claims>) -> String {
    claims.sub
}

async fn report(Extension(claims): Extension<Claims>) -> Result<&'static str, StatusCode> {
    if claims.has_role("admin") && claims.has_scope("myapp:write") {
        Ok("started")
    } else {
        Err(StatusCode::FORBIDDEN)
    }
}

#[tokio::main]
async fn main() {
    let authenticator = Arc::new(Authenticator::new(
        &std::env::var("TOKEN_ISSUER").expect("TOKEN_ISSUER"),
        &std::env::var("TOKEN_AUDIENCE").expect("TOKEN_AUDIENCE"),
        &std::env::var("JWKS_URL").expect("JWKS_URL"),
    ));
    let app = Router::new()
        .route("/me", get(me))
        .route("/admin/report", get(report))
        .route_layer(middleware::from_fn_with_state(authenticator, require_auth));
    let listener = tokio::net::TcpListener::bind("0.0.0.0:8000").await.expect("bind");
    axum::serve(listener, app).await.expect("serve");
}
```

What it does: `require_auth` takes the bearer token, verifies it, stores the `Claims` in the request extensions and lets the handler read them with `Extension<Claims>`; invalid gives 401, Keycloak unreachable gives 503, a missing role or scope is decided inside the handler (403). The 401 here has no `WWW-Authenticate` header and no body: add them in a real service (see the capstone's error type). Binding to `0.0.0.0` is for containers; bind `127.0.0.1` on a laptop. Not run.

**Common mistakes**

1. **`aud` not required:** with the default `required_spec_claims` a token **without** an audience passes the audience check. The code above requires `exp`, `iss`, `aud` and `sub`.
2. **`Validation::default()`** (its algorithm is HS256): always `Validation::new(Algorithm::RS256)`.
3. **Using `decode_header` as if it verified:** it does not. Only `decode` with the key and validation proves anything.
4. **No crypto provider feature on `jsonwebtoken`:** the first `decode` panics (the capstone chapter says so); enable `rust_crypto` or `aws_lc_rs`.

## 5. Node and Express with jose

Source: the `jose` documentation (`createRemoteJWKSet`, `jwtVerify` with `issuer`, `audience`, `algorithms`, `clockTolerance`, `requiredClaims`) and Express 5 (async middleware errors reach the error handler). `createRemoteJWKSet` fetches the key set when needed, caches it and, on an unknown `kid`, re-fetches subject to a cool-down (the options `cooldownDuration`, `cacheMaxAge`, `timeoutDuration` tune this). Install: `npm install express jose`.

**File: `server.mjs`**

```javascript
import express from "express";
import { createRemoteJWKSet, jwtVerify } from "jose";

const issuer = process.env.OIDC_ISSUER; // https://sso.example.com/realms/myrealm
const audience = process.env.OIDC_AUDIENCE; // myapp-api
const jwks = createRemoteJWKSet(new URL(process.env.OIDC_JWKS_URL));

async function authenticate(req, res, next) {
  const [scheme, token] = (req.get("authorization") ?? "").split(" ");
  if (scheme?.toLowerCase() !== "bearer" || !token) {
    res.set("WWW-Authenticate", "Bearer");
    return res.status(401).json({ error: "missing bearer token" });
  }
  try {
    const { payload } = await jwtVerify(token, jwks, {
      issuer,
      audience,
      algorithms: ["RS256"],
      clockTolerance: 30,
      requiredClaims: ["exp", "iss", "aud", "sub"],
    });
    req.auth = payload;
    next();
  } catch {
    res.set("WWW-Authenticate", 'Bearer error="invalid_token"');
    res.status(401).json({ error: "invalid token" });
  }
}

const roles = (auth) => auth.realm_access?.roles ?? [];
const scopes = (auth) => String(auth.scope ?? "").split(" ").filter(Boolean);

const requireRole = (role) => (req, res, next) =>
  roles(req.auth).includes(role) ? next() : res.status(403).json({ error: `role required: ${role}` });

const requireScope = (scope) => (req, res, next) =>
  scopes(req.auth).includes(scope) ? next() : res.status(403).json({ error: `scope required: ${scope}` });

const app = express();
app.get("/health", (req, res) => res.json({ ok: true }));
app.use(authenticate);
app.get("/me", (req, res) => res.json({ sub: req.auth.sub, roles: roles(req.auth) }));
app.get("/data", requireScope("myapp:read"), (req, res) => res.json({ ok: true }));
app.post("/admin/report", requireRole("admin"), (req, res) => res.json({ started: true }));

app.listen(8000);
```

Why: public routes (`/health`) go before `app.use(authenticate)`; `algorithms` pins RS256; `requiredClaims` rejects tokens without an audience; every failure of `jwtVerify` (bad signature, wrong issuer or audience, expiry) becomes a 401, but a key-download failure also lands there, so in a real service look at `error.code` (`jose` raises `ERR_JWKS_TIMEOUT` for a timeout) and answer 503. Not run.

**A server-rendered web app with openid-client (confidential client).** Source: the `openid-client` README and API reference (version 6: `discovery`, `buildAuthorizationUrl`, `authorizationCodeGrant`, `buildEndSessionUrl`, `randomPKCECodeVerifier`, `calculatePKCECodeChallenge`, `randomState`). In Keycloak create a client with **Client authentication** On, **Standard flow** on, one exact redirect URI `https://app.example.com/callback`, post logout redirect `https://app.example.com/`, and keep the **Client secret** (tab **Credentials**) in the server's environment. `discovery` takes the **issuer** and checks that the document's issuer equals it; passing the discovery document URL directly disables that check and is not recommended (README). By default the library only talks to HTTPS endpoints: `allowInsecureRequests` is for local development only. Install: `npm install express express-session openid-client`.

**File: `webapp.mjs`**

```javascript
import express from "express";
import session from "express-session";
import * as client from "openid-client";

const baseUrl = process.env.BASE_URL; // https://app.example.com
const redirectUri = `${baseUrl}/callback`;
const insecure = baseUrl.startsWith("http://"); // local development only

const config = await client.discovery(
  new URL(process.env.OIDC_ISSUER), // https://sso.example.com/realms/myrealm
  process.env.OIDC_CLIENT_ID,
  process.env.OIDC_CLIENT_SECRET,
  undefined,
  insecure ? { execute: [client.allowInsecureRequests] } : undefined,
);

const app = express();
app.set("trust proxy", 1); // behind a reverse proxy, so secure cookies work
app.use(
  session({
    secret: process.env.SESSION_SECRET,
    resave: false,
    saveUninitialized: false,
    cookie: { httpOnly: true, secure: !insecure, sameSite: "lax" },
  }),
);

app.get("/login", async (req, res) => {
  const codeVerifier = client.randomPKCECodeVerifier();
  const state = client.randomState();
  req.session.oidc = { codeVerifier, state };
  const url = client.buildAuthorizationUrl(config, {
    redirect_uri: redirectUri,
    scope: "openid profile email",
    code_challenge: await client.calculatePKCECodeChallenge(codeVerifier),
    code_challenge_method: "S256",
    state,
  });
  res.redirect(url.href);
});

app.get("/callback", async (req, res) => {
  const saved = req.session.oidc;
  if (!saved) return res.status(400).send("No sign-in in progress");
  const currentUrl = new URL(req.originalUrl, baseUrl);
  const tokens = await client.authorizationCodeGrant(config, currentUrl, {
    pkceCodeVerifier: saved.codeVerifier,
    expectedState: saved.state,
    idTokenExpected: true,
  });
  const claims = tokens.claims();
  req.session.user = { sub: claims.sub, name: claims.preferred_username };
  req.session.idToken = tokens.id_token;
  req.session.accessToken = tokens.access_token;
  delete req.session.oidc;
  res.redirect("/");
});

app.get("/", (req, res) => {
  if (!req.session.user) return res.send('<a href="/login">Log in</a>');
  res.send(`Hello ${req.session.user.name} <a href="/logout">Log out</a>`);
});

app.get("/logout", (req, res) => {
  const idToken = req.session.idToken;
  req.session.destroy(() => {
    const url = client.buildEndSessionUrl(config, {
      post_logout_redirect_uri: `${baseUrl}/`,
      id_token_hint: idToken,
    });
    res.redirect(url.href);
  });
});

app.listen(3000);
```

| Piece | Why |
|---|---|
| `discovery(new URL(issuer), id, secret)` | Reads the discovery document from the issuer and validates the issuer. The secret makes this a confidential client (default client authentication method). |
| PKCE even for a confidential client | Costs nothing and protects the code (RFC 9700). The verifier and state live in the **server session**. |
| `expectedState` | Rejects a callback that does not belong to this sign-in (CSRF). |
| `tokens.claims()` | The validated **ID token** claims. Roles are not there by default; the server calls APIs with `access_token` (kept in the session, never sent to the browser), and the API decides. |
| `trust proxy` and `secure` cookies | Behind HTTPS termination Express must trust the proxy to see HTTPS and set the secure cookie. |
| `buildEndSessionUrl` | RP-initiated logout with `id_token_hint` and a registered post logout redirect URI ([04 section 8](04-connect-your-project.md)). |

Keep tokens on the server and call APIs from the server: this is also the shape of the **backend for frontend** that [04a section 4](04a-clients-spa-mobile-desktop.md) recommends for sensitive SPAs (add a route that forwards `/api/*` with the stored access token and refreshes it with `client.refreshTokenGrant(config, refreshToken)`). The default `express-session` store is in memory and is not meant for production.

**Common mistakes**

1. **Sessions lost behind HTTPS:** `trust proxy` not set, or the cookie `secure` flag against an HTTP origin: the callback finds no `req.session.oidc`.
2. **Redirect URI differs from `BASE_URL`** (trailing slash, port, scheme): Keycloak's "Invalid parameter: redirect_uri" page (typical text).
3. **Passing the discovery document URL** instead of the issuer to `discovery`: it works but skips the issuer check (the library says so).

## 6. Java: Spring Security resource server (short)

Source: the Spring Security reference *OAuth 2.0 Resource Server JWT*, and the Keycloak page *Planning for securing applications and services*, which lists Spring Boot as the recommended Java route (its quickstart `spring/rest-authz-resource-server`) instead of a Keycloak adapter. Dependencies: your web starter plus the resource-server starter (in Spring Boot 4 `spring-boot-starter-security-oauth2-resource-server`; Spring Boot 3 used `spring-boot-starter-oauth2-resource-server`; check the name for your version).

**File: `src/main/resources/application.yml`**

```yaml
app:
  issuer: https://sso.example.com/realms/myrealm
  jwks-uri: https://sso.example.com/realms/myrealm/protocol/openid-connect/certs
  audience: myapp-api
```

**File: `SecurityConfig.java`**

```java
package com.example.api;

import java.util.ArrayList;
import java.util.Collection;
import java.util.List;
import java.util.Map;

import org.springframework.beans.factory.annotation.Value;
import org.springframework.context.annotation.Bean;
import org.springframework.context.annotation.Configuration;
import org.springframework.security.config.annotation.web.builders.HttpSecurity;
import org.springframework.security.config.http.SessionCreationPolicy;
import org.springframework.security.core.GrantedAuthority;
import org.springframework.security.core.authority.SimpleGrantedAuthority;
import org.springframework.security.oauth2.core.DelegatingOAuth2TokenValidator;
import org.springframework.security.oauth2.core.OAuth2TokenValidator;
import org.springframework.security.oauth2.jwt.Jwt;
import org.springframework.security.oauth2.jwt.JwtClaimNames;
import org.springframework.security.oauth2.jwt.JwtClaimValidator;
import org.springframework.security.oauth2.jwt.JwtDecoder;
import org.springframework.security.oauth2.jwt.JwtValidators;
import org.springframework.security.oauth2.jwt.NimbusJwtDecoder;
import org.springframework.security.oauth2.server.resource.authentication.JwtAuthenticationConverter;
import org.springframework.security.web.SecurityFilterChain;

@Configuration
public class SecurityConfig {

    @Bean
    SecurityFilterChain api(HttpSecurity http) throws Exception {
        http.authorizeHttpRequests(auth -> auth
                .requestMatchers("/actuator/health").permitAll()
                .requestMatchers("/admin/**").hasRole("admin")
                .requestMatchers("/data/**").hasAuthority("SCOPE_myapp:read")
                .anyRequest().authenticated())
            .oauth2ResourceServer(oauth -> oauth.jwt(jwt -> jwt.jwtAuthenticationConverter(converter())))
            .sessionManagement(session -> session.sessionCreationPolicy(SessionCreationPolicy.STATELESS))
            .csrf(csrf -> csrf.disable());
        return http.build();
    }

    @Bean
    JwtDecoder jwtDecoder(
            @Value("${app.issuer}") String issuer,
            @Value("${app.jwks-uri}") String jwksUri,
            @Value("${app.audience}") String audience) {
        NimbusJwtDecoder decoder = NimbusJwtDecoder.withJwkSetUri(jwksUri).build();
        OAuth2TokenValidator<Jwt> audienceValidator =
                new JwtClaimValidator<List<String>>(JwtClaimNames.AUD, aud -> aud != null && aud.contains(audience));
        decoder.setJwtValidator(new DelegatingOAuth2TokenValidator<>(
                JwtValidators.createDefaultWithIssuer(issuer), audienceValidator));
        return decoder;
    }

    private static JwtAuthenticationConverter converter() {
        JwtAuthenticationConverter converter = new JwtAuthenticationConverter();
        converter.setJwtGrantedAuthoritiesConverter(SecurityConfig::authorities);
        converter.setPrincipalClaimName("preferred_username");
        return converter;
    }

    // ROLE_<role> for every entry of realm_access.roles, SCOPE_<scope> for every word of the scope claim.
    private static Collection<GrantedAuthority> authorities(Jwt jwt) {
        List<GrantedAuthority> result = new ArrayList<>();
        Object realmAccess = jwt.getClaim("realm_access");
        if (realmAccess instanceof Map<?, ?> map && map.get("roles") instanceof Collection<?> roles) {
            for (Object role : roles) {
                result.add(new SimpleGrantedAuthority("ROLE_" + role));
            }
        }
        String scope = jwt.getClaimAsString("scope");
        if (scope != null) {
            for (String word : scope.split(" ")) {
                if (!word.isBlank()) {
                    result.add(new SimpleGrantedAuthority("SCOPE_" + word));
                }
            }
        }
        return result;
    }
}
```

Why: `NimbusJwtDecoder.withJwkSetUri` downloads and caches the keys from the address you give (the container case: internal JWKS address, public issuer); `createDefaultWithIssuer(issuer)` checks `iss` equals the string and the timestamps; the `JwtClaimValidator` is the audience check (Spring's own docs show this pattern; Boot's `issuer-uri` property alone checks the issuer but not the audience); the converter does the Keycloak-specific work of reading `realm_access.roles`, because Spring's default converter only reads `scope`; CSRF protection is disabled because the API uses no cookies. If you add the flat `roles` mapper of [04 section 7](04-connect-your-project.md), Spring's `setAuthoritiesClaimName("roles")` with `setAuthorityPrefix("ROLE_")` replaces the loop. Not run.

## 7. Machine to machine: client credentials, token exchange, introspection

### 7.1 A service calls your API (client credentials)

In Keycloak: a client with **Client authentication** On and **Service accounts roles** on (**Capability config**); in its **Client scopes** tab give it the audience scope (and a scope such as `myapp:write`), and in the **Service accounts roles** tab give it roles; leave **Standard flow** off. The tab **Credentials** shows the secret ([04 section 8](04-connect-your-project.md)). The token request has no user and no redirect:

**File: `service_token.py`** (standard library only)

```python
import json
import os
import time
import urllib.parse
import urllib.request

TOKEN_URL = os.environ["TOKEN_URL"]  # https://sso.example.com/realms/myrealm/protocol/openid-connect/token
CLIENT_ID = os.environ["CLIENT_ID"]  # myapp-worker
CLIENT_SECRET = os.environ["CLIENT_SECRET"]


class ServiceToken:
    """Fetches an access token with the client credentials grant and reuses it until shortly before it expires."""

    def __init__(self) -> None:
        self._token = ""
        self._expires_at = 0.0

    def get(self) -> str:
        if time.time() >= self._expires_at - 30:
            body = urllib.parse.urlencode({
                "grant_type": "client_credentials",
                "client_id": CLIENT_ID,
                "client_secret": CLIENT_SECRET,
            }).encode("ascii")
            request = urllib.request.Request(TOKEN_URL, data=body)
            with urllib.request.urlopen(request, timeout=10) as response:
                answer = json.load(response)
            self._token = answer["access_token"]
            self._expires_at = time.time() + int(answer["expires_in"])
        return self._token
```

The docs: only an access token is returned by default, with **no refresh token and no user session**; when it expires ask again (no logout needed). The secret sits in an environment variable or a secret store, never in the repository. The same API that serves users serves the worker, so its audience scope must be on this client too, and its `sub` is the service account user: authorize on the roles or scopes the service account holds and never treat it as a person. Keycloak also supports authenticating the client with a signed JWT instead of a secret (docs, *Client credentials*; see [05](05-beyond-oidc.md)).

### 7.2 One service calls another on behalf of the user (token exchange)

If `service1` must call `service2` for the user while the app must not call `service2` directly, give the app's token only `service1` as audience and let `service1` exchange it. Keycloak's **standard token exchange** (RFC 8693, version 2) is enabled by default in 26.x; you switch **Standard token exchange** on for the requesting client, which must be **confidential**, and the request is authenticated like any token request (docs, *Configuring and using token exchange*):

```text
POST /realms/myrealm/protocol/openid-connect/token
Authorization: Basic <base64(client_id:client_secret)>
Content-Type: application/x-www-form-urlencoded

grant_type=urn:ietf:params:oauth:grant-type:token-exchange
&subject_token=<the access token service1 received>
&subject_token_type=urn:ietf:params:oauth:token-type:access_token
&requested_token_type=urn:ietf:params:oauth:token-type:access_token
&audience=service2
```

The docs list the parameters (`scope`, `audience` and the rules for the audience of the subject token and for refresh tokens) and say that only internal-to-internal exchange within one realm is covered by the standard version; impersonation and external-token exchange belong to the deprecated legacy version. Read that page before relying on it. Token exchange keeps tokens narrow (each API sees a token made for it), at the price of a Keycloak round trip and one more client to configure.

### 7.3 Introspection or local validation?

| | Local validation (sections 1 to 6) | Introspection (`/token/introspect`) |
|---|---|---|
| How | Verify the JWT with the cached JWKS | POST the token to Keycloak with the API's own client credentials; read `active` and the claims |
| Network per request | none | one call (cache the answer for a few seconds) |
| Sees a revoked token or a logged-out session | only when the token expires (keep it short, 5 minutes in the capstone) | **yes**, at once |
| Needs a client for the API | no | yes, a **confidential** one (docs: only confidential clients may call it) |
| Fits | almost every API; high traffic; the capstone's choice (TDD: "no network hop per request; revocation takes up to the 5 minute token life") | APIs with high-risk operations, opaque or lightweight tokens, or a need to honour logout immediately |

The two combine: validate locally for most calls and introspect only before dangerous ones (deleting data, paying money). With lightweight access tokens ([04 section 7](04-connect-your-project.md)) introspection is also how the API gets the claims that were left out.

## 8. Swagger and OpenAPI: describe the security scheme

An OpenAPI document should say how callers authenticate, so that Swagger UI can offer an **Authorize** button and generators can add the header. Two schemes are common; the API accepts the same bearer token in both cases.

**File: `openapi.yaml`** (the security part, OpenAPI 3.0)

```yaml
components:
  securitySchemes:
    bearerAuth:
      type: http
      scheme: bearer
      bearerFormat: JWT
    keycloak:
      type: oauth2
      flows:
        authorizationCode:
          authorizationUrl: https://sso.example.com/realms/myrealm/protocol/openid-connect/auth
          tokenUrl: https://sso.example.com/realms/myrealm/protocol/openid-connect/token
          scopes:
            myapp:read: Read data
            myapp:write: Change data
security:
  - keycloak: [myapp:read]
```

`bearerAuth` simply says "paste a token"; `keycloak` lets Swagger UI run the authorization code flow itself. Notes:

- Swagger UI needs its own **public client** in Keycloak (here `myapp-swagger`, **Client authentication** Off, **PKCE Method** `S256`), the audience scope linked to it, **Valid redirect URIs** set to the UI's redirect page (FastAPI's default is `https://api.example.com/docs/oauth2-redirect`) and **Web origins** `https://api.example.com`. Do **not** reuse the production client of your SPA for this, and do not ship the Swagger client to production unless the docs page itself is public.
- FastAPI generates all of this from `OAuth2AuthorizationCodeBearer` (section 2); the line `swagger_ui_init_oauth={"clientId": ..., "usePkceWithAuthorizationCodeGrant": True}` pre-fills the client and turns on PKCE in the UI (FastAPI's *Configure Swagger UI* page documents `swagger_ui_init_oauth`; `usePkceWithAuthorizationCodeGrant` is a Swagger UI option).
- ASP.NET Core declares the bearer scheme with the document transformer in section 1.3. The type `openIdConnect` with an `openIdConnectUrl` (the discovery address) is also valid OpenAPI, but Swagger UI's support for it differs by version; the `oauth2` form above is the portable one.
- The `servers` URL and the scheme's URLs must be the **public** addresses a browser can open, not the internal Docker names.
- Do not paste real tokens into screenshots or bug reports.

Next: [05 Beyond OIDC](05-beyond-oidc.md).
