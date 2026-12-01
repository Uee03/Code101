# OAuth 2.0, OIDC and PKCE cheat sheet

> **Written for:** Keycloak 26.8.2 (`quay.io/keycloak/keycloak:26.8.2`, realm `tasksteams`, port 8180) and the Tasks and Teams platform. Official docs: [OAuth 2.0 (RFC 6749)](https://www.rfc-editor.org/rfc/rfc6749), [PKCE (RFC 7636)](https://www.rfc-editor.org/rfc/rfc7636), [OpenID Connect Core](https://openid.net/specs/openid-connect-core-1_0.html), [Keycloak docs](https://www.keycloak.org/documentation), [Authentik docs](https://docs.goauthentik.io/).

## Words

| Word | Question it answers |
|------|---------------------|
| Authentication (authn) | Who are you? (Keycloak checks the password) |
| Authorization (authz) | What may you do? (the API checks scope, role, team) |
| Resource owner | The user whose data it is |
| Client | The app that wants access: `tasks-web`, `tasks-mobile` (public clients, no secret) |
| Authorization server | Checks the user, issues tokens: Keycloak |
| Resource server | The API that checks tokens: backend on port 8000 |

## Which flow

| Situation | Use | Note |
|-----------|-----|------|
| Browser app (Angular, React) | Authorization code + **PKCE (S256)** | Public client, exact `redirect_uri` |
| Mobile app (Flutter, Kotlin) | Authorization code + PKCE in the **system browser** | Private-link redirect `com.code101.tasks:/oauth2redirect` |
| Renew without a new login | Refresh token | Rotated at every use in this realm |
| Test script only | Password grant (`tasks-smoke`, fake users) | Deprecated for apps; implicit and direct-access grants are off for real clients |

## PKCE in 6 steps

1. App makes a random `code_verifier` (43 to 128 URL-safe characters) and a random `state`.
2. `code_challenge = base64url(SHA-256(code_verifier))`, method `S256`.
3. Browser goes to `/realms/tasksteams/protocol/openid-connect/auth?client_id=...&redirect_uri=...&response_type=code&scope=...&state=...&code_challenge=...&code_challenge_method=S256`.
4. User signs in on **Keycloak's** page, never in the app.
5. Keycloak redirects back with `code` (lives 60 s) and `state`; app checks `state`.
6. App `POST`s to `.../protocol/openid-connect/token` with `code`, `code_verifier`, `client_id`, `redirect_uri`, `grant_type=authorization_code`. A stolen `code` is useless without the verifier.

## Tokens

| Token | For | Life in the realm |
|-------|-----|-------------------|
| Access token | The API: `Authorization: Bearer <token>` | 5 minutes (`accessTokenLifespan: 300`) |
| Refresh token | Keycloak only: trade for a new access token | Replaced at every use (rotation) |
| ID token | The client app: who signed in | Short; never send it to the API |

A JWT is `header.payload.signature` (base64url, dots between). Header: `alg` (`RS256`), `kid`. Signature uses Keycloak's private key; the API verifies with the public key from the JWKS (`.../protocol/openid-connect/certs`, cached).

## Claims the API checks

| Claim | Meaning | Check |
|-------|---------|-------|
| `iss` | Issuer | equals `http://localhost:8180/realms/tasksteams` |
| `aud` | Audience | contains `tasks-api` |
| `exp`, `iat`, `nbf` | Expiry, issued-at, not-before (seconds since 1970) | not expired (30 s skew allowed) |
| `sub` | User id | becomes the user id in the database |
| `scope` | Space-separated permissions | `tasks:read`, `tasks:write`, optional `tasks:admin` |
| `realm_access.roles` | Realm roles | `admin`, `member` |

Accept only `RS256`; reject `alg: none`.

## Keycloak and Authentik terms

| Idea | Keycloak | Authentik |
|------|----------|-----------|
| Separate world of users and apps | Realm | Tenant |
| An app that signs users in | Client | Provider + Application |
| What a user is | Realm role | Group |
| Permission label in the token | Client scope | Scope mapping |
| Issuer | `http://localhost:8180/realms/tasksteams` | `https://<host>/application/o/<application-slug>/` |
| Signing keys (JWKS) | `.../protocol/openid-connect/certs` | `https://<host>/application/o/<application-slug>/jwks/` |

Check each Authentik value in your own instance before relying on it.

## Common mistakes

> - **`Invalid parameter: redirect_uri`**: the request URI must match a registered one exactly (`http://localhost:4200/...` or `http://localhost:5173/...`).
> - **401 after about 5 minutes**: the access token expired; use the refresh token or sign in again.
> - **401 with a valid-looking token**: `iss` host differs (`127.0.0.1` vs `localhost`) or `aud` lacks `tasks-api`.
> - **Tokens in `localStorage`, logs or commits**: a token is a key card. Keep it in memory (web) or Keychain/Keystore (mobile).
> - **Android emulator cannot reach Keycloak**: `localhost` is the emulator itself; use `adb reverse tcp:8180 tcp:8180`.

**Learn it:** [Authentik guide](../../tutorials/authentik/GUIDE.md) and the [Authentik capstone](../../capstones/platform-authentik/README.md) (the Authentik twin of the Keycloak chapter), [OAuth2, OIDC and Keycloak primer](../../capstones/platform/tutorials/phase-0-primers/04-oauth2-oidc-and-keycloak.md), [Keycloak identity](../../capstones/platform/tutorials/phase-3-identity/03-keycloak-identity.md), [Angular OIDC login](../../tutorials/angular/201-hero-to-super-hero/phase-2-http-and-auth/06-oidc-login-pkce-and-route-guards.md), [React OIDC login](../../tutorials/react/201-hero-to-super-hero/phase-2-http-and-auth/06-oidc-login-and-protected-routes.md), [Flutter OIDC](../../tutorials/flutter/201-hero-to-super-hero/phase-2-network-and-auth/06-oidc-pkce-login.md), [Kotlin AppAuth](../../tutorials/kotlin/201-hero-to-super-hero/phase-2-network-and-auth/06-oidc-pkce-appauth.md), [Python JWT basics](../../tutorials/python/201-hero-to-super-hero/phase-3-apis-and-data/10-authentication-basics.md).
