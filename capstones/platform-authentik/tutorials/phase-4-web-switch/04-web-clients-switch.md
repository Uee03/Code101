---
track: capstone
level: 201
phase: 4
phase_name: web-switch
lesson: 04
title: "Web clients switch: Angular and React"
time: 60 min
prerequisites: [capstone-platform-authentik-03, capstone-web-angular-02-or-capstone-web-react-02]
versions: { authentik: "2026.8.7", python: "3.10+", angular_oauth2_oidc: "the version of your web-angular capstone", oidc_client_ts: "the version of your web-react capstone" }
verified: not yet run
source: capstones/platform-authentik/source/phase-4-web-switch/04-web-clients-switch/
assets: []
---

# 04. Web clients switch: Angular and React

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

## What you will be able to do
By the end of this lesson you will be able to:
- change the sign-in configuration of the Angular or the React capstone from Keycloak to Authentik, naming each changed value and why it changes;
- explain why `angular-oauth2-oidc` needs `strictDiscoveryDocumentValidation: false` with Authentik and what that flag relaxes;
- check your configuration with a script before you start the app;
- walk through sign-in and sign-out once and read the authorize address to confirm PKCE `S256`.

## Recap
1. Which client id do all clients use with Authentik, and which Keycloak client ids does it replace? <details><summary>Answer</summary>`tasks-clients`; it replaces `tasks-web`, `tasks-mobile` (and `tasks-desktop`) because one provider means one issuer for the backends (ADR-1).</details>
2. Why does the issuer end with a slash? <details><summary>Answer</summary>Authentik builds it as `<host>/application/o/<slug>/`. Clients and backends compare it character for character with the `iss` of the token.</details>
3. What does `offline_access` do in Authentik? <details><summary>Answer</summary>It is the scope that makes Authentik issue a refresh token; without it the app gets only an access token.</details>

## Why it matters
You keep your passport and your travel plans; you only change which office issues the visa. The web apps already know how to do the authorization code flow with PKCE. What changes is **where** they go (issuer), **who they say they are** (client id), **what they ask for** (scopes) and one library setting that assumed Keycloak's address layout.

## What you will build
Configuration changes in a copy of the capstone you have: for Angular the two environment files and one line of `auth.config.ts`, for React the `.env` file and one line of `config.ts`. A checker script confirms the lines. No component, service or guard changes, and no generated API client changes (the contract is untouched).

## Before you start
- The Authentik stack of chapter 02 is running, a backend with the Authentik settings of chapter 03 answers on port 8000 (`python scripts/conformance_authentik.py` printed `18 passed, 0 failed`), and you have the **web-angular** or **web-react** capstone at the end of its phase 2 (sign-in) or later, with Node.js as that capstone requires. Do the half that matches your client; the other half is a good comparison.
- Ports: Authentik 9000, backend 8000, Angular dev server 4200 **or** React dev server 5173. These two origins are exactly the ones the blueprint registers; any other port is refused.
- Always open the app as `http://localhost:4200` or `http://localhost:5173`, never `127.0.0.1`.
- Time: about **60 minutes**.
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `capstones/platform-authentik/source/phase-4-web-switch/04-web-clients-switch/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`). The packaged zip is `platform-authentik-phase-4-web-switch.zip` in the repository folder `packs/`.
- Do not edit the capstone repository itself if it is the course copy: make your own copy of the client folder and change that.

## Steps

### Step 1. The values that change
| Setting | Keycloak (capstone) | Authentik | Why |
|---------|---------------------|-----------|-----|
| Issuer (authority) | `http://localhost:8180/realms/tasksteams` | `http://localhost:9000/application/o/tasks-teams/` | Authentik's issuer: host, `/application/o/`, the application slug, **last slash** |
| Client id | `tasks-web` | `tasks-clients` | the one public provider of ADR-1 |
| Scopes | `openid profile email tasks:read tasks:write` | `openid profile email offline_access tasks:read tasks:write` | Authentik issues a refresh token only when `offline_access` is requested; both apps renew tokens with it. No `roles` scope is needed: the claims hang on `openid` (ADR-3) |
| Redirect URI (the app's own) | `http://localhost:4200/auth/callback`, `http://localhost:5173/auth/callback` | **unchanged** | registered strictly in the blueprint |
| Post-logout address | `http://localhost:4200/login`, `http://localhost:5173/login` | **unchanged** | registered as logout addresses; Authentik requires an `id_token_hint` with it, which both apps already send |
| Library check of the discovery document | strict | Angular: strict **off** | Authentik's authorize and token endpoints are not under the issuer path (see Step 3) |
| PKCE | `S256`, required by the realm | `S256`, **sent by the app** | Authentik cannot require it; the apps already send it (ADR-11) |

### Step 2. Angular: change two files
In your copy of the **web-angular** project (any chapter from 02 on), the sign-in settings come from `src/environments/environment.ts`; `ng serve` uses `src/environments/environment.development.ts`, so **both files change** (they are identical in the capstone). Replace both with this content (the same file as `clients/angular/environment.ts` in the pack).

**File: `src/environments/environment.ts` (and the same text in `src/environments/environment.development.ts`)**
```ts
export const environment = {
  apiBaseUrl: 'http://localhost:8000',
  issuer: 'http://localhost:9000/application/o/tasks-teams/',
  clientId: 'tasks-clients',
  scopes: 'openid profile email offline_access tasks:read tasks:write',
};
```
Three lines differ from the Keycloak version: `issuer`, `clientId` and `scopes` (the new word is `offline_access`). The admin step-up in `auth.config.ts` still appends ` tasks:admin` when alice asks for it.

Now one line in `src/app/auth/auth.config.ts`. Find the block below and change the line marked with the new value (the lines around it do not change):

**File: `src/app/auth/auth.config.ts` (changed region)**
```ts
    requireHttps: 'remoteOnly',
    strictDiscoveryDocumentValidation: false,
    disablePKCE: false,
```
Before the change the middle line says `strictDiscoveryDocumentValidation: true,`. Everything else in the file stays: `redirectUri: origin + '/auth/callback'`, `postLogoutRedirectUri: origin + '/login'`, `responseType: 'code'`, `disablePKCE: false`.

### Step 3. Why Angular needs that one line
The library, with strict validation on, refuses a discovery document when **any endpoint URL does not start with the issuer** (its own documentation of the setting says "every url provided by the discovery document has to start with the issuer's url"). Keycloak puts everything under the issuer path. Authentik does not:

| Value | Keycloak | Authentik |
|-------|----------|-----------|
| issuer | `http://localhost:8180/realms/tasksteams` | `http://localhost:9000/application/o/tasks-teams/` |
| authorization endpoint | `.../realms/tasksteams/protocol/openid-connect/auth` (starts with the issuer) | `http://localhost:9000/application/o/authorize/` (**does not**) |
| token endpoint | `.../realms/tasksteams/protocol/openid-connect/token` (starts with the issuer) | `http://localhost:9000/application/o/token/` (**does not**) |
| end-session endpoint | under the issuer | `http://localhost:9000/application/o/tasks-teams/end-session/` (starts with the issuer) |
| keys (`jwks_uri`) | under the issuer | `http://localhost:9000/application/o/tasks-teams/jwks/` (starts with the issuer) |
| user info endpoint | under the issuer | `http://localhost:9000/application/o/userinfo/` (**does not**) |
| revocation endpoint | under the issuer | `http://localhost:9000/application/o/revoke/` (**does not**) |

Which of these the library enforces (`validateDiscoveryDocument` in `oauth-service.ts`, read on its `master` branch; discovery endpoints from `views/provider.py` at the tag 2026.8.7): the authorization, end-session, user info and keys addresses make the document **invalid**; the token and revocation addresses are only logged. So the cause is not the last slash of the issuer (the library adds none when the issuer already ends with `/`, and the document's `issuer` equals the configured one exactly); it is that Authentik's shared endpoints live under `/application/o/` and not under `/application/o/<slug>/`. There is no smaller configuration that keeps strict validation with `issuer_mode: per_provider`: the only variant is `issuer_mode: global` (issuer `http://localhost:9000/`, every endpoint starts with it) together with an explicit discovery address, which the backends, the desktop apps and the guide do not assume (ADR-1 in the TDD).

With `false`, the library skips only that "starts with the issuer" rule. It **still** compares the `issuer` of the discovery document with the configured issuer (`skipIssuerCheck` stays at its default `false`), still checks `iss` and `aud` of the ID token, still sends and checks `state` and `nonce`, and `requireHttps: 'remoteOnly'` still demands HTTPS for every host except localhost. The loss is small, but it is a loss: a discovery document served by a compromised issuer could name an endpoint on another host. That is why the issuer must come from your own configuration and the document must come over HTTPS in production (chapter 06). React's `oidc-client-ts` has no such rule.

### Step 4. React: change `.env` and one line
In your copy of the **web-react** project the sign-in settings come from the environment (Vite reads `.env` when the dev server **starts**) and from `src/config.ts`. Replace `.env` (copy `.env.example` to `.env` first if you have no `.env`) with:

**File: `.env`**
```text
VITE_API_BASE_URL=http://localhost:8000
VITE_OIDC_AUTHORITY=http://localhost:9000/application/o/tasks-teams/
VITE_OIDC_CLIENT_ID=tasks-clients
```
This is the same text as `clients/react/.env.example` in the pack. `VITE_OIDC_AUTHORITY` is the issuer; `oidc-client-ts` adds `.well-known/openid-configuration` to it (it handles the slash) and later compares the `iss` of the ID token with the `issuer` of that document, so both keep their last slash. `.env` is git-ignored in the capstone; keep it that way.

The scopes are written in `src/config.ts`. Change the `scopes` line (the line above it does not change):

**File: `src/config.ts` (changed region)**
```ts
  clientId: env.VITE_OIDC_CLIENT_ID ?? 'tasks-web',
  scopes: 'openid profile email offline_access tasks:read tasks:write',
};
```
The default after `??` still says `tasks-web`; it is used only when `.env` does not define the variable, which is why you set `.env`. (Change the defaults too if you want a fail-safe: `'tasks-clients'` and the Authentik issuer.) `src/auth/oidc-config.ts` stays as it is: `redirect_uri` is `<origin>/auth/callback`, `post_logout_redirect_uri` is `<origin>/login`, `response_type: 'code'` and PKCE is on (`disablePKCE: false`).

### Step 5. Create `scripts/check_web_config.py` and run it
A script that only reads your files confirms the lines. It is standard-library Python.

**File: `scripts/check_web_config.py`**
```python
#!/usr/bin/env python3
"""Check that a web client project was switched from Keycloak to Authentik. Standard library only.

  python scripts/check_web_config.py angular <folder of your web-angular project>
  python scripts/check_web_config.py react <folder of your web-react project>

It only reads text files and looks for the lines chapter 04 tells you to write. Exit code 0 when all are present.
"""
import sys
from pathlib import Path

ISSUER = "http://localhost:9000/application/o/tasks-teams/"
ANGULAR_ENVIRONMENT = [
    f"issuer: '{ISSUER}'",
    "clientId: 'tasks-clients'",
    "offline_access",
]
CHECKS = {
    "angular": [
        (file, text)
        for file in ("src/environments/environment.ts", "src/environments/environment.development.ts")
        for text in ANGULAR_ENVIRONMENT
    ] + [("src/app/auth/auth.config.ts", "strictDiscoveryDocumentValidation: false")],
    "react": [
        (".env", f"VITE_OIDC_AUTHORITY={ISSUER}"),
        (".env", "VITE_OIDC_CLIENT_ID=tasks-clients"),
        ("src/config.ts", "offline_access"),
    ],
}


def main():
    if len(sys.argv) != 3 or sys.argv[1] not in CHECKS:
        print(__doc__)
        return 2
    folder = Path(sys.argv[2])
    checks = CHECKS[sys.argv[1]]
    failed = 0
    for relative, text in checks:
        path = folder / relative
        if not path.is_file():
            print(f"FAIL {relative}: file not found")
            failed += 1
        elif text in path.read_text(encoding="utf-8"):
            print(f"OK   {relative} has {text}")
        else:
            print(f"FAIL {relative} lacks {text}")
            failed += 1
    print(f"{len(checks) - failed} passed, {failed} failed")
    return 0 if failed == 0 else 1


if __name__ == "__main__":
    sys.exit(main())
```
How it works: `CHECKS` maps a client name to a list of `(file, text)` pairs. The Angular list is built with a nested loop over the two environment files and the three required texts, plus the one `auth.config.ts` line (that is 7 pairs). `main()` prints the usage text and exits with code 2 for a wrong command line, then prints `OK` or `FAIL` for each pair and a summary.

**Commands. Folder: `platform-authentik-lab`** (replace the path with your client folder)

Angular:
```text
python scripts/check_web_config.py angular ../web-angular-copy
```
Expected output when everything is right:
```text
OK   src/environments/environment.ts has issuer: 'http://localhost:9000/application/o/tasks-teams/'
OK   src/environments/environment.ts has clientId: 'tasks-clients'
OK   src/environments/environment.ts has offline_access
OK   src/environments/environment.development.ts has issuer: 'http://localhost:9000/application/o/tasks-teams/'
OK   src/environments/environment.development.ts has clientId: 'tasks-clients'
OK   src/environments/environment.development.ts has offline_access
OK   src/app/auth/auth.config.ts has strictDiscoveryDocumentValidation: false
7 passed, 0 failed
```
React:
```text
python scripts/check_web_config.py react ../web-react-copy
```
Expected output:
```text
OK   .env has VITE_OIDC_AUTHORITY=http://localhost:9000/application/o/tasks-teams/
OK   .env has VITE_OIDC_CLIENT_ID=tasks-clients
OK   src/config.ts has offline_access
3 passed, 0 failed
```
A `FAIL` line names the file and the text that is missing.

### Step 6. Walk through sign-in and sign-out once
1. Authentik, the platform Postgres and the backend (with the settings of chapter 03) are running.
2. Start your client: Angular `npm start` (or `ng serve`, port 4200), React `npm run dev` (port 5173).
3. Open `http://localhost:4200` (Angular) or `http://localhost:5173` (React) and press the sign-in button.
4. **Read the address bar** at the Authentik page. **Predict** first: which of `client_id`, `scope`, `code_challenge_method` and `redirect_uri` will you see? Expected: `client_id=tasks-clients`, a `scope` that contains `offline_access tasks:read tasks:write`, `code_challenge_method=S256`, and `redirect_uri` equal to `http://localhost:4200/auth/callback` (or 5173). If `code_challenge_method` is missing the app would be sending no PKCE at all: stop and fix the app, because Authentik would not refuse it (ADR-11).
5. Sign in as carol with `carol-local-fake`. You return to the app; the app calls `GET /v1/me`, which answers with carol's roles (`member`) and her Mobile Team from the seed data (her `sub` is the seed id, thanks to the mapping of chapter 02).
6. With Angular, sign in as alice and use the admin step-up (`tasks:admin`): the new sign-in carries the extra scope; alice's role is `admin`, so the audit log opens. As carol the same step-up gives her the scope but the API still answers 403: scope **and** role decide.
7. Sign out. The app sends you to Authentik's end-session address with `id_token_hint` and `post_logout_redirect_uri`, then back to `/login`. After sign-out, `/teams` must send you to the login page.

Two cookies matter to know: browsers do not separate cookies by port, so `localhost:8180` (Keycloak) and `localhost:9000` (Authentik) share one cookie jar; the cookie names differ, so both work. If you see a login loop after switching providers, clear the cookies for `localhost`.

## Run it
```text
python scripts/check_web_config.py angular <your Angular folder>
python scripts/check_web_config.py react <your React folder>
```
then the walk-through of Step 6.

If you start from the unzipped pack (the `code` folder has no `.env` yet), create it and bring the stack up first. Expected output (typical; not yet run):
```text
python scripts/make_env.py
docker compose -p platform-authentik up -d --wait
python scripts/check_discovery.py
python scripts/conformance_authentik.py --identity-only
```
```text
wrote .env with 4 generated secrets
...
5 passed, 0 failed
...
3 passed, 0 failed
```

## How it works
```mermaid
sequenceDiagram
    autonumber
    actor U as User
    participant W as Web app 4200 or 5173
    participant A as Authentik
    participant B as Backend 8000
    W->>A: GET discovery under the issuer (CORS answered for the registered origins)
    W->>W: code_verifier, code_challenge S256, state, nonce
    W->>A: authorize with client_id tasks-clients and the scopes
    A->>U: sign-in flow
    U->>A: user name and password
    A->>W: redirect to the registered address with code and state
    W->>A: POST token with code and code_verifier, no secret
    A->>W: access token, ID token, refresh token (offline_access)
    W->>B: API calls with the access token
```
Browser apps call Authentik's discovery, token and userinfo addresses across origins. Read at the tag 2026.8.7 (`views/provider.py`, `token.py`, `userinfo.py`, `utils.py`): these three views call `cors_allow` with the `url` of **every redirect address of the provider**, and a request is answered with CORS headers only when its `Origin` has the same scheme, host name and port as one of them (the checks are part of the actual request; a preflight `OPTIONS` is answered for any origin). That is why registering exactly `http://localhost:4200/...` and `http://localhost:5173/...` also makes CORS work, and why another port or `127.0.0.1` fails with a browser CORS error. The JWKS address answers with `Access-Control-Allow-Origin: *`; the authorize address is a browser navigation, not a cross-origin call. One consequence: a token request with an unknown `client_id` has no provider, so its error answer carries **no** CORS headers and the browser shows a CORS error instead of `invalid_client`; look at the Network tab, or check the client id first.

Misconception: "PKCE is switched on in Authentik." There is no such switch. The app sends the challenge; Authentik checks the verifier only when a challenge was sent, and a challenge without `code_challenge_method` counts as `plain` (the discovery document offers `plain` and `S256`). Your protection is the app's configuration (`disablePKCE: false`, `S256`) and this walk-through.

## Try it
**Rung 1, guided.** Why does Angular's strict check fail? Copy `exercise/starter/discovery_rules.py` into a folder of your own and finish the two functions. No Docker needed.

**File: `exercise/starter/discovery_rules.py`**
```python
"""Exercise 4: why Angular needs strictDiscoveryDocumentValidation: false with Authentik (no Docker needed).

angular-oauth2-oidc, with strict validation on, refuses a discovery document when an endpoint URL does not
start with the issuer. Finish the two functions and read the output.
Run it:  python discovery_rules.py
"""
KEYCLOAK = {
    "issuer": "http://localhost:8180/realms/tasksteams",
    "authorization_endpoint": "http://localhost:8180/realms/tasksteams/protocol/openid-connect/auth",
    "token_endpoint": "http://localhost:8180/realms/tasksteams/protocol/openid-connect/token",
    "end_session_endpoint": "http://localhost:8180/realms/tasksteams/protocol/openid-connect/logout",
    "jwks_uri": "http://localhost:8180/realms/tasksteams/protocol/openid-connect/certs",
}

AUTHENTIK = {
    "issuer": "http://localhost:9000/application/o/tasks-teams/",
    "authorization_endpoint": "http://localhost:9000/application/o/authorize/",
    "token_endpoint": "http://localhost:9000/application/o/token/",
    "end_session_endpoint": "http://localhost:9000/application/o/tasks-teams/end-session/",
    "jwks_uri": "http://localhost:9000/application/o/tasks-teams/jwks/",
}


def discovery_url(issuer):
    """Return the address of the discovery document: the issuer, a slash only when it is missing, then .well-known/openid-configuration."""
    # TODO 1: the Authentik issuer already ends with a slash, the Keycloak one does not.
    return ""


def outside_issuer(doc):
    """Return the names of the endpoints (every key except issuer) whose URL does not start with the issuer, in dictionary order."""
    # TODO 2: compare doc[name] with doc["issuer"] using startswith.
    return []


for name, doc in [("keycloak", KEYCLOAK), ("authentik", AUTHENTIK)]:
    print(f"{name} discovery URL: {discovery_url(doc['issuer'])}")
    print(f"{name} outside the issuer: {outside_issuer(doc)}")
```
Expected output when you are done:
```text
keycloak discovery URL: http://localhost:8180/realms/tasksteams/.well-known/openid-configuration
keycloak outside the issuer: []
authentik discovery URL: http://localhost:9000/application/o/tasks-teams/.well-known/openid-configuration
authentik outside the issuer: ['authorization_endpoint', 'token_endpoint']
```
**Rung 2, change.** Take your Angular copy and change **only** `clientId` back to `'tasks-web'`. Predict what Authentik does at sign-in (the client id is unknown, so Authentik answers with an error page instead of the login), then restore it. Do the same with the React `.env`.

**Rung 3, stretch.** Both apps keep tokens in memory only. Write down what a user experiences after a page reload with Authentik when the app uses `offline_access` refresh tokens, and what would have to be true for the app to stay signed in without the `ts.hint` shortcut of the capstones (hint: where would the refresh token live, and what does the platform TDD say about `localStorage`?).

<details><summary>Solution of rung 1</summary>

**File: `exercise/solution/discovery_rules.py`**
```python
"""Exercise 4: why Angular needs strictDiscoveryDocumentValidation: false with Authentik (no Docker needed).

Solution. Run it:  python discovery_rules.py
"""
KEYCLOAK = {
    "issuer": "http://localhost:8180/realms/tasksteams",
    "authorization_endpoint": "http://localhost:8180/realms/tasksteams/protocol/openid-connect/auth",
    "token_endpoint": "http://localhost:8180/realms/tasksteams/protocol/openid-connect/token",
    "end_session_endpoint": "http://localhost:8180/realms/tasksteams/protocol/openid-connect/logout",
    "jwks_uri": "http://localhost:8180/realms/tasksteams/protocol/openid-connect/certs",
}

AUTHENTIK = {
    "issuer": "http://localhost:9000/application/o/tasks-teams/",
    "authorization_endpoint": "http://localhost:9000/application/o/authorize/",
    "token_endpoint": "http://localhost:9000/application/o/token/",
    "end_session_endpoint": "http://localhost:9000/application/o/tasks-teams/end-session/",
    "jwks_uri": "http://localhost:9000/application/o/tasks-teams/jwks/",
}


def discovery_url(issuer):
    """Return the address of the discovery document: the issuer, a slash only when it is missing, then .well-known/openid-configuration."""
    separator = "" if issuer.endswith("/") else "/"
    return f"{issuer}{separator}.well-known/openid-configuration"


def outside_issuer(doc):
    """Return the names of the endpoints (every key except issuer) whose URL does not start with the issuer, in dictionary order."""
    return [name for name, url in doc.items() if name != "issuer" and not url.lower().startswith(doc["issuer"].lower())]


for name, doc in [("keycloak", KEYCLOAK), ("authentik", AUTHENTIK)]:
    print(f"{name} discovery URL: {discovery_url(doc['issuer'])}")
    print(f"{name} outside the issuer: {outside_issuer(doc)}")
```
The sample documents of this exercise list only a few endpoints; the two Authentik endpoints in it that are global (`authorize` and `token`) are outside the issuer path, which is exactly what the strict rule trips over. The real document also lists `userinfo`, `introspect`, `revoke` and `device` outside the issuer path (Step 3).
</details>

## Check yourself
1. Which three lines of the Angular environment file change? <details><summary>Answer</summary>`issuer`, `clientId` and `scopes` (which gains `offline_access`).</details>
2. Why do both Angular environment files change? <details><summary>Answer</summary>`ng serve` replaces `environment.ts` with `environment.development.ts`, so the development file is the one a dev server really uses.</details>
3. Predict: with `offline_access` missing from the scopes, what breaks first? <details><summary>Answer</summary>Sign-in works, but the first token renewal fails because Authentik issued no refresh token; the app falls back to the login page after about 5 minutes.</details>
4. The app is opened as `http://127.0.0.1:4200`. What happens? <details><summary>Answer</summary>That origin is not a registered redirect address, so Authentik refuses the sign-in request; and the app's own address would not match `redirect_uri` either.</details>

## Common mistakes
| Symptom or message | Cause | Fix |
|---|---|---|
| Angular reports an invalid discovery document (typical: a message that an address does not start with the issuer) | `strictDiscoveryDocumentValidation` is still `true` | Set it to `false` (Step 2) |
| Angular says the issuer in the document differs from the configured issuer (typical) | the configured issuer lacks the last slash, or uses `127.0.0.1` | copy the issuer exactly: `http://localhost:9000/application/o/tasks-teams/` |
| Authentik shows an error page about the redirect address instead of the login | the app runs on a port or host that is not registered | use `http://localhost:4200` or `http://localhost:5173` exactly |
| Browser console: `has been blocked by CORS policy` on the token or discovery call | the page origin is not the origin of a registered redirect address, or the `client_id` is unknown (that answer has no CORS headers) | same fix; check the scheme, host and port, then the client id (`tasks-clients`) in the Network tab |
| Authentik answers with an error about an unknown client | `clientId` still says `tasks-web` | use `tasks-clients` |
| The app signs in, then every API call is 401 | the backend still validates Keycloak tokens | apply the settings of chapter 03 and restart the backend |
| After about 5 minutes the app returns to the login page | no refresh token: `offline_access` is missing from the scopes | add it (Step 2 and Step 4) |
| React ignores your new `.env` | Vite reads `.env` only when the dev server starts | stop and start `npm run dev` |

## Best practice
Use the authorization code flow with PKCE for browser apps, keep tokens out of long-lived storage, and treat the identity provider's address as configuration you can check, not as a string spread through the code. Source: RFC 9700, Best Current Practice for OAuth 2.0 Security https://www.rfc-editor.org/info/rfc9700 and Authentik OAuth 2.0 provider https://docs.goauthentik.io/add-secure-apps/providers/oauth2/

## Going further
- The Keycloak versions of these chapters: [Angular capstone, 02 Sign in with Keycloak](../../../web-angular/tutorials/phase-2-auth/02-sign-in-keycloak.md) and [React capstone, 02 Sign in](../../../web-react/tutorials/phase-2-auth/02-sign-in.md).
- Gaps found while writing this chapter are in [CONTRACT-NOTES.md](../../CONTRACT-NOTES.md).

## Summary
- You switched an Angular or React client to Authentik by changing the issuer, the client id and the scopes, and one library flag for Angular.
- You explained why that flag is needed and what it relaxes.
- You checked the files with a script and confirmed PKCE `S256` in the authorize address.

## Next lesson
05. Mobile and desktop switch: Flutter, Kotlin, C and C++, with the emulator caveat and two small desktop patches.
