---
title: "Guide 04b: APIs and server-side apps with Authentik (FastAPI, ASP.NET Core, Go, Rust, Node)"
verified: not yet run
updated: 2026-12-01
---

# Guide 04b: APIs and server-side apps

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

Back to the [guide](../GUIDE.md). Read [04 Connect your project](04-connect-your-project.md) first, especially sections 7 (audience and roles) and 9 (what an API checks, in order). Snippets are adapted from the libraries' own documentation or source (named in each section), use the values of the blueprint in [03](03-blueprints.md) and were **not run**. Library versions are not pinned here; read them from the package pages when you start.

An **API (resource server)** never signs anyone in. It receives `Authorization: Bearer <access token>`, downloads Authentik's public keys once, and verifies every token itself: signature, issuer, audience, expiry, then scope and role. Answer **401** when the token is missing or invalid and **403** when it is valid but not allowed.

What every API needs (same three values in every language):

| Setting | Example | Notes |
|---|---|---|
| Issuer | `https://sso.example.com/application/o/myapp/` | Exactly as in the token, with the trailing slash. |
| Audience | `myapp-web` (and `myapp-worker` for the service client) | The **client ID(s)**, not an API name ([04 section 7](04-connect-your-project.md)). One issuer per provider: if you accept the service client too, its issuer is `.../application/o/myapp-worker/`. |
| JWKS address | `https://sso.example.com/application/o/myapp/jwks/` | Public keys. If your API runs in a container, this must be an address that **container** can reach (inside a container `localhost` is the container itself), while the **issuer string stays the public one**. |
| Role claim | `roles` (array) | From the scope mapping in [03](03-blueprints.md); the client must request the `roles` scope. |
| Scope claim | `scope` (space-separated string) | `tasks:read`, `myapp:jobs` (the scope names you defined). |

The repository's Tasks and Teams backends use these names for the same three values: Python and Rust `TOKEN_ISSUER`, `TOKEN_AUDIENCE`, `JWKS_URL`; Go `KEYCLOAK_ISSUER`, `KEYCLOAK_AUDIENCE`, `KEYCLOAK_JWKS_URL`; ASP.NET `Auth__Issuer`, `Auth__MetadataAddress`, `Auth__Audience`, `Auth__RequireHttpsMetadata` (lesson 01, step 15).

## Python: FastAPI with PyJWT

Source: the PyJWT documentation (`PyJWKClient`, `get_signing_key_from_jwt`, `jwt.decode` with `audience` and `issuer`, the `require` option) and FastAPI's `HTTPBearer`. `PyJWKClient` caches the key set (default lifespan 300 seconds) and may refresh once for an unknown `kid` after a cool-down. Install: `pip install fastapi "pyjwt[crypto]"` (RS256 needs the `cryptography` package, per the PyJWT docs).

**File: `auth.py`**

```python
import os

import jwt
from fastapi import Depends, HTTPException, status
from fastapi.security import HTTPAuthorizationCredentials, HTTPBearer

ISSUER = os.environ["TOKEN_ISSUER"]
AUDIENCES = os.environ["TOKEN_AUDIENCE"].split(",")
JWKS_URL = os.environ["JWKS_URL"]

bearer = HTTPBearer(auto_error=False)
jwks_client = jwt.PyJWKClient(JWKS_URL)


def current_claims(
    credentials: HTTPAuthorizationCredentials | None = Depends(bearer),
) -> dict:
    if credentials is None:
        raise HTTPException(
            status.HTTP_401_UNAUTHORIZED,
            "missing bearer token",
            headers={"WWW-Authenticate": "Bearer"},
        )
    token = credentials.credentials
    try:
        signing_key = jwks_client.get_signing_key_from_jwt(token)
        return jwt.decode(
            token,
            signing_key.key,
            algorithms=["RS256"],
            audience=AUDIENCES,
            issuer=ISSUER,
            leeway=30,
            options={"require": ["exp", "iss", "aud"]},
        )
    except jwt.PyJWTError:
        raise HTTPException(
            status.HTTP_401_UNAUTHORIZED,
            "invalid token",
            headers={"WWW-Authenticate": 'Bearer error="invalid_token"'},
        )


def require_role(role: str):
    def checker(claims: dict = Depends(current_claims)) -> dict:
        if role not in claims.get("roles", []):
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

from auth import current_claims, require_role, require_scope

app = FastAPI()


@app.get("/me")
def me(claims: dict = Depends(current_claims)) -> dict:
    return {"sub": claims["sub"], "roles": claims.get("roles", [])}


@app.get("/admin/report")
def report(claims: dict = Depends(require_role("admin"))) -> dict:
    return {"ok": True}


@app.post("/jobs/run")
def run_job(claims: dict = Depends(require_scope("myapp:jobs"))) -> dict:
    return {"started": True}
```

Environment (local): `TOKEN_ISSUER=http://localhost:9000/application/o/myapp/`, `TOKEN_AUDIENCE=myapp-web,myapp-worker`, `JWKS_URL=http://localhost:9000/application/o/myapp/jwks/`. Note that a token from the service client has another issuer (`.../myapp-worker/`); with a single `ISSUER` it is rejected. `issuer` accepts a list in PyJWT (`str` or container), but a list also accepts any token of any listed provider: only list issuers you trust.

| Piece | Why |
|---|---|
| `def` (not `async def`) dependencies | `PyJWKClient` does a blocking HTTP request when its cache is empty. FastAPI runs plain `def` dependencies in a thread pool, so the event loop is not blocked. |
| `algorithms=["RS256"]` | Hard-coded. The PyJWT docs warn never to compute `algorithms` from the token's own header (RFC 8725). |
| `options={"require": [...]}` | A token without `exp`, `iss` or `aud` is rejected instead of silently accepted. |
| `leeway=30` | Seconds of clock difference tolerated for `exp` (default 0). |
| `WWW-Authenticate` | The header a 401 should carry (RFC 6750 style). |

**Three common mistakes**

1. **Audience set to an API name** (`audience="myapp-api"`): authentik puts the client ID in `aud`; typical error `Audience doesn't match`.
2. **JWKS URL not reachable from the container** (or the token's issuer compared against the internal address): fix the URL for the key download, keep `ISSUER` public; typical error `PyJWKClientConnectionError`.
3. **Trusting the ID token or an unsigned/HS256 token:** the provider needs a signing key; the API must pin RS256.

## ASP.NET Core with JwtBearer

Source: Microsoft Learn, *Configure JWT bearer authentication in ASP.NET Core*. The basic form sets `Authority` and `Audience`; the explicit form sets `TokenValidationParameters` (`ValidateIssuer`, `ValidateAudience`, `ValidateIssuerSigningKey`, `ValidAudiences`, `ValidIssuers`) and `MapInboundClaims = false`. The handler downloads the discovery document and keys from the authority and validates the issuer against the document. Install: `dotnet add package Microsoft.AspNetCore.Authentication.JwtBearer`.

**File: `Program.cs`**

```csharp
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.Authority = builder.Configuration["Auth:Issuer"];      // https://sso.example.com/application/o/myapp/
        options.Audience = builder.Configuration["Auth:Audience"];     // myapp-web
        options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidAlgorithms = new[] { SecurityAlgorithms.RsaSha256 },
            RoleClaimType = "roles",
            NameClaimType = "preferred_username",
            ClockSkew = TimeSpan.FromSeconds(30),
        };
    });

builder.Services.AddAuthorizationBuilder()
    .AddPolicy("Admin", policy => policy.RequireRole("admin"))
    .AddPolicy("RunJobs", policy => policy.RequireAssertion(context =>
        context.User.FindFirst("scope")?.Value.Split(' ').Contains("myapp:jobs") == true));

var app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/me", (HttpContext http) => new { sub = http.User.FindFirst("sub")?.Value })
   .RequireAuthorization();
app.MapGet("/admin/report", () => Results.Ok(new { ok = true }))
   .RequireAuthorization("Admin");
app.MapPost("/jobs/run", () => Results.Ok(new { started = true }))
   .RequireAuthorization("RunJobs");

app.Run();
```

Settings: `Auth__Issuer=https://sso.example.com/application/o/myapp/`, `Auth__Audience=myapp-web` (environment variables use double underscores for `:`). If the API cannot reach the public address (container, firewall), set `options.MetadataAddress` to a reachable discovery address as the Microsoft page shows; the issuer inside the document still decides what `iss` must be. For several issuers or audiences use `ValidIssuers` and `ValidAudiences` (arrays) as the page shows.

| Piece | Why |
|---|---|
| `Authority` | Where the discovery document and the signing keys come from. |
| `Audience` | Accepted `aud`; here the client ID. |
| `RequireHttpsMetadata` | Defaults to true: the handler refuses to download metadata over plain HTTP. Switch it off only in development. |
| `MapInboundClaims = false` | Keeps claim names as in the token (`roles`, `sub`) instead of mapping them to long Microsoft names (Microsoft docs link this setting to claim mapping). |
| `RoleClaimType = "roles"` | Makes `RequireRole("admin")` read the `roles` claim. |
| `ValidAlgorithms` | Only RS256. |
| Scope check | The `scope` claim is one space-separated string; split it. |

**Three common mistakes**

1. **Authority differs from the token's issuer:** missing trailing slash, `127.0.0.1` instead of `localhost`, or inside Docker `localhost` for metadata. Typical error: `IDX10205: Issuer validation failed`.
2. **Roles do not work:** `RoleClaimType` still the default, or the client did not request `roles`: the policy denies everyone (403).
3. **`RequireHttpsMetadata` left on against an HTTP dev instance** (typical: `IDX20803: Unable to obtain configuration` / "The MetadataAddress or Authority must use HTTPS"), or switched off in production.

## Go with go-oidc

Source: the `coreos/go-oidc` v3 package (`oidc.NewProvider`, `Provider.Verifier`, `oidc.Config`, `IDTokenVerifier.Verify`). `NewProvider(ctx, issuer)` downloads `<issuer without trailing slash>/.well-known/openid-configuration` and **fails if the `issuer` in the document differs from the string you passed** (an `IssuerMismatchError`). `Config.ClientID` is the expected audience; `SupportedSigningAlgs` restricts algorithms; `Verifier` uses a background context for later key downloads, caches the keys and checks signature, issuer, audience and expiry. The library describes ID tokens; authentik access tokens are JWTs with the same fields, so the same check applies, but it does not check a token `typ`. Install: `go get github.com/coreos/go-oidc/v3/oidc`.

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
	Subject  string   `json:"sub"`
	Username string   `json:"preferred_username"`
	Scope    string   `json:"scope"`
	Roles    []string `json:"roles"`
}

type contextKey struct{}

type Verifier struct {
	verifier *oidc.IDTokenVerifier
}

// New fetches the discovery document once. issuer must equal the document's
// "issuer" exactly, including the trailing slash.
func New(ctx context.Context, issuer, audience string) (*Verifier, error) {
	provider, err := oidc.NewProvider(ctx, issuer)
	if err != nil {
		return nil, err
	}
	return &Verifier{verifier: provider.Verifier(&oidc.Config{
		ClientID:             audience,
		SupportedSigningAlgs: []string{oidc.RS256},
	})}, nil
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
		if !ok || !slices.Contains(claims.Roles, role) {
			http.Error(w, "role required: "+role, http.StatusForbidden)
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
	verifier, err := auth.New(context.Background(),
		os.Getenv("OIDC_ISSUER"),   // https://sso.example.com/application/o/myapp/
		os.Getenv("OIDC_AUDIENCE")) // myapp-web
	if err != nil {
		log.Fatal(err)
	}

	mux := http.NewServeMux()
	mux.Handle("/admin/report", auth.RequireRole("admin", http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
		w.Write([]byte(`{"ok":true}`))
	})))
	log.Fatal(http.ListenAndServe(":8000", verifier.Middleware(mux)))
}
```

(Go 1.21 or newer for `slices`, 1.20 for `strings.CutPrefix`. The module path `example.com/myapi` is a placeholder.)

**Three common mistakes**

1. **Issuer without the trailing slash** (or `127.0.0.1` for `localhost`): `NewProvider` returns an issuer-mismatch error at start-up (message in the library source: `oidc: issuer URL provided to client ("...") did not match the issuer URL returned by provider ("...")`).
2. **Audience is the API name:** `Verify` fails with `oidc: expected audience "<client ID>" got [...]` (message from the library source). Use the client ID.
3. **Discovery at start-up while authentik is not ready:** `NewProvider` fails and the service exits; retry with a back-off. If the API only reaches authentik by an internal name, the library offers `oidc.InsecureIssuerURLContext` to accept a different issuer URL for discovery; read its warning in the package docs before using it.

## Rust with jsonwebtoken and a JWKS

Source: the `jsonwebtoken` README and source. Facts from them: `decode_header` reads the header (including `kid`) **without verifying anything**; `JwkSet::find(kid)` returns the matching key; `DecodingKey::from_jwk` builds the key; `Validation::new(Algorithm::RS256)` fixes the algorithm; `set_issuer` and `set_audience` take lists; `leeway` defaults to 60 seconds; `required_spec_claims` defaults to `{"exp"}`, and **`aud` is validated only if the token has one** unless you add it to `required_spec_claims`. Cargo dependencies: `jsonwebtoken`, `serde` (with `derive`), `reqwest` (with `json`), `tokio`.

**File: `src/auth.rs`**

```rust
use jsonwebtoken::errors::{Error, ErrorKind};
use jsonwebtoken::jwk::JwkSet;
use jsonwebtoken::{decode, decode_header, Algorithm, DecodingKey, Validation};
use serde::Deserialize;

#[derive(Debug, Deserialize)]
pub struct Claims {
    pub sub: String,
    #[serde(default)]
    pub scope: String,
    #[serde(default)]
    pub roles: Vec<String>,
}

pub struct Verifier {
    jwks: JwkSet,
    issuer: String,
    audiences: Vec<String>,
}

impl Verifier {
    pub async fn load(
        issuer: &str,
        jwks_url: &str,
        audiences: &[&str],
    ) -> Result<Self, reqwest::Error> {
        let jwks = reqwest::get(jwks_url)
            .await?
            .error_for_status()?
            .json::<JwkSet>()
            .await?;
        Ok(Self {
            jwks,
            issuer: issuer.to_string(),
            audiences: audiences.iter().map(|a| a.to_string()).collect(),
        })
    }

    pub fn verify(&self, token: &str) -> Result<Claims, Error> {
        let header = decode_header(token)?;
        let kid = header.kid.ok_or_else(|| Error::from(ErrorKind::InvalidToken))?;
        let jwk = self
            .jwks
            .find(&kid)
            .ok_or_else(|| Error::from(ErrorKind::InvalidToken))?;
        let key = DecodingKey::from_jwk(jwk)?;

        let mut validation = Validation::new(Algorithm::RS256);
        validation.set_issuer(&[&self.issuer]);
        validation.set_audience(&self.audiences);
        validation.required_spec_claims = ["exp", "iss", "aud"]
            .iter()
            .map(|claim| claim.to_string())
            .collect();
        validation.leeway = 30;

        Ok(decode::<Claims>(token, &key, &validation)?.claims)
    }
}

impl Claims {
    pub fn has_role(&self, role: &str) -> bool {
        self.roles.iter().any(|r| r == role)
    }

    pub fn has_scope(&self, scope: &str) -> bool {
        self.scope.split_whitespace().any(|s| s == scope)
    }
}
```

Use `Verifier::load("http://localhost:9000/application/o/myapp/", "http://localhost:9000/application/o/myapp/jwks/", &["myapp-web"]).await?` once at start-up and call `verify(token)` per request from your web framework's middleware (map `Err` to 401, a missing role or scope to 403). This sketch loads the keys once: add a refresh when a `kid` is unknown (rate limited) so that key rotation does not need a restart. Not run.

**Three common mistakes**

1. **`aud` not required:** with the default `required_spec_claims` a token **without** an audience passes the audience check. The code above adds `aud` and `iss` to the required claims.
2. **`Validation::default()` or `new(Algorithm::HS256)`:** the default algorithm is HS256. Use RS256 explicitly.
3. **Using `decode_header` as if it verified:** it does not. Only `decode` with the key and validation proves anything.

## Node and Express with openid-client (a server-rendered web app)

Source: the `openid-client` README and API reference (version 6 style: `discovery`, `buildAuthorizationUrl`, `authorizationCodeGrant`, `buildEndSessionUrl`, `randomPKCECodeVerifier`, `calculatePKCECodeChallenge`, `randomState`). The library accepts the **issuer URL** for `discovery` and checks that the issuer in the document equals it; passing the discovery document URL directly disables that validation and is not recommended. By default it only talks to HTTPS endpoints: `allowInsecureRequests` (marked deprecated to make it stand out) is for local development only. This is a **confidential client** (the server keeps the secret): in authentik create a provider with client type confidential, one strict redirect URI `https://app.example.com/callback`, grants authorization code and refresh token, and keep the secret in the server's environment.

Install: `npm install express express-session openid-client`.

**File: `server.mjs`**

```javascript
import express from "express";
import session from "express-session";
import * as client from "openid-client";

const baseUrl = process.env.BASE_URL; // https://app.example.com
const redirectUri = `${baseUrl}/callback`;
const insecure = baseUrl.startsWith("http://"); // local development only

const config = await client.discovery(
  new URL(process.env.OIDC_ISSUER), // https://sso.example.com/application/o/myweb/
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
    scope: "openid profile email offline_access roles",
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
  req.session.user = { sub: claims.sub, name: claims.preferred_username, roles: claims.roles ?? [] };
  req.session.idToken = tokens.id_token;
  delete req.session.oidc;
  res.redirect("/");
});

app.get("/", (req, res) => {
  if (!req.session.user) return res.send('<a href="/login">Log in</a>');
  res.send(`Hello ${req.session.user.name} (${req.session.user.roles.join(", ")}) <a href="/logout">Log out</a>`);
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
| `discovery(new URL(issuer), id, secret)` | Reads the discovery document from the issuer and validates the issuer. |
| PKCE even for a confidential client | The library's own example generates a verifier for every redirect; it protects the code and costs nothing. Store the verifier and state **in the server session**. |
| `expectedState` | Rejects a callback that does not belong to this sign-in (CSRF). |
| `tokens.claims()` | The validated ID token claims; `roles` is there only if the client requested `roles` and "Include claims in id_token" is on. |
| `trust proxy` and `secure` cookies | Behind HTTPS termination Express must trust the proxy to see HTTPS and set the secure cookie. |
| `buildEndSessionUrl` | RP-initiated logout with `id_token_hint` and a **Post Logout** redirect URI registered on the provider. |

Keep the access token on the server and call APIs from the server; the browser gets only the session cookie. The default `express-session` store is in memory and is not meant for production; use a real session store. Refresh with `client.refreshTokenGrant(config, refreshToken)` when you hold a refresh token (the library lists the refresh token grant as a feature).

**Three common mistakes**

1. **Sessions lost behind HTTPS:** `trust proxy` not set or the cookie `secure` flag against an HTTP origin: the callback finds no `req.session.oidc` and fails.
2. **Redirect URI differs from `BASE_URL`** (trailing slash, port, scheme): authentik's redirect-URI error page.
3. **Passing the discovery document URL** instead of the issuer to `discovery`: it works, but the issuer check is skipped (the library says so).

## Other server-rendered frameworks

The pattern is always the same: a **confidential client** whose secret lives only on the server; the server redirects to authentik, receives the `code` on a strict callback URL, exchanges it **with PKCE**, validates the ID token, then keeps the user in a **session cookie** (`HttpOnly`, `Secure`, `SameSite=Lax`) and the tokens on the server. Use your framework's official OpenID Connect integration (for ASP.NET Core the Microsoft docs on OpenID Connect web authentication and `SaveTokens` that the JWT page links to; for others, the maintained OIDC library of the framework) and feed it the issuer, client ID and client secret. Check it supports PKCE; if a library offers an "implicit flow" or "hybrid" switch, leave it off. Roles come from the same `roles` claim.

Next: [05 Beyond OIDC](05-beyond-oidc.md).
