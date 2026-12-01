# What "done" means for a capstone

Use this page to decide, honestly and without special tools, whether your capstone is finished. Each row has a **criterion**, what **good looks like**, and a **check** you can do with `curl`, a browser, `docker` and `python`.

Requirement ids come from each capstone's `TDD.md`. They are **per capstone**: `R-xx` in the platform and the four backends, `W-xx` in the web clients, `M-xx` in the mobile clients, `D-xx` in the desktop clients. The same topic therefore has a different number in each TDD; the tables name the capstone with each id. Where no id exists, the row says "see the capstone TDD".

> Most capstone chapters are drafts (`verified: not yet run`); the platform and the four backends were run. Where this rubric says "run", your own run is the proof. If a check cannot work on your machine, say so in your README.

## How to score

For every row mark **Met**, **Partly** or **Not yet**. A capstone is **done** when:

1. every row marked *Must* in your capstone's TDD is Met (the tables below are the short version),
2. no row in the **Security** group is "Not yet",
3. you have written the **reflection** (last section).

Choose the section for your capstone: [Backend](#backend-capstones), [Web client](#web-clients-angular-and-react), [Mobile client](#mobile-clients-flutter-and-kotlin), [Desktop client](#desktop-clients-c-and-c). Everything in [All capstones](#all-capstones) applies to every section.

## All capstones

| Criterion | What good looks like | How to check |
|-----------|----------------------|--------------|
| README and run instructions | A new reader can start the project from a clean checkout with copy-paste commands for Windows PowerShell and macOS/Linux: prerequisites with versions, `.env.example` copied to `.env`, start, check, stop. States which backend and client it was run against. | Ask someone, or yourself on a clean folder, to follow only the README. Every command works as written, in order. |
| Identity provider | Keycloak (platform) or Authentik (platform-authentik): the rubric rows below say "Keycloak"; with Authentik read "Authentik" and use the Authentik capstone TDD requirement ids (`A-xx`) and its `conformance_authentik.py`. The target is the same `18 passed, 0 failed`. | Run the matching conformance script; compare the token claims (`iss`, `aud`, `roles`) with the capstone README. | platform-authentik A-xx |
| Diagram | A Mermaid (or draw.io) diagram in the README shows the parts and how they talk: client, backend, Keycloak, Postgres, ports. | The diagram renders on GitHub; ports match the course table (8000 backend, 8180 Keycloak, 5432 Postgres, 4200 Angular, 5173 React). |
| Docker Compose clean up | The README ends with the clean-up command and it removes everything the project started. Compose uses a project name and loopback-only published ports. | Run `docker compose -p <name> down -v --remove-orphans`; then `docker ps -a`, `docker volume ls` and `docker network ls` list nothing of the project. |
| Secrets | No real secret in Git. Only `.env.example` with fake demo values; `.env` is git-ignored. Demo passwords are labelled demo only. | `git status` and `git log -p` show no `.env`, key or token. `git ls-files` lists `.env.example` and not `.env`. |
| Contract is the source of truth | You did not edit the platform `openapi.yaml`; your code uses only its 27 operations. | A byte comparison of your copy with `capstones/platform/openapi.yaml` shows no difference (Windows `Get-FileHash`, macOS/Linux `shasum -a 256`). |
| Reflection | The reflection section is written (see the end of this page). | The README has it and it names at least one thing that went wrong. |

## Backend capstones

Python (`R-xx` in `capstones/backend-python/TDD.md`), ASP.NET, Go and Rust. Requirement ids below are given per capstone where they exist.

### Conformance and contract

| Criterion | What good looks like | How to check | Ids |
|-----------|----------------------|--------------|-----|
| Conformance | The platform script passes every check: `18 passed, 0 failed`. A backend may claim the contract only then. | Start the platform (`docker compose -p platform up -d --wait`) and your backend, then from `capstones/platform` run `python scripts/conformance.py` (use `BASE_URL` when the API is not on `http://127.0.0.1:8000`). The last line is `18 passed, 0 failed` and the exit code is 0. | Platform R-22; Python R-23; Go R-20; Rust R-22 |
| Contract fidelity | All 27 operations exist with the contract's paths, methods, success and error statuses; `/v1` prefix; cursor pagination (`limit`, `cursor`, `page.nextCursor`); strong `ETag` with `If-Match` (412 stale, 428 missing); `Idempotency-Key` replays with `Idempotent-Replayed: true`. | Walk the three or four operations nearest to your changes in `openapi.yaml` with `curl` and compare status, headers and body shape. The conformance checks `cursor pagination`, `stale If-Match gives 412` and `create task with Idempotency-Key` pass. | Platform R-10, R-12, R-13, R-15; Python R-06, R-09, R-11, R-12; Go R-04, R-10, R-11, R-13; .NET R-01 |
| Stored functions and audit | `create_team`, `complete_task` and `reassign_task` are called as stored functions; each write sets `app.current_user_id` so the audit trail names the caller; the API connects as the limited role `tasks_app`. | Conformance check `audit log` passes (actor is alice, not null). In `psql` as `tasks_app`, changing the schema or the audit log is refused (`permission denied`). | Platform R-08, R-17, R-23; Python R-07, R-08, R-14; Go R-08, R-09 |

### Security checklist

| Criterion | What good looks like | How to check | Ids |
|-----------|----------------------|--------------|-----|
| Authentication | Bearer tokens are validated: RS256 only, signature from the Keycloak JWKS, exact `iss`, `aud` containing `tasks-api`, `exp` required. A forged or expired token is refused. | Call `GET /v1/me` with no token, a garbage token and a valid token: 401, 401, 200. Conformance check `401 without token` passes. | Platform R-20; Python R-15; Go R-14; .NET R-20; Rust R-20 |
| Authorisation | Effective permission is scope **and** role; members see only their own teams (a stranger gets 404); leads manage members. | Conformance check `403 for member on admin route` passes (bob has the scope but not the role). | Platform R-20; Python R-13, R-16; Go R-15 |
| Input validation | Bodies are decoded strictly: unknown fields, wrong types and bad values are rejected with 422 and a pointer to the field; all SQL is parameterised; bodies over 1 MiB are refused (413). | `curl` a body with an extra field and a title of 201 characters: 422 with `errors[].pointer`. Search your SQL for string concatenation: none. | Python R-03, R-20; Go R-06, R-07; Rust R-27 |
| Secrets and configuration | Settings come only from environment variables; a bad value stops start-up; nothing secret in code, image or logs. | `docker history <image>` and `git grep -n password` show only demo values from `.env.example`. | Python R-01; Go R-01; Rust R-26 |
| CORS | Exact origins only (`http://localhost:4200`, `http://localhost:5173`); no wildcard. | A preflight `OPTIONS` from `http://localhost:4200` answers with that origin; from `http://evil.example` it is refused. | Python R-20; Go R-17; Rust R-27 |
| Rate limiting (where taught) | `RateLimit-Limit`, `RateLimit-Remaining`, `RateLimit-Reset` on answers; excess requests get 429 with `Retry-After`. | Response headers of `GET /v1/me` show the three headers; a quick loop of requests reaches 429. | Platform R-14; Python R-19; Go R-16; Rust R-14; .NET R-14 |
| Security headers and container | Security headers set; no stack traces in answers; the container runs as non-root, ports bind to `127.0.0.1`. | `curl -i` lists the headers the hardening chapter names; `docker compose ps` shows `127.0.0.1:8000`; `docker compose exec api id` shows a non-root user (where a shell exists). | Platform R-21; Python R-17, R-18, R-20; Go R-19; Rust R-25 |

### Errors, tests, observability

| Criterion | What good looks like | How to check | Ids |
|-----------|----------------------|--------------|-----|
| Error handling (RFC 9457) | Every error is `application/problem+json` with `type`, `title`, `status`, `detail`, `instance` and `traceId`, including unknown routes, 404, 405, 415 and 500. | `curl -i http://127.0.0.1:8000/v1/nothing` returns `Content-Type: application/problem+json`. Conformance check `problem details shape` passes. | Platform R-09; Python R-02; Go R-05; .NET R-09; Rust R-09 |
| Tests (backends only) | The conformance script is the required test and passes. Your own unit or integration tests are a stretch goal taught in the language track (for example Python 201 and C# 201, "Testing and notes API"); if you add them, they run with the language's normal command and pass. The capstone chapters themselves do not run unit tests. | Conformance passes. If you wrote tests: `pytest`, `dotnet test`, `go test ./...` or `cargo test` exits 0. | see each TDD "Verification" section |
| Observability basics | One structured (JSON) log line per request with a trace or request id and the user id; refused requests (401, 403, 429) are logged; no token, body or password is ever logged; `GET /health` reports the database (200 `ok` or 503 `degraded`). | Make one good and one bad request and read `docker compose logs api`: ids present, no secrets. `curl http://127.0.0.1:8000/health` answers without a token. | Platform R-02; Python R-01, R-04, R-21; Go R-02, R-18; Rust R-28 |

## Web clients (Angular and React)

`W-xx` in `capstones/web-angular/TDD.md` and `capstones/web-react/TDD.md`. The ids below are the same in both documents. Unit and end-to-end test suites are **out of scope on purpose** for the client capstones.

| Criterion | What good looks like | How to check | Ids |
|-----------|----------------------|--------------|-----|
| Contract fidelity | `contract/openapi.yaml` is a verbatim copy of the platform file; the typed client is generated from it by one npm script and never edited; every call goes through it. | Hash comparison with the platform file. `npm run smoke` gets a token (client `tasks-smoke`) and calls `getHealth` and `getMe`; it passes against every backend that prints `18 passed, 0 failed`. | W-02, W-03, W-05 |
| Security: sign-in and tokens | Authorization code with PKCE `S256` and client `tasks-web`; no client secret, no password grant in the app. Tokens live in memory only (none in `localStorage`, URLs or logs); the bearer header goes only to the API base URL; sign-out ends the Keycloak session. | Browser dev tools: Application tab shows no token in local storage; Network tab shows `Authorization` only on API calls; after sign-out, `/v1/me` needs a new sign-in. | W-06, W-08, W-10, W-11 |
| Security: production build | The nginx image sends the Content-Security-Policy and security headers and falls back to `index.html` for deep links; the container is non-root. | `curl -I` on the running image lists the headers; reloading a deep link still renders. Sign-in works only on origin 4200 or 5173. | W-29, W-31 |
| Error handling (RFC 9457) | One parser turns `application/problem+json` into a typed problem; 401 renews once then goes to Login, 403 and 404 show a calm message, 429 waits `Retry-After`, 412 opens a conflict dialog that keeps the user's draft. | Edit the same task in two browser tabs: the second save shows the conflict dialog with "Use the server version" and "Apply my changes". | W-24, W-25, W-26 |
| Accessibility | WCAG 2.2 AA key items: everything works with the keyboard alone, visible focus, a skip link, a `main` landmark, route changes move focus and set the title, every control has a label, contrast at least 4.5:1, icons have accessible names, works from 320 px width. | A keyboard-only walk (Tab, Shift+Tab, Enter, Esc) through sign-in, task list and create task; the browser's built-in accessibility or Lighthouse panel finds no red items; zoom to 200%. | W-13, W-28, W-30 |
| Tests | None required (client unit tests are excluded on purpose). Manual walk-through recorded in the README instead. | The README lists the screens you walked through and the backend you used. | see TDD "Out of scope" |
| Docker Compose clean up | The image builds, runs on container port 8080, and leaves no container, image or network behind after clean up. | `docker ps -a` and `docker images` show nothing of the project after `docker compose down -v --remove-orphans`. | W-31, W-32 |
| Observability basics | Offline state is shown in words (banner), failed requests show the problem `traceId`, and nothing secret is written to the console. | Stop the backend: the offline banner appears and writes are disabled; the console has no tokens. | W-27, W-25 |

## Mobile clients (Flutter and Kotlin)

`M-xx` in `capstones/mobile-flutter/TDD.md` and `capstones/mobile-kotlin/TDD.md`. The ids below are the same in both. Client unit tests are excluded on purpose; manual checks are marked `[manual]` in the TDD.

| Criterion | What good looks like | How to check | Ids |
|-----------|----------------------|--------------|-----|
| Contract fidelity | A typed client is generated from the platform `openapi.yaml` by one command and never edited; the app uses only operations of the contract; it behaves the same on the ASP.NET, Python and Go backends. | Run the generation command twice: no diff. Switch backends in Settings (presets and custom URL) and repeat the main flow. | M-02, M-15 |
| Security: sign-in and storage | Authorization code with PKCE `S256` in the system browser (Custom Tab) with client `tasks-mobile`; tokens only in Keystore-backed storage, never in logs or databases; one shared token refresh; requested scopes are only `openid profile email offline_access tasks:read tasks:write`; no client secret. | Read the log (`flutter logs` or `adb logcat`) while signing in: no token text. The auth code shows the scope list exactly once. | M-05, M-06, M-07, M-26 |
| Security: network | Cleartext HTTP only in debug builds and only to `10.0.2.2`, `localhost` and `127.0.0.1`; release builds allow none; keystore passwords are git-ignored. | Read the network security config; `git status` shows no `*.jks`, `*.keystore`, `key.properties` or `keystore.properties`. | M-03 (Kotlin M-24 for signing) |
| Error handling (RFC 9457) | Every problem `type` maps to one user message; 422 pointers show next to fields; a 412 opens a conflict sheet with "mine" and "theirs". | Edit a task on the phone and in another client: the sheet appears. Disconnect the backend: a clear message, no crash. | M-16, M-17 |
| Accessibility | TalkBack reads every control in order; touch targets at least 48 x 48 dp; layouts survive 200 percent font size; contrast at least 4.5:1; all text in resource files. | Turn on TalkBack and swipe through the main screens; set the system font to the largest size and check nothing is cut off. | M-22, M-23 (Kotlin M-23: strings in resource files) |
| Offline basics | Screens render from the local cache; writes wait in a durable outbox; the offline banner is announced to screen readers and offers "Sync now". | Airplane mode: create a task, see the pending count, turn the network on, watch it sync. | M-18, M-19, M-20 |
| Tests | None required (client unit tests are excluded on purpose). | The README lists the manual checks you ran. | see TDD |
| README and run guide | Explains the emulator alias `10.0.2.2` for the API, `adb reverse tcp:8180 tcp:8180` for Keycloak (the issuer must stay `localhost:8180`), the USB phone variant, and how to undo with `adb reverse --remove tcp:8180`. | A new reader reaches the sign-in screen using only the README. | M-25 |
| Docker Compose clean up | The platform and backend are stopped with `down -v --remove-orphans`; `adb reverse --remove-all` (or the single removals) undoes port mappings. | `adb reverse --list` is empty; Docker lists nothing of the project. | M-25 |
| Observability basics | Settings has a connection test that calls `/health`; logs hold no tokens; problem `traceId` is visible to support. | Settings > Test connection reports the result in words. | M-15, M-06 |

## Desktop clients (C and C++)

`D-xx` in `capstones/desktop-c/TDD.md` and `capstones/desktop-cpp/TDD.md`. **The numbers differ between the two**; both are given. Desktop apps cannot offer screen-reader support (Nuklear and Dear ImGui expose no accessibility tree); the TDDs say so honestly.

| Criterion | What good looks like | How to check | Ids (C / C++) |
|-----------|----------------------|--------------|---------------|
| Builds from clean | `cmake --preset <name>` and `cmake --build --preset <name>` succeed from a clean checkout with `VCPKG_ROOT` set; warnings on and none in `src/`. | Delete `build`, run both commands: exit code 0. | C D-01; C++ D-01 |
| Contract fidelity | Uses only operations of `openapi.yaml` and works unchanged against the Python, ASP.NET, Go and Rust backends; the platform files are not edited. | Run the same flow against two backends; change only the API base setting (`TASKS_API_BASE` in the C app). | C D-29, D-30; C++ see TDD |
| Security: sign-in and tokens | Authorization code with PKCE `S256` in the system browser with client `tasks-desktop` and a `127.0.0.1` loopback listener; tokens only in memory (wiped on free and sign-out); no client secret, no password grant; scopes `openid profile email tasks:read tasks:write`. | Search the app's log and files for the token text after sign-in: nothing. | C D-09 to D-13; C++ D-07, D-08, D-11 |
| Security: transport | TLS verification on, redirects off; base URLs must be `https`, or `http` only for localhost; response bodies are size-limited. | Read the transport code or run against `http://example.com` (refused). | C D-05; C++ D-05, D-21, D-22 |
| Memory safety | Every allocation is owned once and freed; at exit the allocation report says zero outstanding blocks (C) or RAII types own every resource (C++); sanitizer build is silent. | C: stderr ends with `allocations outstanding: 0`; `asan` preset runs without report from `src/`. C++: no `new` or `delete` in app code. | C D-04, D-23; C++ D-03, D-20 |
| Error handling (RFC 9457) | Problem details show a message plus type, status, detail and `traceId`; 422 pointers appear next to fields; a 412 shows "mine" and "theirs". | Edit a task twice from two places and see the conflict dialog. | C D-08, D-20; C++ D-16, D-18 |
| Responsiveness | No network call on the UI thread; closing the window cancels and joins workers. | The window keeps redrawing while a request is slow; closing it exits with code 0. | C D-06, D-23; C++ D-19, D-20 |
| Accessibility | Keyboard navigation; text at least 16 logical pixels (C) and scaling with the display; status shown in words, never by colour alone. | Tab through every screen; read the status text. | C D-28; C++ D-25 |
| Tests | None required for the clients. The C++ capstone includes Catch2 tests as a *Should* item: `ctest --preset <os>` passes. | C++: `ctest --preset <os>` exits 0 (optional). | C++ D-23 |
| Observability basics | One logging function that redacts tokens and authorisation codes (C); a rotating log file with method, path and status only (C++). | Open the log after a sign-in: no secret text. | C D-24; C++ D-26 |
| Packaging | `cmake --install` / `cpack` produce a ZIP with the executable, its runtime libraries and the Keycloak client file. | List the ZIP: expected files only. | C D-26; C++ D-24 |

## Reflection (all capstones)

Write 150 to 300 words in the README, answering:

1. What did you build, with which backend and which client?
2. Which requirement was hardest, and what finally worked?
3. Name one thing you would do differently, and one security decision you can now explain (for example "why tokens stay in memory").
4. Which row of this rubric is still "Partly" and what is your next step?
5. What would you check first if the app stopped working tomorrow?

Honest gaps are fine; unwritten ones are not.

## Requirement ids of the newer backend capstones

Use the criteria above with these ids: S-xx (backend-supabase), M-xx (backend-monolith), X-xx (backend-microservices) and A-xx (platform-authentik). The conformance target is the same 18 passed, 0 failed.
