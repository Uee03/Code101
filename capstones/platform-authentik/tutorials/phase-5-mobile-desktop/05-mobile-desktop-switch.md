---
track: capstone
level: 201
phase: 5
phase_name: mobile-desktop
lesson: 05
title: "Mobile and desktop switch: Flutter, Kotlin, C and C++"
time: 60 min
prerequisites: [capstone-platform-authentik-03, one-of-mobile-flutter-or-mobile-kotlin-or-desktop-c-or-desktop-cpp-phase-2-or-3]
versions: { authentik: "2026.8.7", python: "3.10+", adb: "Android platform tools of your Android Studio" }
verified: not yet run
source: capstones/platform-authentik/source/phase-5-mobile-desktop/05-mobile-desktop-switch/
assets: []
---

# 05. Mobile and desktop switch: Flutter, Kotlin, C and C++

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

## What you will be able to do
By the end of this lesson you will be able to:
- switch the Flutter or Kotlin app from Keycloak to Authentik by changing configuration only, and keep the issuer consistent on an Android emulator with `adb reverse`;
- apply the small code patches that the C and C++ desktop apps need (the discovery address of an issuer that ends with a slash, the `offline_access` scope, and a sign-out that revokes the refresh token) and explain why they are not configuration;
- predict which redirect addresses Authentik accepts (strict, regular expression, kind);
- explain what the desktop sign-out of this chapter ends (the refresh token) and what it leaves (the Authentik browser session), and which logout addresses the browser-based sign-out needs.

## Recap
1. Why must the issuer stay `localhost` on an emulator, and how does the emulator reach it? <details><summary>Answer</summary>The token says `localhost` and every client compares it exactly. `adb reverse tcp:9000 tcp:9000` makes `localhost:9000` inside the emulator reach the host's port 9000.</details>
2. Why do web apps need `offline_access` with Authentik? <details><summary>Answer</summary>Authentik issues a refresh token only when the client requests that scope.</details>
3. Which redirect address do the desktop apps use, and how is it registered? <details><summary>Answer</summary>`http://127.0.0.1:<port>/callback` with a free port chosen at every start; the blueprint registers one regular expression `http://127\.0\.0\.1:\d+/callback`.</details>

## Why it matters
A phone app and a desktop app cannot keep a secret and cannot show their own login form safely; they borrow the system browser, which is why their addresses are special (a custom scheme on the phone, a short-lived loopback port on the desktop). The values below must match what the blueprint registered, exactly, or Authentik refuses the sign-in.

## What you will build
Configuration for the mobile apps (a JSON file for Flutter, two lines of the Gradle file for Kotlin), environment variable files for the desktop apps, three small source patches for C and C++ (scope, discovery address, sign-out), a checker `check_native_config.py`, and a model of Authentik's redirect matching as an exercise.

## Before you start
- Chapter 02 done (Authentik with the blueprint) and, for a real sign-in, chapter 03 done (a backend on 8000 with the Authentik settings). The backend rule of the capstones still holds: the **mobile** apps work with the ASP.NET, Python or Go backend, not with Rust; the desktop apps work with all four.
- One of: **mobile-flutter**, **mobile-kotlin** (Android Studio, an emulator or a USB phone, and `adb`), **desktop-c** or **desktop-cpp** (the toolchain of that capstone), each at the end of its sign-in phase. Make your own copy of the client folder and change the copy.
- Ports: Authentik 9000, backend 8000; on the emulator `adb reverse` forwards 9000 (and, for a USB phone, 8000). Install only one mobile twin at a time: both claim the same custom scheme `com.code101.tasks`.
- Time: about **60 minutes**.
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `capstones/platform-authentik/source/phase-5-mobile-desktop/05-mobile-desktop-switch/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`). The packaged zip is `platform-authentik-phase-5-mobile-desktop.zip` in the repository folder `packs/`.

## Steps

### Step 1. The values that change
| Setting | Keycloak (capstone) | Authentik | Why |
|---------|---------------------|-----------|-----|
| Issuer | `http://localhost:8180/realms/tasksteams` | `http://localhost:9000/application/o/tasks-teams/` | slug and last slash; always `localhost` |
| Client id | `tasks-mobile` (mobile), `tasks-desktop` (desktop) | `tasks-clients` | one provider (ADR-1) |
| Mobile redirect | `com.code101.tasks:/oauth2redirect` | **unchanged** | registered strictly |
| Mobile post-logout | `com.code101.tasks:/logout` | **unchanged**, but now it **must** be registered as a *logout* address | Authentik checks it; the blueprint of this capstone adds it (the 101 lesson did not) |
| Desktop redirect | `http://127.0.0.1:<port>/callback` | **unchanged** | the regular expression of the blueprint |
| Mobile scopes | `openid profile email offline_access tasks:read tasks:write` | **unchanged** | already contains `offline_access` |
| Desktop scopes | `openid profile email tasks:read tasks:write` | add `offline_access` | the desktop apps refresh with a refresh token, which Authentik issues only with that scope |
| Discovery address | `<issuer>/.well-known/openid-configuration` | `<issuer>.well-known/openid-configuration` (the issuer already ends with `/`) | the desktop apps build the address by adding `/`, which would give a double slash |

### Step 2. Flutter: two JSON files, no code
The Flutter capstone reads everything from `--dart-define-from-file`. Replace `config/dev.json` (emulator) with this, and `config/usb.json` (USB phone) with the second file. They differ in one line, the API address.

**File: `config/dev.json`**
```json
{
  "API_BASE_URL": "http://10.0.2.2:8000",
  "OIDC_ISSUER": "http://localhost:9000/application/o/tasks-teams/",
  "OIDC_CLIENT_ID": "tasks-clients",
  "OIDC_REDIRECT_URI": "com.code101.tasks:/oauth2redirect",
  "OIDC_LOGOUT_URI": "com.code101.tasks:/logout"
}
```
**File: `config/usb.json`**
```json
{
  "API_BASE_URL": "http://localhost:8000",
  "OIDC_ISSUER": "http://localhost:9000/application/o/tasks-teams/",
  "OIDC_CLIENT_ID": "tasks-clients",
  "OIDC_REDIRECT_URI": "com.code101.tasks:/oauth2redirect",
  "OIDC_LOGOUT_URI": "com.code101.tasks:/logout"
}
```
Only `OIDC_ISSUER` and `OIDC_CLIENT_ID` differ from the Keycloak files. Why no code change? `lib/core/config.dart` already lists the scopes `openid profile email offline_access tasks:read tasks:write`; `flutter_appauth` reads the discovery document from the issuer (it handles the trailing slash), sends PKCE `S256` itself, and `endSession` sends `id_token_hint` and the post-logout address, which the blueprint now registers. The app's own `UrlPolicy` allows plain HTTP only in debug builds and only for `10.0.2.2`, `localhost` and `127.0.0.1`.

### Step 3. Kotlin: two lines of `app/build.gradle.kts`
The Kotlin capstone writes its settings into `BuildConfig` fields. Change the client id (in `defaultConfig`) and the debug issuer (in `buildTypes { debug { ... } }`). The lines around them do not change.

**File: `app/build.gradle.kts` (changed region 1, `defaultConfig`)**
```kotlin
        buildConfigField("String", "OIDC_CLIENT_ID", "\"tasks-clients\"")
        buildConfigField("String", "OIDC_REDIRECT_URI", "\"com.code101.tasks:/oauth2redirect\"")
        buildConfigField("String", "OIDC_LOGOUT_URI", "\"com.code101.tasks:/logout\"")
```
**File: `app/build.gradle.kts` (changed region 2, `debug`)**
```kotlin
            buildConfigField("String", "OIDC_ISSUER", "\"http://localhost:9000/application/o/tasks-teams/\"")
```
The backslashes are part of the Gradle text: the value of a `BuildConfig` string field is itself a quoted string. `manifestPlaceholders["appAuthRedirectScheme"] = "com.code101.tasks"` stays. The release build reads the issuer from the Gradle property `oidcIssuer`; give it your real HTTPS issuer when you build a release (`-PoidcIssuer=https://.../application/o/tasks-teams/`). `AuthConfig.kt` already requests `openid profile email offline_access tasks:read tasks:write`, so no Kotlin file changes.

### Step 4. The emulator caveat: `adb reverse`
Inside an Android emulator `localhost` is the emulator itself, and `10.0.2.2` is the alias of your computer. The **API** does not care how it is addressed, so the apps use `10.0.2.2:8000`. The **issuer** is a string that must equal the `iss` of the token, and Authentik builds it from the address of the request. A call to `10.0.2.2:9000` would give an issuer with `10.0.2.2`, and the token would no longer match the backends' `localhost` issuer. So the emulator reaches Authentik as `localhost:9000` through a port forward.

**Commands. Folder: any (once per emulator start or USB connection)**
```text
adb reverse tcp:9000 tcp:9000
```
Typical output: `9000` (adb prints the port it reversed). For a **USB phone** also run `adb reverse tcp:8000 tcp:8000` and use `config/usb.json`. List and undo:
```text
adb reverse --list
adb reverse --remove tcp:9000
adb reverse --remove-all
```
If you also kept the Keycloak twin working, its forward is `adb reverse tcp:8180 tcp:8180`; the two do not interfere. The debug network security config of the apps already allows cleartext for `localhost`, `127.0.0.1` and `10.0.2.2`; release builds allow none (use HTTPS, chapter 06).

### Step 5. C desktop app: environment, and three patches
The C app reads three environment variables (`TASKS_API_BASE`, `TASKS_OIDC_ISSUER`, `TASKS_OIDC_CLIENT`). This file sets them for the C app and the two that the C++ app reads. Use the PowerShell file on Windows and the shell file on macOS and Linux.

**File: `clients/desktop/set-env.ps1`**
```powershell
# Dot-source this file in the terminal where you start a desktop app:  . .\set-env.ps1
# C app (desktop-c): reads these three variables.
$env:TASKS_API_BASE = "http://localhost:8000"
$env:TASKS_OIDC_ISSUER = "http://localhost:9000/application/o/tasks-teams/"
$env:TASKS_OIDC_CLIENT = "tasks-clients"
# C++ app (desktop-cpp): reads other names and has no variable for the client id (chapter 05 changes one line).
$env:API_BASE_URL = "http://localhost:8000"
$env:OIDC_ISSUER = "http://localhost:9000/application/o/tasks-teams/"
```
**File: `clients/desktop/set-env.sh`**
```bash
#!/usr/bin/env bash
# Source this file in the terminal where you start a desktop app:  source ./set-env.sh
# C app (desktop-c): reads these three variables.
export TASKS_API_BASE="http://localhost:8000"
export TASKS_OIDC_ISSUER="http://localhost:9000/application/o/tasks-teams/"
export TASKS_OIDC_CLIENT="tasks-clients"
# C++ app (desktop-cpp): reads other names and has no variable for the client id (chapter 05 changes one line).
export API_BASE_URL="http://localhost:8000"
export OIDC_ISSUER="http://localhost:9000/application/o/tasks-teams/"
```
"Dot-source" means running the file **in the current terminal** (the leading `. ` or `source`), so the variables stay set for the program you start next. Running it as a normal script would set them only inside that script. The issuer **keeps** its last slash: the C app compares the `issuer` of the discovery document with this text exactly (`strcmp`), and Authentik's document says `.../tasks-teams/`.

**Patch 1: the scope list.** In `src/config.h`, add `offline_access` (the other line of the file stays):

**File: `src/config.h` (changed line)**
```c
#define TS_SCOPES "openid profile email offline_access tasks:read tasks:write"
```
The scope string is defined once, as the C capstone requires (D-13).

**Patch 2: the discovery address.** In `src/auth.c`, function `discover`, the app builds `<issuer>/.well-known/openid-configuration`. With an issuer that already ends in `/` that is `.../tasks-teams//.well-known/...`, which Authentik does not serve (typical result: HTTP 404, and the app says the discovery document is incomplete). Add the slash only when it is missing:

**File: `src/auth.c` (changed region of `discover`)**
```c
static bool discover(ts_auth *a, ts_problem *err) {
    if (a->have_endpoints) return true;
    char url[400];
    size_t issuer_len = strlen(a->cfg.issuer);
    const char *slash = (issuer_len > 0 && a->cfg.issuer[issuer_len - 1] == '/') ? "" : "/";
    if (!ts_setf(url, sizeof url, "%s%s.well-known/openid-configuration", a->cfg.issuer, slash)) {
```
How it works: `strlen` gives the length; `slash` is the empty string when the last character of the issuer is `/` and `"/"` otherwise; the format string now has two `%s`, the issuer and the separator. The Keycloak issuer (no last slash) still works.

**Patch 3: sign-out.** Today `ts_auth_revoke` sends a back-channel `POST` of `client_id` and `refresh_token` to the `end_session_endpoint`. That is Keycloak behaviour. Authentik's end-session address is built for the browser (`id_token_hint`, `post_logout_redirect_uri`), so the old call ends nothing, the app ignores the answer ("best effort"), and the refresh token would stay valid for its full `hours=8`. The standard way to end a token without a browser is **token revocation (RFC 7009)**, and Authentik has it (`views/token_revoke.py` at the tag 2026.8.7, discovery field `revocation_endpoint`, address `/application/o/revoke/`): for a public client the request needs only `client_id` and `token`, a known token is deleted and answered with `200`, an unknown token is also answered with `200`, and an unknown client id gives `401 invalid_client`. The refresh token is deleted, so the next refresh with it fails with `invalid_grant`. Four changes, all in the names of the app:

**File: `src/auth.h` (changed lines)**
```c
    char revocation_endpoint[320];
```
(this replaces the line `char end_session_endpoint[320];` in the struct) and the comment above the declaration:
```c
/* Worker thread. Best-effort revocation of the refresh token at the identity server (RFC 7009). Does not free refresh_token. */
void ts_auth_revoke(ts_auth *a, const char *refresh_token);
```

**File: `src/auth.c` (changed region of `discover`)**
```c
    bool ok = cJSON_IsString(issuer) && issuer->valuestring != NULL && strcmp(issuer->valuestring, a->cfg.issuer) == 0 &&
              copy_endpoint(root, "authorization_endpoint", a->authorization_endpoint, sizeof a->authorization_endpoint) &&
              copy_endpoint(root, "token_endpoint", a->token_endpoint, sizeof a->token_endpoint) &&
              copy_endpoint(root, "revocation_endpoint", a->revocation_endpoint, sizeof a->revocation_endpoint);
```
**File: `src/auth.c` (the whole function `ts_auth_revoke`)**
```c
void ts_auth_revoke(ts_auth *a, const char *refresh_token) {
    if (refresh_token == NULL || !a->have_endpoints) return;
    ts_buf form;
    ts_buf_init(&form);
    if (form_add(&form, "client_id", a->cfg.client_id) && form_add(&form, "token", refresh_token)) {
        ts_http_response res;
        ts_http_response_init(&res);
        ts_http_request req = {.method = TS_HTTP_POST,
                               .url = a->revocation_endpoint,
                               .content_type = "application/x-www-form-urlencoded",
                               .body = form.data,
                               .body_len = form.len};
        ts_http_send(&req, &res); /* best effort: the local session is already gone */
        ts_http_response_free(&res);
    }
    ts_buf_wipe(&form);
}
```
How it works: `discover` now copies the revocation address of the document instead of the end-session address (the same `copy_endpoint` helper, so the same rule: the document is untrusted input and the address must be HTTPS or loopback). `ts_auth_revoke` keeps its name, its arguments, its caller (`store.c` calls it after the tokens were wiped) and its "best effort" rule; only the address and the form fields change (`token` is the RFC 7009 field name, `client_id` identifies the public client). The helper `form_add` percent-encodes and wipes the encoded copy, as before. Nothing else in the app changes: the sign-out button still wipes the tokens in memory first.

**What this sign-out does not do.** It does not end the Authentik session in the system browser, so pressing sign-in again may log you in without a password until that session ends. It does not invalidate the access token that was already issued (a JWT that backends check offline; at most 5 minutes). To end the browser session as well, the user can sign out in the Authentik user interface; opening the `end_session_endpoint` of the discovery document (`http://localhost:9000/application/o/tasks-teams/end-session/`) in the system browser runs the provider's invalidation flow, which ends the application's session and deletes the access tokens that Authentik stored for that user and provider, but the default invalidation flow (`default-provider-invalidation-flow`, no stages in `blueprints/default/flow-default-provider-invalidation.yaml`) has no stage that logs the user out of Authentik itself. Do **not** add `post_logout_redirect_uri` for a desktop app: when a provider has any logout address, Authentik refuses a `post_logout_redirect_uri` that is not an exact match of a registered **logout** address or that comes without a valid `id_token_hint`, and the blueprint registers no loopback logout address. The mobile and web apps do send `id_token_hint` and their registered logout address (`views/end_session.py`: the hint must be a token of this provider whose `aud` contains the client id and whose `iss` equals the issuer built from the request host; an expired hint is accepted). Not yet run: after this patch, sign out, then try the old refresh token with a manual request: Authentik should answer `400 invalid_grant`.

Make the patch in your own copy of the app. It also works against the Keycloak twin in principle (Keycloak publishes a `revocation_endpoint` too), but this chapter did not check that.

### Step 6. C++ desktop app: four small changes
The C++ app reads `API_BASE_URL` and `OIDC_ISSUER` (set by the file above) and has the client id and the scopes written in `Config`. Change them in `src/core/Config.hpp` (the other lines of the struct do not change):

**File: `src/core/Config.hpp` (changed region)**
```cpp
    std::string clientId{"tasks-clients"};
    std::string scope{"openid profile email offline_access tasks:read tasks:write"};
```
And the discovery address in `src/auth/OidcClient.cpp`, function `discover` (the same slash problem as in C):

**File: `src/auth/OidcClient.cpp` (changed line)**
```cpp
    request.url = config_.issuer + (config_.issuer.ends_with('/') ? "" : "/") + ".well-known/openid-configuration";
```
`std::string::ends_with` needs C++20, which the capstone already uses (`std::stop_token`).

**Sign-out (the same patch 3 as in C).** The C++ app has the same Keycloak-style back-channel call (`OidcClient::endSession` posts `client_id` and `refresh_token` to the `end_session_endpoint`). Replace it with a revocation call (RFC 7009; the reasons, the Authentik answers and what it does not end are in Step 5, patch 3). Three files change. The struct `Endpoints` holds the revocation address instead of the end-session address, and the method is renamed:

**File: `src/auth/OidcClient.hpp` (changed lines)**
```cpp
struct Endpoints {
    std::string authorization;
    std::string token;
    std::string revocation;
};
```
```cpp
    // Revokes the refresh token (RFC 7009). The browser session at the identity provider is not ended.
    [[nodiscard]] Result<void> revoke(const Endpoints& endpoints, const std::string& refreshToken,
                                      std::stop_token stop) const;
```
**File: `src/auth/OidcClient.cpp` (changed lines of `discover`)**
```cpp
    Endpoints endpoints{jsonString(document, "authorization_endpoint"), jsonString(document, "token_endpoint"),
                        jsonString(document, "revocation_endpoint")};
```
```cpp
    for (const std::string* url : {&endpoints.authorization, &endpoints.token, &endpoints.revocation}) {
```
**File: `src/auth/OidcClient.cpp` (the whole function, which replaces `endSession`)**
```cpp
Result<void> OidcClient::revoke(const Endpoints& endpoints, const std::string& refreshToken,
                                std::stop_token stop) const {
    if (endpoints.revocation.empty()) {
        return {};
    }
    QueryBuilder form;
    form.add("client_id", config_.clientId).add("token", refreshToken);
    HttpRequest request;
    request.method = Method::Post;
    request.url = endpoints.revocation;
    request.headers = formHeaders();
    request.body = form.str();
    request.timeout = std::chrono::seconds{5};
    const auto response = transport_->send(request, stop);
    if (!response) {
        return tl::make_unexpected(response.error());
    }
    if (response->status < 200 || response->status >= 300) {
        return tl::make_unexpected(problemFromResponse(*response));
    }
    return {};
}
```
**File: `src/auth/Session.cpp` (changed line in `Session::signOut`)**
```cpp
    return oidc_.revoke(endpoints, refreshToken.reveal(), stop);
```
How it works: only the address (`revocation`, copied by `discover` under the same "https or loopback" rule) and the form field (`token` instead of `refresh_token`) change; the empty-address shortcut, the 5-second timeout, the status check and the order in `signOut` (tokens are wiped first, then the refresh token is revoked) stay. Authentik answers `200` for a revoked or unknown token, so only a network failure or an unknown client id (`401`) comes back as an error, which `Controller::signOut` only logs as a warning (best effort). Not yet run.

### Step 7. Create `scripts/check_native_config.py` and run it
**File: `scripts/check_native_config.py`**
```python
#!/usr/bin/env python3
"""Check that a mobile or desktop client project was switched from Keycloak to Authentik. Standard library only.

  python scripts/check_native_config.py flutter <folder of your mobile-flutter project>
  python scripts/check_native_config.py kotlin <folder of your mobile-kotlin project>
  python scripts/check_native_config.py desktop-c <folder of your desktop-c project>
  python scripts/check_native_config.py desktop-cpp <folder of your desktop-cpp project>

It only reads text files and looks for the lines chapter 05 tells you to write. Exit code 0 when all are present.
"""
import sys
from pathlib import Path

ISSUER = "http://localhost:9000/application/o/tasks-teams/"
SCOPES = "openid profile email offline_access tasks:read tasks:write"
CHECKS = {
    "flutter": [
        (file, text)
        for file in ("config/dev.json", "config/usb.json")
        for text in (f'"OIDC_ISSUER": "{ISSUER}"', '"OIDC_CLIENT_ID": "tasks-clients"')
    ],
    "kotlin": [
        ("app/build.gradle.kts", r'buildConfigField("String", "OIDC_CLIENT_ID", "\"tasks-clients\"")'),
        ("app/build.gradle.kts", 'buildConfigField("String", "OIDC_ISSUER", "\\"' + ISSUER + '\\"")'),
    ],
    "desktop-c": [
        ("src/config.h", f'#define TS_SCOPES "{SCOPES}"'),
        ("src/auth.c", '"%s%s.well-known/openid-configuration"'),
    ],
    "desktop-cpp": [
        ("src/core/Config.hpp", 'clientId{"tasks-clients"}'),
        ("src/core/Config.hpp", "offline_access"),
        ("src/auth/OidcClient.cpp", "ends_with('/')"),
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
The structure is the same as the web checker of chapter 04. The Kotlin texts are written once as a raw string (`r'...'`, backslashes stay as they are) and once with `\\` escapes; both mean the same characters as in the Gradle file.

**Commands. Folder: `platform-authentik-lab`** (replace the path with your client folder)

Flutter:
```text
python scripts/check_native_config.py flutter ../mobile-flutter-copy
```
Expected output when everything is right:
```text
OK   config/dev.json has "OIDC_ISSUER": "http://localhost:9000/application/o/tasks-teams/"
OK   config/dev.json has "OIDC_CLIENT_ID": "tasks-clients"
OK   config/usb.json has "OIDC_ISSUER": "http://localhost:9000/application/o/tasks-teams/"
OK   config/usb.json has "OIDC_CLIENT_ID": "tasks-clients"
4 passed, 0 failed
```
Kotlin:
```text
python scripts/check_native_config.py kotlin ../mobile-kotlin-copy
```
```text
OK   app/build.gradle.kts has buildConfigField("String", "OIDC_CLIENT_ID", "\"tasks-clients\"")
OK   app/build.gradle.kts has buildConfigField("String", "OIDC_ISSUER", "\"http://localhost:9000/application/o/tasks-teams/\"")
2 passed, 0 failed
```
C:
```text
python scripts/check_native_config.py desktop-c ../desktop-c-copy
```
```text
OK   src/config.h has #define TS_SCOPES "openid profile email offline_access tasks:read tasks:write"
OK   src/auth.c has "%s%s.well-known/openid-configuration"
2 passed, 0 failed
```
C++:
```text
python scripts/check_native_config.py desktop-cpp ../desktop-cpp-copy
```
```text
OK   src/core/Config.hpp has clientId{"tasks-clients"}
OK   src/core/Config.hpp has offline_access
OK   src/auth/OidcClient.cpp has ends_with('/')
3 passed, 0 failed
```

### Step 8. Walk through one real sign-in (manual)
1. Authentik, the platform Postgres and a backend with the Authentik settings run.
2. Mobile: start the emulator, run `adb reverse tcp:9000 tcp:9000`, then `flutter run --dart-define-from-file=config/dev.json` (Flutter) or run the debug build from Android Studio (Kotlin). Desktop: set the variables (Step 5) in the terminal and start the app.
3. Press sign-in. The system browser (a Custom Tab on Android) opens Authentik's page at `localhost:9000`. **Predict** the address parameters: `client_id=tasks-clients`, `code_challenge_method=S256`, and the redirect `com.code101.tasks:/oauth2redirect` (mobile) or `http://127.0.0.1:<port>/callback` (desktop).
4. Sign in as carol. The browser hands the code to the app; the app lists carol's teams.
5. Sign out. Mobile: the browser visits Authentik's end-session address (with `id_token_hint`) and returns to `com.code101.tasks:/logout`. Desktop (with patch 3): the tokens are wiped locally and the refresh token is revoked in the background; the Authentik login in the browser stays (see "What this sign-out does not do" in Step 5). Not yet run: copy the refresh token of a signed-in app into a manual refresh request before and after sign-out; the second request should answer `400 invalid_grant`.

## Run it
```text
python scripts/check_native_config.py <flutter|kotlin|desktop-c|desktop-cpp> <your folder>
```
then the walk-through of Step 8.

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
    participant M as Mobile app
    participant B as System browser tab
    participant A as Authentik at localhost 9000
    M->>M: code_verifier, code_challenge S256, state
    M->>B: open authorize with client_id tasks-clients and the custom-scheme redirect
    B->>A: GET authorize (adb reverse carries localhost 9000 to the host)
    U->>A: user name and password in the browser
    A->>B: redirect to com.code101.tasks:/oauth2redirect with code
    B->>M: the operating system hands the address to the app
    M->>A: POST token with code and code_verifier
    A->>M: tokens (refresh token because of offline_access)
```
For the desktop apps the redirect is `http://127.0.0.1:<free port>/callback` and a tiny one-shot web server inside the app receives it. Authentik compares that address with the regular expression `http://127\.0\.0\.1:\d+/callback` using the **whole** text: `http://127.0.0.1/callback` (no port) and `http://127.0.0.1:51234/callback/evil` do not match.

Misconception: "Keycloak and Authentik treat loopback redirects the same." Keycloak ignores the port of a loopback address by itself; Authentik has no such rule, so the pattern with `\d+` is what makes any port work.

## Try it
**Rung 1, guided.** Model the redirect matching. Copy `exercise/starter/redirect_matcher.py` into a folder of your own and finish `is_allowed`. No Docker needed.

**File: `exercise/starter/redirect_matcher.py`**
```python
"""Exercise 5: which redirect addresses does the Authentik provider accept? (no Docker needed)

Authentik compares a redirect address with the registered ones: "strict" means identical text,
"regex" means the whole address must match the pattern (re.fullmatch). The kind (authorization or logout) must match too.
Finish is_allowed and read the output.
Run it:  python redirect_matcher.py
"""
import re

REGISTERED = [
    ("authorization", "strict", "http://localhost:4200/auth/callback"),
    ("authorization", "strict", "http://localhost:5173/auth/callback"),
    ("authorization", "strict", "com.code101.tasks:/oauth2redirect"),
    ("authorization", "regex", r"http://127\.0\.0\.1:\d+/callback"),
    ("logout", "strict", "http://localhost:4200/login"),
    ("logout", "strict", "http://localhost:5173/login"),
    ("logout", "strict", "com.code101.tasks:/logout"),
]

CANDIDATES = [
    ("authorization", "http://localhost:4200/auth/callback"),
    ("authorization", "http://localhost:4200/auth/callback/"),
    ("authorization", "http://127.0.0.1:51234/callback"),
    ("authorization", "http://127.0.0.1/callback"),
    ("authorization", "http://127.0.0.1:51234/callback/evil"),
    ("authorization", "com.code101.tasks:/oauth2redirect"),
    ("authorization", "com.code101.tasks:/logout"),
    ("logout", "http://localhost:5173/login"),
]


def is_allowed(kind, uri):
    """True when a registered entry of the same kind accepts the address."""
    # TODO: loop over REGISTERED; skip entries of another kind; for "strict" compare with ==,
    # for "regex" use re.fullmatch(pattern, uri); return True on the first match, False at the end.
    return False


for kind, uri in CANDIDATES:
    print(f"{'ACCEPT' if is_allowed(kind, uri) else 'REFUSE'} {kind} {uri}")
```
Expected output when you are done:
```text
ACCEPT authorization http://localhost:4200/auth/callback
REFUSE authorization http://localhost:4200/auth/callback/
ACCEPT authorization http://127.0.0.1:51234/callback
REFUSE authorization http://127.0.0.1/callback
REFUSE authorization http://127.0.0.1:51234/callback/evil
ACCEPT authorization com.code101.tasks:/oauth2redirect
REFUSE authorization com.code101.tasks:/logout
ACCEPT logout http://localhost:5173/login
```
**Rung 2, change.** Add a new candidate that would let an attacker's local program receive the code: `http://127.0.0.1:51234/callback?x=http://evil.test`. Predict the result with `fullmatch`, then with `re.match` instead (which only checks the start of the text). Explain in one sentence why the whole-text rule matters.

**Rung 3, stretch (an app change, not a script).** Patch 3 ends the refresh token but not the Authentik login in the browser. Design (do not build) a second step that also opens the `end_session_endpoint` of the discovery document in the system browser: which parameters would you send, why must the desktop app **not** send `post_logout_redirect_uri` with this blueprint, and what does the user see afterwards?

<details><summary>Solution of rung 1</summary>

**File: `exercise/solution/redirect_matcher.py`**
```python
"""Exercise 5: which redirect addresses does the Authentik provider accept? (no Docker needed)

Solution. Run it:  python redirect_matcher.py
"""
import re

REGISTERED = [
    ("authorization", "strict", "http://localhost:4200/auth/callback"),
    ("authorization", "strict", "http://localhost:5173/auth/callback"),
    ("authorization", "strict", "com.code101.tasks:/oauth2redirect"),
    ("authorization", "regex", r"http://127\.0\.0\.1:\d+/callback"),
    ("logout", "strict", "http://localhost:4200/login"),
    ("logout", "strict", "http://localhost:5173/login"),
    ("logout", "strict", "com.code101.tasks:/logout"),
]

CANDIDATES = [
    ("authorization", "http://localhost:4200/auth/callback"),
    ("authorization", "http://localhost:4200/auth/callback/"),
    ("authorization", "http://127.0.0.1:51234/callback"),
    ("authorization", "http://127.0.0.1/callback"),
    ("authorization", "http://127.0.0.1:51234/callback/evil"),
    ("authorization", "com.code101.tasks:/oauth2redirect"),
    ("authorization", "com.code101.tasks:/logout"),
    ("logout", "http://localhost:5173/login"),
]


def is_allowed(kind, uri):
    """True when a registered entry of the same kind accepts the address."""
    for registered_kind, mode, pattern in REGISTERED:
        if registered_kind != kind:
            continue
        if mode == "strict" and uri == pattern:
            return True
        if mode == "regex" and re.fullmatch(pattern, uri):
            return True
    return False


for kind, uri in CANDIDATES:
    print(f"{'ACCEPT' if is_allowed(kind, uri) else 'REFUSE'} {kind} {uri}")
```
Rung 2: `fullmatch` refuses the address with `?x=...` because the pattern ends at `/callback`; `re.match` would accept it because the text **starts** like the pattern. That is why the provider must compare the whole text.
</details>

## Check yourself
1. Which `adb` command keeps the issuer `localhost` on an emulator, and which address does the API keep? <details><summary>Answer</summary>`adb reverse tcp:9000 tcp:9000`; the API stays `http://10.0.2.2:8000`.</details>
2. Why does the C app need a patch but the Flutter app does not? <details><summary>Answer</summary>The C app builds the discovery address itself by adding `/` after the issuer (a double slash with Authentik), while `flutter_appauth` builds it correctly. The C app also lacks `offline_access` in its scope list; Flutter already has it.</details>
3. Predict: is `http://127.0.0.1:8080/callback` accepted as an **authorization** redirect? As a **logout** redirect? <details><summary>Answer</summary>Authorization: yes (regex). Logout: no (no logout entry matches).</details>
4. After the patched C app signed out, why does a refresh with the old refresh token fail, and why can the user still sign in again without a password? <details><summary>Answer</summary>Patch 3 revokes the refresh token at the `revocation_endpoint` (Authentik deletes it, so the refresh answers `invalid_grant`). The Authentik login in the system browser is a separate session that this call does not end. Before the patch the app sent a Keycloak-style request that Authentik does not treat as a revocation, and the token lived for `hours=8`.</details>

## Common mistakes
| Symptom or message | Cause | Fix |
|---|---|---|
| C app: `The identity server's discovery document is incomplete or its issuer does not match.` | patch 2 missing (double slash, HTTP 404), or the issuer variable lacks the last slash | apply patch 2; set `TASKS_OIDC_ISSUER` with the last slash |
| C++ app: the discovery document names a different issuer than the configured one (typical) | `OIDC_ISSUER` lacks the last slash or says `127.0.0.1` | use the value of `set-env` exactly |
| Authentik error page about the redirect address (desktop) | the app registered another path than `/callback`, or no port | the app must send `http://127.0.0.1:<port>/callback`; compare with the pattern in the blueprint |
| The Custom Tab shows a connection error (Android) | no `adb reverse tcp:9000 tcp:9000`, or the emulator was restarted | run it again; `adb reverse --list` shows the forwards |
| Sign-in works, the API says 401 | the backend still validates Keycloak tokens, or the token `iss` says `10.0.2.2` because you used it for Authentik | settings of chapter 03; issuer always `localhost` |
| Sign-out ends on an Authentik error page (mobile) | `com.code101.tasks:/logout` is not registered as a **logout** address (older blueprint) | use the blueprint of this capstone and let the worker apply it |
| After about 5 minutes the desktop app asks for a login again | `offline_access` missing from its scope list | patch 1 |
| Desktop: after sign-out the sign-in button does not ask for a password | the Authentik login in the browser still exists; patch 3 revokes only the refresh token | sign out in the Authentik user interface, or open the end-session address in the browser (Step 5) |

## Best practice
Native apps must use the system browser, the authorization code flow with PKCE and a redirect that only the app can receive; for loopback redirects register the pattern as narrowly as possible. Source: RFC 8252, OAuth 2.0 for Native Apps https://www.rfc-editor.org/info/rfc8252 (loopback redirects in section 7.3) and Authentik OAuth 2.0 provider, redirect URIs https://docs.goauthentik.io/add-secure-apps/providers/oauth2/

## Going further
- The Keycloak versions: [mobile-flutter 02 Auth](../../../mobile-flutter/tutorials/phase-2-auth/02-auth.md) and [desktop-c 03 Auth](../../../desktop-c/tutorials/phase-3-auth/03-auth-pkce.md).
- RFC 7009 (token revocation), used by patch 3: https://www.rfc-editor.org/info/rfc7009 ; Authentik `views/token_revoke.py` and `views/end_session.py` at the tag 2026.8.7: https://github.com/goauthentik/authentik/tree/version/2026.8.7/authentik/providers/oauth2/views

## Summary
- You switched a mobile app by configuration and kept the issuer `localhost` on an emulator with `adb reverse`.
- You applied the discovery, scope and sign-out patches that the C and C++ apps need, and explained why they are code, not configuration.
- You predicted which redirect addresses Authentik accepts, and named what the desktop sign-out ends (the refresh token) and what it leaves (the browser login).

## Next lesson
06. Hardening and migration: HTTPS in front, MFA, reputation, backups, upgrades, and a plan to move users from Keycloak with a rollback.
