---
title: "Guide 04: Connect your own project to Keycloak (the generic recipe)"
verified: not yet run
updated: 2026-12-11
---

# Guide 04: Connect your project, the generic recipe

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

Back to the [guide](../GUIDE.md). Previous: [03 Realm as code](03-realm-as-code.md). Next: [04a Clients](04a-clients-spa-mobile-desktop.md) (Angular, React, Flutter, mobile, desktop) and [04b APIs and server apps](04b-apis-and-server-apps.md). Then [05 Beyond OIDC](05-beyond-oidc.md), [06 Operate and harden](06-operate-and-harden.md) and [07 Troubleshooting](07-troubleshooting.md). Sources: the Keycloak *Server Administration Guide* (managing OpenID Connect clients, client scopes, role scope mappings, audience support, session and token timeouts, RP-initiated logout), the *Securing applications* guides (*OIDC layers* for the endpoints, *Token exchange*, *JavaScript adapter*), RFC 6749, RFC 7636, RFC 8252, RFC 9068 and RFC 9700, all read on 2026-12-11 against the docs for Keycloak 26.8.2 (the `latest` docs when this was written). Where a statement comes from the repository's capstone realm rather than from the docs, it says so. Nothing here was run.

The authentik version of this page is [Guide 04 for Authentik](../../authentik/guide/04-connect-your-project.md); section 11 lists what differs.

Values used below: Keycloak at `https://sso.example.com` (local: `http://localhost:8080`, the Keycloak default; the Tasks and Teams capstones publish it on `http://localhost:8180`), realm `myrealm`, public client `myapp-web`, resource-server client `myapp-api`, service client `myapp-worker`, realm roles `admin` and `user`.

## 1. The recipe in eight steps

1. **Create a realm** (or use the one of [03](03-realm-as-code.md)) and note its **name**: it is part of every address.
2. **Create a client** for each application and pick the client type: **Client authentication Off** (public) with PKCE for apps that cannot keep a secret, **On** (confidential) for server-side code (section 3).
3. **List the redirect URIs and web origins** your app uses, as exactly as you can (section 4).
4. **Choose the client scopes** the client gets, as default or optional, and the claims their protocol mappers add (section 5).
5. **Make the API a valid audience:** add an audience mapper (or client roles) so `aud` of the access token names your API. Keycloak does **not** do this for you (section 7).
6. **Configure the client app** with the issuer (it discovers everything else) and the client ID; request the scopes.
7. **Configure the API** with the issuer, the JWKS address and the accepted audience; check signature, `iss`, `aud`, `exp`, then scope and role (section 9).
8. **Test** with a real token: **Clients > your client > Client scopes > Evaluate** shows the token without any app (section 1a, step 7); then walk the [troubleshooting table](07-troubleshooting.md).

## 1a. The click path in the admin console

Keycloak runs ([01 Install](01-install.md)) and you are signed in to the admin console as an administrator (for a local `start-dev` that is `http://localhost:8080/admin/`). Values are for the example project `myapp`. Menu words can differ a little between releases; the words below come from the 26.x Server Administration Guide and were not checked against a running 26.8.2. Skip any step you do not need.

1. **Realm.** The realm drop-down at the top of the left menu, **Create realm**, **Realm name** `myrealm`, **Enabled** on, **Create**. The master realm is only for administrators: never put your application users there.
2. **Realm roles.** Left menu **Realm roles**, **Create role**, **Role name** `admin`, **Save**. Repeat for `user`.
3. **Users.** **Users**, **Add user**: **Username**, **Email**, **First name**, **Last name**, **Email verified** (on for test users), **Create**. Tab **Credentials**, **Set password**, type it twice, switch **Temporary** off, **Save password**. Tab **Role mapping**, **Assign role**, tick `admin` or `user`, **Assign**. (Optional: **Groups**, **Create group**, and the user's tab **Groups**, **Join Group**.)
4. **A client scope that puts the API in `aud`.** **Client scopes**, **Create client scope**: **Name** `myapp-api-audience`, **Type** `None` (you link it by hand in step 6; the other types attach it to every new client), **Protocol** `OpenID Connect`, **Include in token scope** off, **Save**. Tab **Mappers**, **Configure a new mapper**, **Audience**: **Name** `myapp-api-audience`, **Included Client Audience** `myapp-api`, **Add to ID token** off, **Add to access token** on, **Add to token introspection** on, **Save**. (The audience mapper's fields are the ones the admin guide section *Audience support* names: *Included Client Audience*, *Add to access token*; the rest are the common mapper switches.)
5. **The API's own client** (only needed so that `myapp-api` exists as an audience and, if you want, can hold client roles). **Clients**, **Create client**: **Client type** `OpenID Connect`, **Client ID** `myapp-api`, **Next**; **Client authentication** Off (or On if the API will call introspection, section 8), uncheck **Standard flow** and **Direct access grants**, **Next**, **Save**. The admin guide's audience example does the same for its `service1` client: it "may be possible to disable Standard flow or any other flows".
6. **The application's client.** **Clients**, **Create client**, **Client type** `OpenID Connect`, **Client ID** `myapp-web`, **Name**, **Next**. *Capability config*: **Client authentication** **Off** (public client), **Authorization** off, **Standard flow** on, **Direct access grants** off, **Implicit flow** off, **PKCE Method** `S256` (the guide's capability list names this field; on older 26.x releases it lives under **Advanced > Advanced settings**), **Next**. *Login settings*: **Root URL**, **Home URL**, **Valid redirect URIs** (`https://app.example.com/auth/callback`; for local development also `http://localhost:4200/auth/callback`), **Valid post logout redirect URIs** (`https://app.example.com/`), **Web origins** (`https://app.example.com`), **Save**. Then the tab **Client scopes**, **Add client scope**, tick `myapp-api-audience`, **Add** as **Default**.
7. **Look at the token before you write any code.** The client's tab **Client scopes**, sub-tab **Evaluate**: pick a user, then **Generated access token**. You see the claims the real token will carry, including `aud`, `realm_access` and `scope`. This is the fastest way to debug a missing claim (admin guide, *Evaluating Client Scopes*). Add optional scopes in the **Scope** field to see their effect.
8. **Read the values you need.** **Realm settings**, **General** tab, the link **OpenID Endpoint Configuration**: it opens the discovery document. Its `issuer` is the value your API must accept. For a confidential client the **Credentials** tab shows the **Client secret**: copy it once into your server's secret store.
9. **Lifetimes.** **Realm settings**, tab **Tokens** (**Access Token Lifespan**, **Revoke Refresh Token**) and tab **Sessions** (**SSO Session Idle**, **SSO Session Max**). Section 8 explains each.

If the realm is created from a file ([03](03-realm-as-code.md)), these clicks are the same settings as keys of the realm JSON, for example `"publicClient": true`, `"redirectUris"`, `"attributes": { "pkce.code.challenge.method": "S256" }` and `"defaultClientScopes"` (see the capstone realm, `capstones/platform/tutorials/phase-3-identity/03-keycloak-identity.md`, part 4).

## 2. The addresses (official endpoint table)

All Keycloak OpenID Connect addresses start with the realm address `https://sso.example.com/realms/myrealm`. From the guide *Securing applications and services with OpenID Connect*:

| What | Address (replace `myrealm`) |
|---|---|
| Discovery document | `/realms/myrealm/.well-known/openid-configuration` |
| Issuer (`iss`) | `https://sso.example.com/realms/myrealm` (no trailing slash) |
| JWKS (public signing keys), "Certificate endpoint" | `/realms/myrealm/protocol/openid-connect/certs` |
| Authorization | `/realms/myrealm/protocol/openid-connect/auth` |
| Token | `/realms/myrealm/protocol/openid-connect/token` |
| User info | `/realms/myrealm/protocol/openid-connect/userinfo` |
| End session (logout) | `/realms/myrealm/protocol/openid-connect/logout` |
| Token introspection | `/realms/myrealm/protocol/openid-connect/token/introspect` |
| Token revocation | `/realms/myrealm/protocol/openid-connect/revoke` |
| Device authorization | `/realms/myrealm/protocol/openid-connect/auth/device` |
| Dynamic client registration | `/realms/myrealm/clients-registrations/openid-connect` |

Facts to remember:

- **Every endpoint contains the realm and starts with the issuer.** This is why strict OIDC libraries, such as `angular-oauth2-oidc` with `strictDiscoveryDocumentValidation: true`, work with Keycloak without a workaround (the capstone Angular lesson keeps it on). The issuer is the realm address.
- **There is no `/auth` prefix** in the docs' addresses (Keycloak 17 and later, the Quarkus distribution). An older address or a server started with the option `--http-relative-path` has a prefix before `/realms`; use whatever the discovery document says.
- **The introspection endpoint can only be called by confidential clients** (docs). Revocation works for refresh and access tokens; revoking a refresh token also revokes the user's consent for that client (docs).
- **The issuer is built from the hostname that Keycloak is configured with.** The capstone sets `KC_HOSTNAME: http://localhost:8180`, so every token says `iss: http://localhost:8180/realms/tasksteams` whichever address the caller used, and `KC_HOSTNAME_BACKCHANNEL_DYNAMIC: "true"` lets a backend in Docker fetch keys from `http://keycloak:8080` while the issuer stays public. How to set this behind a proxy is in [02 HTTPS and proxy](02-https-and-proxy.md). Reach Keycloak by the same public address everywhere, or the issuer in the token and the issuer your library expects will differ.
- **The JWKS endpoint is public on purpose** and holds public keys only. Your API fetches it server to server: proxies and firewalls must not challenge it. A realm can hold several keys (Realm settings, tab **Keys**); a token's `kid` header says which one signed it. The set can also contain a key with `use: enc` for encryption, which must not be used to verify signatures: pick the key by `kid` and, when you build your own cache, skip keys whose `use` is `enc` (the capstone Rust chapter does).

Check the discovery document and note the values you will configure (typical output; JSON key order differs):

```powershell
Invoke-RestMethod http://localhost:8080/realms/myrealm/.well-known/openid-configuration | Select-Object issuer, jwks_uri, token_endpoint, end_session_endpoint
```

```bash
curl -s http://localhost:8080/realms/myrealm/.well-known/openid-configuration
```

## 3. Public or confidential client?

In the console the switch is **Client authentication**: **Off** is a public client, **On** a confidential one (admin guide, *Capability config*).

| Your app | Client type | Notes |
|---|---|---|
| Single-page app in a browser (Angular, React, Vue) | **Public** (Client authentication Off), authorization code with **PKCE** | No client secret exists. The docs: for client-side clients "it is not possible to ensure that secrets can be kept safe", so restrict access with exact redirect URIs. |
| Mobile app (Android, iOS, Flutter) | **Public** + PKCE, system browser, private-use scheme or claimed HTTPS redirect | RFC 8252: use the system browser, never an embedded web view. |
| Desktop app | **Public** + PKCE, loopback redirect `http://127.0.0.1/...` | RFC 8252 section 7.3. Keycloak compares a loopback redirect without the port (the capstone desktop chapters rely on this; I did not find it in the admin guide, so test it). |
| Server-rendered web app (Express, Django, ASP.NET MVC, Spring MVC, Rails) | **Confidential** (Client authentication On); the server holds the secret and exchanges the code | The browser never sees tokens; keep the session in a cookie. |
| API that only validates tokens | **No client needed for signing in** | A resource server needs the issuer, the JWKS and the accepted audience. A client entry `myapp-api` exists only so that its ID can be an audience and, if you like, own roles. |
| Daemon, job, script without a user | **Confidential**, **Service accounts roles** on (the `client_credentials` grant) | Section 8 and [04b](04b-apis-and-server-apps.md). |
| Service that calls another service for a user | **Confidential**, **Standard token exchange** on | Docs: the requester must be confidential. See [04b](04b-apis-and-server-apps.md). |
| TV or device without a browser | **Device authorization grant** (switch **OAuth 2.0 Device Authorization Grant**) | Endpoint in section 2; not covered here. |

Never put a client secret into a browser bundle, a mobile app or a desktop binary: whoever unpacks it owns the secret. **Direct access grants** (the password grant) must stay off: the docs say per RFC 9700 this flow "MUST NOT be used" because the app sees the user's password and cannot support MFA or social login. The capstone enables it for one test client only (`tasks-smoke`), which exists for a script.

**Implicit flow** is off for the same reason: RFC 9700 says it "SHOULD NOT be used" (docs, *Supported Grant Types*).

**Public client and PKCE in Keycloak.** The admin guide describes the client setting **PKCE Method**: *blank* means "Keycloak does not apply PKCE unless the client sends the appropriate PKCE parameters", so PKCE is possible but **not required**; `S256` makes Keycloak require PKCE with the S256 challenge method; `plain` requires the weak method. **Set `S256` on every public client**: with a blank value an attacker who steals a code simply starts the flow without a challenge. (The capstone realm sets the attribute `pkce.code.challenge.method` to `S256`; its chapter says a request with the weaker `plain` method or without PKCE is then refused.) A realm-wide enforcement is possible with client policies (the admin guide lists the `pkce-enforcer` executor inside the FAPI baseline profile). All libraries in 04a and 04b send `code_challenge_method=S256` for the code flow.

## 4. Redirect URIs and web origins

The server only sends the browser back to addresses on the client's **Valid redirect URIs** list (otherwise the login page shows an "Invalid parameter: redirect_uri" error). Rules from the admin guide: "Exact (case sensitive) string matching is used", and "You can use wildcards at the end of the URL pattern", for example `http://host.com/path/*`. If the passed redirect URI contains a userinfo part or a `/../` path, no wildcard comparison is done, only exact matching.

| Kind | Example | Rule |
|---|---|---|
| Web app, exact | `https://app.example.com/auth/callback` | Identical character by character: scheme, host, port, path, trailing slash, letter case. **Prefer this.** |
| Web app, path wildcard | `https://app.example.com/*` | A wildcard may only be at the **end**. It admits every path of that origin; use it only when the app really has many callback paths. |
| Local web dev | `http://localhost:4200/auth/callback` | `localhost` and `127.0.0.1` are different strings. The capstone realm uses `http://localhost:4200/*` and `http://localhost:5173/*` so the development port can be Angular's or Vite's. |
| Mobile, private-use scheme | `com.example.myapp:/oauth2redirect` | Reverse domain name, one slash (RFC 8252 section 7.1). |
| Mobile, claimed HTTPS link | `https://app.example.com/oauth2redirect` | Android App Link or iOS Universal Link: only the owner of the domain can register it, so no other app can intercept the code (RFC 8252 section 7.2). Exact string. |
| Desktop loopback | `http://127.0.0.1/callback` | The port changes at every start. RFC 8252 asks servers to ignore the port for loopback redirects; Keycloak does (see section 3). Use the IP literal `127.0.0.1`, not `localhost`, and let the OS pick a free port. |
| Post logout | `https://app.example.com/` | The separate field **Valid post logout redirect URIs** (realm JSON attribute `post.logout.redirect.uris`; several values are separated by `##`). |

**Web origins** (the **Web origins** field, JSON `webOrigins`) are the origins that may call Keycloak from browser JavaScript, for example the token endpoint after the redirect: they control the CORS headers. Enter origins only (`https://app.example.com`, no path, no trailing slash). The admin guide adds that these origins are also embedded in the access token (claim `allowed-origins`, built by the `web-origins` scope) for the client adapters. A server-side app and a mobile app need none.

**Why not `*`?** The docs: the full-wildcard `*` redirect URI "allow[s] any http or https redirect URI. Please do not use it in production environments", and the section *Unspecific redirect URIs* warns that vague redirect URIs "can allow malicious clients to impersonate another client with broader access", for example when two clients live under the same domain. A redirect URI that an attacker can choose delivers the authorization code to the attacker (an open redirector); PKCE helps, but it is a second lock, not a reason to drop the first. Keep the list short and exact. A client policy executor, *Secure Redirect URIs Enforcer* (admin guide, *Client policies*), can forbid wildcards for a whole realm.

## 5. Scopes and claims (client scopes and protocol mappers)

Keycloak's vocabulary (admin guide, *Client scopes*):

- A **protocol mapper** copies one piece of data (a user attribute, a role list, a group list, a fixed audience) into a claim of the ID token, the access token, the user info response or the introspection answer. Each mapper has switches **Add to ID token**, **Add to access token**, **Add to userinfo**, **Add to token introspection** (newer releases also **Add to lightweight access token**).
- A **client scope** is a named bundle of mappers and role scope mappings that many clients share. The client also has a hidden **dedicated scope** (`<client>-dedicated`) for mappers that belong to that client alone.
- A client links a scope as **Default** or **Optional**. The docs: for **default** scopes the mappers and role scope mappings "are always applied, regardless of the value used for the scope parameter"; **optional** scopes apply "only when requested by the scope parameter" of the authorization request. Example from the docs: with `profile` and `email` default and `phone` and `address` optional, `scope=openid phone` gives the claims of `profile`, `email` and `phone`.
- **Include in token scope** on a client scope decides whether its name appears in the token's `scope` claim (and in the token response and introspection answer). Several built-in scopes have it off.
- **Who may use a scope:** if a client scope has no role scope mappings, every user may use it; if it has, the user must hold at least one of those roles, otherwise none of its mappers apply and its name is not in `scope` (docs, *Client scopes permissions*).
- Use the **Evaluate** tab (section 1a, step 7) to see the effect.

Built-in scopes and what they do (admin guide; the lists of claims are from the guide and from the capstone realm file; check your version in **Client scopes**):

| Scope | What it adds | Note |
|---|---|---|
| `openid` | marks an OIDC request | not a client scope you manage; it is the meta value of the request |
| `basic` | `sub`, `auth_time` | Default; in the capstone realm too. |
| `profile` | `name`, `family_name`, `given_name`, `preferred_username`, ... | OIDC standard claims. |
| `email` | `email`, `email_verified` | `email_verified` is `true` only when the user's **Email verified** is on. |
| `roles` | **realm roles** in `realm_access.roles`, **client roles** in `resource_access.<client>.roles`, and the **audience resolve** mapper (section 7) | Not defined by OIDC; **not added to the `scope` claim** (docs). Access token only by default. |
| `web-origins` | `allowed-origins` | For CORS; not in `scope`. |
| `offline_access` | permission to get an **offline token**, a refresh token that outlives the SSO session | Optional; see section 8. |
| `microprofile-jwt` | `upn` and a `groups` claim that holds the **realm roles** | Careful: this `groups` is roles, not Keycloak groups. |
| `address`, `phone` | the OIDC claims of the same name | Optional. |

Your own scopes (`myapp:read`, `myapp:write`, `myapp-api-audience`) are client scopes you create. A scope with no mapper (like `tasks:read` in the capstone) is just a **label** that appears in the token's `scope` claim; the API then checks that label. The capstone's rule is worth copying: the effective permission is the scope **and** the role (alice with `tasks:admin` may use admin routes, bob with the same scope may not, because he lacks the role).

**Role scope mappings and "Full scope allowed".** The roles that reach a token are the roles the user holds **intersected** with the roles the client's scope allows (docs, *Role mappings in the token*). The dedicated scope's tab **Scope** has the switch **Full scope allowed**. The 26.x admin guide says this switch "is deprecated and will be removed in a future release": with it on, every token carries every role of the user. The guide recommends turning it off on every client and adding the needed **role scope mappings** explicitly (and offers a client policy with the *Full Scope Disabled* executor to enforce it). The capstone realm leaves it on to keep the file small; for your own realm turn it off and test with **Evaluate**.

## 6. The authorization-code exchange with PKCE

```mermaid
sequenceDiagram
    autonumber
    actor U as User in a browser
    participant C as Your client app
    participant K as Keycloak (realm myrealm)
    participant B as Your API
    C->>C: make code_verifier (random), code_challenge = S256 of it, state, nonce
    C->>K: GET /realms/myrealm/protocol/openid-connect/auth with client_id, redirect_uri, scope, state, nonce, code_challenge, code_challenge_method=S256
    K->>U: login page (password, MFA, social login)
    U->>K: credentials
    K->>C: redirect to redirect_uri with code and state
    C->>C: check state
    C->>K: POST /realms/myrealm/protocol/openid-connect/token with grant_type=authorization_code, code, code_verifier, redirect_uri, client_id (no secret)
    K->>C: access token (JWT), ID token, refresh token
    C->>B: API request with Authorization: Bearer access token
    B->>K: GET /realms/myrealm/protocol/openid-connect/certs (once, then cached)
    B->>B: verify signature, iss, aud, exp, then scope and role
    B->>C: 200, or 401 and 403
```

Text description: the app invents a random secret (`code_verifier`) and sends only its SHA-256 hash (`code_challenge`) in the first request. The user signs in at Keycloak, never in your app. Keycloak sends a short-lived, single-use `code` back through the browser. Only the real app can swap the code for tokens, because it also sends the secret `code_verifier`. The API receives the access token, which is a signed JWT, and checks it locally with Keycloak's public keys; it does not call Keycloak for every request (so a stolen access token works until it expires: keep it short, section 8).

The request that starts the flow (placeholders; a library builds this for you):

```text
GET /realms/myrealm/protocol/openid-connect/auth
    ?client_id=myapp-web
    &response_type=code
    &redirect_uri=https%3A%2F%2Fapp.example.com%2Fauth%2Fcallback
    &scope=openid%20profile%20myapp%3Aread
    &state=<random>
    &nonce=<random>
    &code_challenge=<base64url(SHA-256(code_verifier))>
    &code_challenge_method=S256
```

The token request that ends it (a public client sends `client_id` and no secret; a confidential client authenticates, by default with HTTP Basic or `client_id` and `client_secret` in the body, docs *Client credentials*):

```text
POST /realms/myrealm/protocol/openid-connect/token
Content-Type: application/x-www-form-urlencoded

grant_type=authorization_code&code=<code>&redirect_uri=<same as above>&client_id=myapp-web&code_verifier=<verifier>
```

The `code` is single use and its lifetime is short: the realm's **Tokens** tab has **Client login timeout**, "the maximum time before clients must finish the Authorization Code Flow" (the capstone sets `accessCodeLifespan` to 60 seconds). On failure the token endpoint answers a JSON `error` such as `invalid_grant`; the usual causes are a reused or expired code, a different `redirect_uri` than in the first request, or a wrong `code_verifier`.

One Keycloak-specific answer: when the user has an SSO session but the login tab's authentication session has expired, the redirect can carry `error=temporarily_unavailable` and `error_description=authentication_expired`. The docs say the app should simply start a new authorization request, which signs the user in again silently.

## 7. `aud` and roles, carefully

### The audience (`aud`)

- **Keycloak does not put your API in `aud` by default.** The admin guide says it directly: "The frontend client itself is not automatically added to the access token audience", and audiences "can be added to the token by two ways": the **Audience resolve** mapper (client roles) or a **hardcoded audience** mapper. Without either, an access token has no `aud` for your API (a typical fresh-realm token has `aud: account`, because the default user roles include client roles of the built-in `account` client and the audience resolve mapper of the `roles` scope adds every client that owns a role in the token; the `Evaluate` tab shows what you get).
- The ID token's audience is the client ID, so an API that checks `aud` for its own name also refuses ID tokens. RFC 9068 (the JWT profile for access tokens) intends `aud` to identify the resource server; Keycloak lets you do that with the two mappers below.
- **Option 1: hardcoded audience.** An **Audience** mapper in a client scope: **Included Client Audience** `myapp-api` (or **Included Custom Audience** for any string, "for example a URL", docs). Link the scope to the client as default (always in `aud`) or optional (only when the app asks with `scope=myapp-api-audience`). This is what the capstone does with `tasks-api-audience` and the realm file part 3. Use it when your API authorizes on realm roles or scopes, because it does not depend on the user holding a client role.
- **Option 2: audience resolve.** The `roles` scope already holds the **Audience resolve** mapper: for every client that has at least one client role present in the token, that client's ID is added to `aud`. So create **client roles** on `myapp-api` (**Clients > myapp-api > Roles**), assign them to users, and add the client role scope mapping to the web client's dedicated scope or to a scope the client requests. The docs' worked example (service1, service1-role, service1-scope, frontend-client) does exactly that; note the docs' warning that the audience then appears only for users who hold such a role. It fits an API that wants **client roles** (`resource_access.myapp-api.roles`).
- **More than one API:** with several audience scopes requested, `aud` becomes a list (`"aud": ["service1", "service2"]`). An API must accept a string **or** a list (the capstone contract says so). If service1 must call service2 for the user but the app must not call service2 directly, use **token exchange** instead of one broad token (docs, *Audience support*; [04b](04b-apis-and-server-apps.md)).
- **One shared public client for all first-party apps** or **one client per app** (web, mobile, desktop, worker): per-app clients have their own redirect URIs, lifetimes and scopes and show up in `azp`, but all tokens of the realm share **one issuer**, so the API needs only one issuer and one audience. **Opinion:** one client per app is cleaner and costs nothing extra in Keycloak.
- Always validate `aud`. A token issued to another application of the same realm must not open your API: that is exactly what the audience check prevents.

### Roles and groups in the token

| Option | How | Token claim | When |
|---|---|---|---|
| **A. Realm roles as they are** | Keep the `roles` scope on the client. Check role names in the API. | `"realm_access": {"roles": ["admin"]}` | Simplest, nothing to configure; the capstone uses it. The claim is a **nested object**, so some libraries need a small adapter (04b). Access token only. |
| **B. A flat `roles` claim** | Add a mapper **User Realm Role** (or **User Client Role**) to a client scope: **Token Claim Name** `roles`, **Multivalued** on, **Add to access token** on. | `"roles": ["admin"]` | Most libraries and middleware read a top-level array without code; same shape as other identity providers. Create it in the dedicated scope of one client, or in a shared scope. |
| **C. Client roles** | Roles live on the API's client (`myapp-api`); the built-in `roles` scope writes them. | `"resource_access": {"myapp-api": {"roles": ["editor"]}}` | Roles that belong to one API; also fills `aud` through audience resolve. Add a **User Client Role** mapper with **Client ID** `myapp-api` and **Token Claim Name** `roles` to flatten it. |
| **D. Groups** | Add a **Group Membership** mapper: **Token Claim Name** `groups`, **Full group path** on or off, **Add to access token**. | `"groups": ["/Engineering/Backend"]` (with the full path) or `["Backend"]` | When people are organised in a hierarchy (departments) and the API decides by membership. Groups are not roles: a group can carry roles (users inherit the role mappings of their groups and parent groups, docs), and that is usually the better design: put roles on groups, let the token carry roles. The path with slashes is a Keycloak convention, with the quirk that a slash inside a name is not escaped unless the server option `--spi-group--jpa--escape-slashes-in-group-path` is set (docs, *Groups*). |

How realm roles reach the token (docs, *Role mappings in the token*): the roles are the user's roles, **including roles of the user's groups and the child roles of composite roles**, intersected with the client's role scope mappings. The realm role mapper's default claim is `realm_access.roles`, the client role mapper's `resource_access`, and both can be changed with **Token Claim Name**; to change the claim for one client only, remove the default `roles` scope from the client and add the mapper to its dedicated scope. A service account's token uses the service account's roles instead of a user's.

A mapper can emit `realm_access.roles` or `roles`; the capstone backends of [04b](04b-apis-and-server-apps.md) read `realm_access.roles`. The authentik guide shows the same names in reverse: a scope mapping that mimics Keycloak so that a backend written for Keycloak needs no code change.

What an access token can look like. **Placeholders, not a capture** (a real capture, with its caveats, is in the backend-dotnet chapter `03-identity.md`, step 2):

```json
{
  "iss": "https://sso.example.com/realms/myrealm",
  "sub": "<the user's UUID>",
  "aud": "myapp-api",
  "azp": "myapp-web",
  "typ": "Bearer",
  "exp": "<issue time + 300 seconds>",
  "iat": "<issue time>",
  "scope": "openid profile email myapp:read",
  "realm_access": { "roles": ["admin"] },
  "preferred_username": "alice"
}
```

Real tokens carry more claims (`jti`, `sid`, `auth_time`, `acr`, `allowed-origins`, `resource_access`, ...). A role that is missing is almost always one of five things: the `roles` scope is not linked to the client, the role is not mapped to the user (or to one of their groups), **Full scope allowed** is off and no role scope mapping covers the role, the mapper's **Add to access token** is off, or the app reads the ID token, which by default does not carry roles ([07](07-troubleshooting.md)).

Do not authorize on the **ID token**: it is for the client. APIs get the access token. And do not authorize on a role alone when data belongs to a team or a tenant: the API checks "may this user touch this row".

**Lightweight access tokens.** The docs warn that a Keycloak access token contains PII (claims such as the e-mail). A client policy executor (`use-lightweight-access-token`) can issue a token with only the essential claims; mappers then need **Add to lightweight access token** on, and the API fetches the rest from the introspection endpoint. That trade (privacy against a call per request) is covered in [06 Operate and harden](06-operate-and-harden.md).

## 8. Lifetimes, refresh, logout, machine clients

| Setting (console) | Meaning |
|---|---|
| **Realm settings > Tokens > Access Token Lifespan** | How long an access token is valid. A backend cannot revoke a token before it expires, so keep it short; the capstone realm uses 300 seconds (5 minutes). Per client, **Advanced > Advanced settings** has an **Access Token Lifespan** override. |
| **Tokens > Revoke Refresh Token** | Refresh token rotation: "Keycloak revokes refresh tokens and issues another token that the client must use", so each refresh token works once and the client must store the new one from every refresh response (docs, *Refresh token rotation*). The capstone enables it (`revokeRefreshToken: true`, `refreshTokenMaxReuse: 0`). With it off, an old refresh token stays valid until its session ends, so a stolen one is as good as the current one. Recommended for public clients. |
| **Sessions > SSO Session Idle / SSO Session Max** | The browser session at Keycloak ends after this much inactivity (reset by authentication requests and refresh requests) or at the latest after the maximum (capstone: 30 minutes and 10 hours). The docs add a two-minute window to the idle timeout when persistent user sessions are not active. |
| **Client Session Idle / Client Session Max** (realm or per client) | A shorter limit for one client's refresh tokens than for the whole SSO session; zero means "same as SSO". |
| **Tokens > Client login timeout** | Time allowed to finish the code flow (section 6). |
| `offline_access` scope | An **offline token** is a refresh token that is tied to an offline session: it outlives the browser SSO session and is governed by **Offline Session Idle** (and the optional **Offline Session Max**). Ask for it only in apps that need to stay signed in for weeks (a phone app), not in a SPA. A normal code flow already returns a refresh token: **unlike some other providers, no extra scope is needed for a refresh token.** |

**Refresh.** `POST` to the token endpoint with `grant_type=refresh_token`, `refresh_token`, `client_id` (and the secret for a confidential client). The refresh token is tied to the user session; the client must refresh "at least once per specified interval" or the session is idle. If the SSO session ended at Keycloak, the refresh request fails: that is how an app learns about a logout elsewhere when it has no other channel (docs, *RP-Initiated Logout* and *Refresh token grant*).

**Logout.** RP-initiated logout means redirecting the browser to `/realms/myrealm/protocol/openid-connect/logout` (docs). Parameters: `id_token_hint` (the ID token Keycloak issued), `post_logout_redirect_uri`, `client_id`, `state`. Docs rules: "you need to include either the `client_id` or `id_token_hint` parameter in case the `post_logout_redirect_uri` is included", and the redirect must match one of the client's **Valid post logout redirect URIs**; without `id_token_hint` the user may be asked to confirm the logout. The client setting **Logout confirmation** shows a "You are logged out" page with a link to the redirect URI instead of redirecting at once. Libraries build the request from `end_session_endpoint` in discovery. This ends the **Keycloak SSO session**, so the user is signed out of every application of the realm that uses it. Keycloak then tells the clients: with **Front channel logout** on, through iframes in the logout page (the docs warn that CSP can block it and that closing the browser early loses it); otherwise through the **Backchannel logout URL** (a signed *logout token*, OpenID Connect Back-Channel Logout), falling back to the **Admin URL**; if none is set, nothing is sent. For a pure browser app the docs say that the session status check (the `keycloak-js` iframe) or the short token life is often enough, and that the next refresh fails once the SSO session is gone. **Back-channel logout** needs your server to be reachable from Keycloak and implement the endpoint; it is the reliable way to end local sessions when an administrator signs the user out (Users > user > **Sessions**, or the **Sessions** page). The docs describe a direct call of the logout endpoint with a refresh token as a legacy, non-standard format "not recommended". A native app that cannot send the browser request should **revoke its refresh token** at `/revoke` and forget its tokens.

**Machine to machine (service accounts).** A confidential client with **Client authentication** on and **Service accounts roles** on can use `grant_type=client_credentials`:

```text
POST /realms/myrealm/protocol/openid-connect/token
Content-Type: application/x-www-form-urlencoded

grant_type=client_credentials&client_id=myapp-worker&client_secret=<secret>
```

The answer has an access token and, by default, **no refresh token and no user session** (docs); ask again when it expires. Its roles come from the client's **Service accounts roles** tab, intersected with the client's role scope mappings (the docs say not to rely on **Full scope allowed**). Add the audience scope to this client too, or the API will reject the token. The `sub` is the service account user, not a person: the API must not treat it as one. Credentials can also be a signed JWT instead of a secret (docs); see [05](05-beyond-oidc.md) for the other authentication methods.

**Introspection.** For an opaque check or revocation awareness, a confidential client posts `token=<access token>` to `/token/introspect` and reads `active`. It costs a network call per check; local validation (next section) does not. [04b](04b-apis-and-server-apps.md) compares them.

## 9. What an API must check, in this order

1. The token is a JWT whose `alg` equals what you expect (**hard-code `RS256`**, the realm default signature algorithm; never read the algorithm from the token to choose the key type; RFC 8725). Pick the verification key by the header's `kid` from the cached JWKS and ignore keys with `use: enc`.
2. The signature. Refresh the JWKS cache on an unknown `kid` (keys rotate when an administrator adds a key in **Realm settings > Keys**), but rarely, so an attacker cannot make you call Keycloak in a loop.
3. `iss` equals your issuer **exactly** (`https://sso.example.com/realms/myrealm`: no trailing slash, the scheme and host that Keycloak is configured with).
4. `aud` contains your API's audience (`myapp-api`). Require the claim to be present: some libraries skip the check when `aud` is missing.
5. `exp` (and `nbf` if present) with a small clock leeway (30 seconds is common).
6. Optional hardening that is specific to Keycloak and not part of any standard: the access token's `typ` claim is `Bearer` (ID tokens carry `ID`, from reading real tokens, such as the capstone sample; verify with Evaluate), and `azp` is one of the client IDs you expect.
7. Then authorization: `scope` for what the client may do, `realm_access.roles` (or `roles`) for what the user may do, and your data rules. Answer **401** with `WWW-Authenticate: Bearer` when the token is missing or invalid, **403** when it is valid but not allowed.

## 10. Six mistakes that hit every stack

1. **Issuer spelled differently** than in the token: a trailing slash added (Keycloak's has none), `localhost` against `127.0.0.1`, `http` against `https`, a different realm name, or Keycloak reached by an internal host name while its hostname setting says another ([02](02-https-and-proxy.md)).
2. **Wrong or missing audience:** the API expects `myapp-api`, but no audience mapper is linked, so `aud` is empty or `account`. Fix the client scope, not the API.
3. **Scope not requested or not linked:** an optional scope is not in the `scope` parameter, or a default scope was never added to the client, so claims or roles are missing. Check with the **Evaluate** tab first.
4. **Redirect URI or web origin not identical:** a trailing slash, a different port, `http` against `https`, a wildcard in the middle (not allowed), `*` in production (dangerous).
5. **Public client without `S256` enforced,** or a confidential client's secret shipped in an app.
6. **Reading the ID token in the API,** reading roles from the ID token (they are in the access token), or storing tokens where scripts can read them (`localStorage`, logs, URLs).

## 11. What differs from Authentik (cheat sheet)

| Topic | Keycloak | Authentik |
|---|---|---|
| Issuer | `https://host/realms/<realm>`, no trailing slash, one per realm | `https://host/application/o/<slug>/` with a trailing slash, one per provider |
| Endpoints | all under the realm address | only discovery, JWKS and end-session under the slug |
| Default `aud` of access token | none for your API; add an audience mapper or client roles | the client ID |
| Roles | built in: `realm_access.roles`, `resource_access` | not built in; use `groups` or a scope mapping |
| Refresh token | issued by default; `offline_access` gives an offline token | only with `offline_access` |
| PKCE | a client setting (`S256` makes it mandatory) | no setting; every client must send it |
| Redirect URI matching | exact, with a wildcard only at the end | strict or regular expression |
| Post logout redirect | its own field, needs `id_token_hint` or `client_id` | a redirect entry of type Post Logout |

Next: [04a Clients: Angular, React, Flutter, mobile, desktop](04a-clients-spa-mobile-desktop.md).
