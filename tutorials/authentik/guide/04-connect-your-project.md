---
title: "Guide 04: Connect your own project to Authentik (the generic recipe)"
verified: not yet run
updated: 2026-12-01
---

# Guide 04: Connect your project, the generic recipe

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

Back to the [guide](../GUIDE.md). Previous: [03 Blueprints](03-blueprints.md). Next: [04a Clients](04a-clients-spa-mobile-desktop.md) (Angular, React, mobile, desktop) and [04b APIs and server apps](04b-apis-and-server-apps.md). Sources: the authentik *OAuth 2.0 provider*, *Property mappings*, *Machine-to-machine*, *Logout* and *Applications* pages, the bundled blueprint `blueprints/system/providers-oauth2.yaml`, RFC 6749, RFC 7636, RFC 9068, OpenID Connect Core and Discovery (read 2026-12-01). Where a statement comes from the lesson's reading of the authentik source at the tag `version/2026.8.7` rather than the docs, it says so; none of it was run.

Values used below: authentik at `https://sso.example.com` (local: `http://localhost:9000`), application slug `myapp`, public client `myapp-web`, the blueprint of [03](03-blueprints.md).

## 1. The recipe in eight steps

1. **Create an application and an OAuth2/OIDC provider** (blueprint or interface). Note the **slug** and the **client ID**.
2. **Pick the client type:** public with PKCE for apps that cannot keep a secret; confidential for server-side code (section 3).
3. **List the redirect URIs** your app uses, exactly (section 4).
4. **Choose the scopes** the provider offers and the claims they carry (section 5).
5. **Select a signing key** on the provider, so tokens are RS256 and a JWKS exists.
6. **Configure the client** with the issuer (it discovers everything else) and the client ID; request the scopes.
7. **Configure the API** with issuer, JWKS and the accepted audience; check signature, `iss`, `aud`, `exp`, then scope and role (section 9).
8. **Test** with a real token and read its claims (the lesson's step 14 shows how); then walk the [troubleshooting table](07-troubleshooting.md).

## 1a. The click path in the admin interface

Authentik runs ([01 Install](01-install.md)) and you are signed in as `akadmin` at `http://localhost:9000/if/admin/`. Values are for the example project `myapp`; the lesson ([Steps 9 to 12](../101-zero-to-hero/phase-1-identity-with-authentik/01-authentik-zero-to-hero.md)) shows the same screens with the Tasks and Teams values. Menu words can differ a little between releases; the words below were checked in the 2026.8.7 source. Skip any step you do not need.

1. **Groups.** Left menu **Directory**, **Groups**, button **New Group**. **Group Name** `myapp-admins`, leave **Superuser Privileges** off, click **Create**. Repeat for `myapp-users`.
2. **Users.** **Directory**, **Users**, **New User**, choose **Internal User**, **Next**, fill **Username**, **Display Name**, **E-mail**, create. Click the user name, click **Set password**, type a password twice, **Set Password**. Put the user in a group: **Directory > Groups**, click the group, tab **Users**, the **+** (tooltip **Add users**), tick the user, **Confirm**.
3. **A custom scope** (only for a claim of your own, such as `roles`). Left menu **Customization**, **Property Mappings**, **New Property Mapping**, choose **Scope Mapping**, **Next**. Fill **Name**, **Scope name** (what the client requests) and **Expression** (the `roles` expression of [03](03-blueprints.md) is an example), then **Finish**.
4. **Application and provider.** **Applications**, **Applications**, **New Application**. A wizard has five pages:
   1. *Configure the Application*: **Application Name** `My app`, **Slug** `myapp`, **Policy engine mode** `any`. **Next**.
   2. *Choose a Provider Type*: **OAuth2/OpenID Provider**. **Next**.
   3. *Configure OAuth2 Provider*: **Provider Name**; **Authorization Flow** `default-provider-authorization-implicit-consent`; **Client Type** (**Public** for browser, mobile and desktop apps, **Confidential** for server-side code, which then shows a **Client Secret** to copy once into your server's secret store); **Client ID** `myapp-web`; **Grant Types** (tick **Authorization Code** and **Refresh token**); **Redirect URIs/Origins (RegEx)** (one row per address: the **matching** drop-down `Strict` or `Regex`, the URL, and the type drop-down `Authorization` or `Post Logout`); **Signing Key** `authentik Self-signed Certificate`. Open **Advanced protocol settings**: **Access Token Validity** `minutes=5`, **Refresh Token Validity** `hours=8`, **Scopes** (move `openid`, `profile`, `email`, `offline_access` and your own mappings to **Selected Scopes**), **Subject Mode** `Based on the User's UUID`, **Include claims in id_token** on. **Next**.
   4. *Configure Policy Bindings*: **Next** (bind in step 5).
   5. *Review and Submit Application*: **Create Application**.
5. **Who may use it.** **Applications > Applications**, click `My app`, tab **Policy / Group / User Bindings**, **Create or bind...** (older releases: **Bind existing policy/group/user**), choose a group, **Order** `0`, **Create**. With no binding every signed-in user may use the application.
6. **Read the values you need.** **Applications > Providers**, click the provider: the **Overview** tab shows the **Client ID**, the **OpenID Configuration URL**, the **OpenID Configuration Issuer**, the **Authorize URL** and the **Token URL**. Open the **OpenID Configuration URL** in a browser: you see a JSON document whose `issuer` is the value your API must accept.

## 2. The addresses (official endpoint table)

| What | Address (replace `<slug>`) |
|---|---|
| Discovery document | `/application/o/<slug>/.well-known/openid-configuration` |
| Issuer (`iss`) | `https://sso.example.com/application/o/<slug>/` (with the trailing slash) |
| JWKS (public signing keys) | `/application/o/<slug>/jwks/` |
| Authorization | `/application/o/authorize/` |
| Token | `/application/o/token/` |
| User info | `/application/o/userinfo/` |
| Token revocation | `/application/o/revoke/` |
| Token introspection | `/application/o/introspect/` |
| Device authorization | `/application/o/device/` |
| End session (logout) | `/application/o/<slug>/end-session/` |

Facts to remember:

- **Only the discovery, JWKS and end-session addresses contain the slug.** The authorization, token, user info, revocation, introspection and device endpoints are global. Consequence: an OIDC library that insists that every endpoint starts with the issuer will reject authentik; see the first mistake of [04a](04a-clients-spa-mobile-desktop.md).
- Reserved slugs that cannot be used: `authorize`, `token`, `device`, `userinfo`, `introspect`, `revoke`.
- **Issuer mode.** Default: each provider has its own issuer based on the slug (the docs call this recommended). The alternative **global** mode gives every provider the same issuer, the root URL `https://sso.example.com/`, while discovery stays under `/application/o/<slug>/...`. A client that derives the discovery address from the issuer cannot find it in global mode: keep the default unless you know why not.
- The issuer uses the host name and scheme of the request (the lesson read this in the source, `get_issuer(request)`): reach authentik by the same public address everywhere.
- The JWKS endpoint is public on purpose and holds only public keys (docs). Your API fetches it server to server: proxies and firewalls must not challenge it.

Check the discovery document and note the two values you will configure (typical output; JSON key order differs):

```powershell
Invoke-RestMethod http://localhost:9000/application/o/myapp/.well-known/openid-configuration | Select-Object issuer, jwks_uri, token_endpoint, end_session_endpoint
```

```bash
curl -s http://localhost:9000/application/o/myapp/.well-known/openid-configuration
```

## 3. Public or confidential client?

| Your app | Client type | Notes |
|---|---|---|
| Single-page app in a browser (Angular, React, Vue) | **Public**, authorization code with **PKCE** | No client secret exists. The docs: public clients "should use the authorization code flow with PKCE". |
| Mobile app (Android, iOS, Flutter) | **Public** + PKCE, system browser, private-use scheme or HTTPS link redirect | RFC 8252: use the system browser, never an embedded web view. |
| Desktop app | **Public** + PKCE, loopback redirect `http://127.0.0.1:<port>/...` | RFC 8252 section 7.3. |
| Server-rendered web app (Express, Django, ASP.NET MVC, Rails) | **Confidential**; the server holds the secret and exchanges the code | The browser never sees tokens; keep the session in a cookie. |
| API that only validates tokens | **No client at all** | A resource server needs the issuer, the JWKS and the accepted audience; it never calls the token endpoint. |
| Daemon, job, script without a user | **Confidential**, `client_credentials` grant | The service client in [03](03-blueprints.md). Authentik treats the password grant like client credentials. |
| TV or device without a browser | Device code flow | The docs have a *Device code flow* page; not covered here. |

Never put a client secret into a browser bundle, a mobile app or a desktop binary: whoever unpacks it owns the secret. If a library demands a secret for a public client, the library setting is wrong (see `dummyClientSecret` remarks in [04a](04a-clients-spa-mobile-desktop.md)).

**Public client and PKCE in authentik.** Read at the tag 2026.8.7 (`views/authorize.py`, `token/authorization_code.py`): the code verifier is checked against the code challenge **only when the client sent a challenge**, there is no setting that makes PKCE mandatory, a challenge without `code_challenge_method` is treated as `plain`, and a verifier without a challenge is refused (downgrade protection). Discovery lists `plain` and `S256`. Therefore the server does not force PKCE: security depends on every client sending `code_challenge_method=S256` (never `plain`). All libraries in 04a and 04b do this by default for the code flow. (An expression policy on the application can refuse requests without a challenge: it sees `oauth_code_challenge` in `request.context`; results are cached, so treat it as an extra, not a switch.)

## 4. Redirect URIs

The provider only sends the browser back to addresses on its list (a "redirect URI" error page otherwise).

| Kind | Example | Rule |
|---|---|---|
| Web app, strict | `https://app.example.com/auth/callback` | **Strict** means identical, character by character: scheme, host, port, path, trailing slash. |
| Local web dev | `http://localhost:4200/auth/callback` | `localhost` and `127.0.0.1` are different. |
| Mobile, private-use scheme | `com.example.myapp:/oauth2redirect` | Reverse domain name, one slash (RFC 8252 section 7.1). |
| Desktop loopback | `http://127.0.0.1:\d+/callback` as **regex** | The port changes at every start, so the pattern allows any port. RFC 8252: use the IP literal `127.0.0.1`, not `localhost`, and let the OS pick a free port. |
| Post-logout | `https://app.example.com/` | Register as type **Post Logout** (the provider form separates the entry types "Authorization" and "Post Logout"; in blueprints and the API the value is `logout`). |

Docs: leaving the list empty makes authentik **save the first redirect URI it sees**; do not rely on that, and prefer explicit entries. With regular expressions remember that `.` matches any character: write `\.`. Keep regexes narrow; a broad pattern turns the provider into an open redirector.

## 5. Scopes and claims

Rules from the docs:

- The client must **request** the scope, and the provider must **include** the scope mapping. If either is missing, the mapping's claims are not returned.
- Claims from scope mappings reach the **ID token and the access token only if "Include claims in id_token" is on** for the provider; they are always available from the user info endpoint.
- If the client requests **no scope at all**, authentik treats it as if all configured scopes were requested.
- Several mappings may return the same claim: lists are merged without duplicates, dictionaries are merged key by key, other values are replaced by the mapping evaluated last (mappings are evaluated sorted by scope name).
- By default every user who may use the application may request every scope of its provider. An **expression policy** bound to the application can restrict a scope to a group (the docs show `request.context["oauth_scopes"]` with `ak_is_group_member`).

Default scopes and what the bundled mappings return (from the bundled `providers-oauth2.yaml` at the tag 2026.8.7; check your version):

| Scope | Claims | Note |
|---|---|---|
| `openid` | none | Marks an OIDC request. |
| `profile` | `name`, `given_name`, `family_name`, `preferred_username`, `nickname`, **`groups`** (list of group names), `picture` (only a real URL) | The `groups` claim lives here. |
| `email` | `email`, `email_verified` | `email_verified` defaults to `False` since authentik 2025.10; see the docs page *Verify email addresses* before relying on it. |
| `entitlements` | `entitlements` and **`roles`**, both the names of the user's application entitlements | Application entitlements exist since 2024.12 (section 7). |
| `offline_access` | none | A refresh token is issued only when the client requests this scope and the provider includes the mapping. |
| `goauthentik.io/api`, `goauthentik.io/oidc/dcr`, `bound_key` | special | Not needed for normal apps. |

Your own scopes (`tasks:read`, `roles`, `myapp:jobs`) are scope mappings you add: [03](03-blueprints.md) shows one.

## 6. The authorization-code exchange with PKCE

```mermaid
sequenceDiagram
    autonumber
    actor U as User in a browser
    participant C as Your client app
    participant A as Authentik
    participant B as Your API
    C->>C: make code_verifier (random), code_challenge = S256 of it, state
    C->>A: GET /application/o/authorize/ with client_id, redirect_uri, scope, state, code_challenge, code_challenge_method=S256
    A->>U: sign-in flow (identification, password, MFA)
    U->>A: credentials
    A->>C: redirect to redirect_uri with code and state
    C->>C: check state
    C->>A: POST /application/o/token/ with grant_type=authorization_code, code, code_verifier, redirect_uri, client_id (no secret)
    A->>C: access token (JWT), ID token, refresh token if offline_access
    C->>B: API request with Authorization: Bearer access token
    B->>A: GET /application/o/slug/jwks/ (once, then cached)
    B->>B: verify signature, iss, aud, exp, then scope and role
    B->>C: 200, or 401 and 403
```

Text description: the app invents a random secret (`code_verifier`) and sends only its SHA-256 hash (`code_challenge`) in the first request. The user signs in at Authentik, never in your app. Authentik sends a short-lived, single-use `code` back through the browser. Only the real app can swap the code for tokens, because it also sends the secret `code_verifier`. The API receives the access token, which is a signed JWT, and checks it locally with Authentik's public keys; it does not call Authentik for every request (so a stolen access token works until it expires: keep it short).

Code lifetime and reuse: the code can be used once and expires after a short time (docs); the lesson read a default of about one minute in the source.

## 7. `aud` and groups to roles, carefully

### The audience (`aud`)

- In authentik the audience of a token is by default the **client ID of the provider that issued it** (`IDToken.new` sets `aud = provider.client_id`, a single string; the docs say the same for back-channel logout tokens). So `aud` names the **client**, not your API.
- RFC 9068 (the JWT profile for access tokens) intends `aud` to identify the resource server. The documentation has no setting for another audience, but the source at the tag 2026.8.7 lets a **scope mapping** replace it: `IDToken.to_dict()` copies the claims of the mappings over the standard fields, so a mapping on a requested scope that returns `{"aud": [provider.client_id, "tasks-api"]}` (a list that keeps the client ID, which OpenID Connect clients check in the ID token) gives both tokens that audience. The same works for `sub` (the documented route for `sub` is the provider's **Subject mode**). `azp` cannot be replaced in access tokens: `to_access_token()` sets it to the client ID afterwards. This is **undocumented behaviour**, read in the source and not run: pin the version, test the first token (decode it, [04b](04b-apis-and-server-apps.md)), and keep the plain rule below as the fallback. Claims reach the tokens only while **Include claims in id_token** is on and the requested scopes contain the mapping's scope.
- Without such a mapping your API accepts the client IDs of the clients that may call it.
- **One shared public client for all first-party apps** (what the lesson does): the API checks one audience. Simple; all apps share redirect URIs, lifetimes and revocation.
- **One provider per client** (web, mobile, worker): each has its own redirect URIs, lifetimes and grant types, and each token has **its own issuer** (the slug differs) **and audience**. The API must accept a list of issuers and audiences. With **Issuer mode** "Same identifier is used for all providers" (`issuer_mode: global`) all providers share one issuer, `https://authentik.company/`, so the API could keep one issuer; the price (docs): the discovery document is still served under `/application/o/<slug>/.well-known/openid-configuration`, not under the issuer, so clients that derive the discovery address from the issuer need it set explicitly, and the tokens of all clients share one `iss`. **Opinion:** per-client providers are cleaner for production; one shared client is easier for a first project.
- Always validate `aud`. A token issued for another application of the same Authentik must not open your API: that is exactly what the audience check prevents.

### The `groups` claim and a `roles` array

Three ways to give your API something to authorize on; choose one:

| Option | How | Token claim | When |
|---|---|---|---|
| **A. Use `groups` as it is** | Clients request `profile`. Check group names in the API. | `"groups": ["myapp-admins"]` | Fastest. Your API knows authentik's group names (a coupling). |
| **B. A `roles` scope mapping** | The mapping of [03](03-blueprints.md) turns a group attribute into role names; clients request `roles`. | `"roles": ["admin"]` | Roles are your vocabulary; renaming a group does not touch the API. **Recommended.** |
| **C. Application entitlements** | Create entitlements inside the application and bind groups or users; clients request `entitlements`. | `"entitlements": [...]` and `"roles": [...]` (same names) | Authorization is per application, managed in the application. Needs 2024.12 or later. Bindings of policies are not supported on entitlements (docs). |

A mapping can also emit `realm_access.roles` to look like Keycloak (the lesson does), so a backend written for Keycloak needs no code change.

What an access token can look like. **Placeholders, not a capture:**

```json
{
  "iss": "https://sso.example.com/application/o/myapp/",
  "sub": "<the user's UUID>",
  "aud": "myapp-web",
  "exp": "<issue time + 300 seconds>",
  "iat": "<issue time>",
  "scope": "openid profile roles",
  "preferred_username": "alice",
  "groups": ["myapp-admins"],
  "roles": ["admin"]
}
```

Real tokens carry more claims (the lesson names `azp`, `jti`, `auth_time`, `amr`, `sid`). A role that is missing is almost always one of four things: the client did not request the scope, the scope mapping is not on the provider, "Include claims in id_token" is off, or the user is in no group that carries the attribute ([07](07-troubleshooting.md)).

Do not authorize on the **ID token**: it is for the client. APIs get the access token. And do not authorize on a role alone when data belongs to a team or a tenant: the API checks "may this user touch this row".

## 8. Lifetimes, refresh, logout

| Setting | Meaning |
|---|---|
| Access token validity | Provider field `access_token_validity`, format `minutes=5`. The lesson read a default of `hours=1` in the source. A backend cannot revoke a token before it expires, so keep it short; 5 minutes is the value used by the repository's Keycloak realm and by the lesson. |
| Refresh token validity | `refresh_token_validity`; the lesson read a default of `days=30`. Set what your policy allows (the blueprint uses `hours=8`). |
| Code validity | `access_code_validity`, a short time. |
| Refresh token threshold | `refresh_token_threshold`: when a refresh token has less than this validity left it is renewed; `seconds=0` renews it on every use. The OAuth page lists "automatic refresh token rotation". |
| `offline_access` | Since authentik 2024.2 clients receive **only an access token** unless they request `offline_access` and the provider includes that scope mapping. Without it a SPA cannot renew silently and the user signs in again when the access token expires. |

**Logout.** RP-initiated logout means redirecting the browser to the end-session endpoint `/application/o/<slug>/end-session/` (docs). By default **only that application's session ends**: the user stays signed in at authentik and in other apps. To end the authentik session too, see the docs page *Single Logout* ("Choose the logout behavior for a provider"). Libraries usually build the request from `end_session_endpoint` in discovery and add `id_token_hint` and `post_logout_redirect_uri`; register that return address as a **Post Logout** redirect URI (API value `logout`). Read in `views/end_session.py` at the tag 2026.8.7: if the provider has at least one Post Logout entry, a request with `post_logout_redirect_uri` must also carry a valid `id_token_hint` (a token of this provider: signature, `iss` as built from the request host, and `aud` containing the client ID; an expired token is accepted) and the address must match a Post Logout entry exactly (strict or regex), otherwise Authentik shows an error page; a `post_logout_redirect_uri` is ignored (no redirect) when the provider has no Post Logout entry at all. A native app that cannot send these (the desktop apps of the capstone) should not send the parameter, and can end its refresh token with the revocation endpoint instead. **Back-channel and front-channel logout** (provider fields *Logout URI* and *Logout method*) let authentik tell your app that a session ended; your app must implement the endpoint. Back-channel logout is the only way users are logged out when their session is ended administratively (user deactivated, session deleted), and it needs your app to be reachable from authentik. Revoke tokens at `/application/o/revoke/`; both public and confidential providers can revoke their own tokens, but only a confidential provider can introspect.

## 9. What an API must check, in this order

1. The token is a JWT with `alg` equal to what you expect (**hard-code `RS256`**; never read the algorithm from the token to choose the key type; RFC 8725). A provider without a signing key signs with HS256 and exposes no JWKS: fix the provider, do not "accept HS256".
2. The signature, with the key whose `kid` matches the header, from the cached JWKS. Refresh the cache on an unknown `kid`, rarely.
3. `iss` equals your issuer **exactly** (including the trailing slash and the scheme).
4. `aud` contains an accepted client ID. Require the claim to be present.
5. `exp` (and `nbf` if present) with a small clock leeway.
6. Then authorization: `scope` for what the client may do, `roles` for what the user may do, and your data rules.

## 10. Six mistakes that hit every stack

1. **Issuer spelled differently** than in the token: missing trailing slash, `localhost` against `127.0.0.1`, `http` against `https`, wrong slug.
2. **Wrong audience:** the API expects an API name; authentik puts the client ID there.
3. **Scope not requested** (`roles`, `profile`, `offline_access`), so claims or the refresh token are missing.
4. **Redirect URI not identical:** a trailing slash, a different port, `http` against `https`.
5. **No signing key on the provider:** tokens are HS256, there is no usable JWKS.
6. **Reading the ID token in the API** or storing tokens where scripts can read them (`localStorage`, logs, URLs).

Next: [04a Clients: Angular, React, mobile, desktop](04a-clients-spa-mobile-desktop.md).
