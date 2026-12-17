---
track: capstone
level: 201
phase: 4
phase_name: conformance-and-clients
lesson: 05
title: "Conformance in two token modes and the client switch"
time: 90 min
prerequisites: [capstone-backend-supabase-04]
versions: { supabase_cli: "3.5.0", python: "3.10+", keycloak: "26.8.2 (platform capstone, optional)" }
verified: not yet run
source: capstones/backend-supabase/source/phase-4-conformance-and-clients/05-conformance-and-clients/
assets: []
---

# 05. Conformance in two token modes and the client switch

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

## What you will be able to do
By the end of this lesson you will be able to:
- **run** the platform's conformance script against this backend and **read** each of its 18 lines;
- **explain** how a second identity provider is added to the script without touching its 14 API checks;
- **switch** the function between Supabase Auth tokens and Keycloak (or Authentik) tokens;
- **point** the Angular, React, Flutter, C and C++ clients at this backend and **say** which setting, if any, changes.

## Recap
1. Which proxy setting makes `http://localhost:8000/v1/me` reach the function? <details><summary>Answer</summary>`uri prefix /functions/v1/api` with `reverse_proxy host.docker.internal:54321` in the Caddyfile.</details>
2. Which check order produces a 404 for a stranger and a 403 for a member without lead rights? <details><summary>Answer</summary>`needAccess`: no standing in the team is a 404, a member where a lead is needed is a 403.</details>
3. Why is `If-Match` quoted? <details><summary>Answer</summary>The ETag is the quoted version (`"3"`); the header carries it back exactly.</details>

## Why it matters
A contract is only a promise until somebody checks it. The platform's conformance script is the inspector who visits every backend with the same checklist: if all 18 boxes are ticked, any client written against the contract works. The clients, meanwhile, never learn which backend answers: they have one setting, the base URL. This chapter proves both halves: the checklist passes, and the clients stay unchanged.

## What you will build
- An unchanged copy of the platform's `scripts/conformance.py`.
- `scripts/conformance_supabase.py`: the same 14 API checks, but with the identity and infrastructure checks and the token step of Supabase Auth.
- `scripts/check_clients.py` and the `clients/` folder: the client settings that point at this backend.

Expected end state (expected output, not yet run): `python scripts/conformance_supabase.py` ends with `18 passed, 0 failed`; with Keycloak tokens, `POSTGRES_PORT=54322 python scripts/conformance.py` ends with `18 passed, 0 failed` too.

## Before you start
- Chapters 01 to 04 done and the stack and proxy running as at the end of chapter 04 (folder `tasksteams-supabase`), or unzip `packs/backend-supabase.zip` and open `backend-supabase/phase-4-conformance-and-clients/05-conformance-and-clients/code` (README, "Get the code"; then run the commands of README, "Run it", steps 3 to 8).
- Tools, checked in a terminal: Docker Desktop running (`docker compose version`); `supabase --version` prints `3.5.0`; `python --version` prints `Python 3.10` or newer (Windows: `py --version`); `curl.exe --version` (macOS and Linux: `curl --version`) prints `curl 8...`.
- For Step 4 (Keycloak mode) the platform capstone in your clone, folder `capstones/platform/source/phase-4-conformance/04-conformance-script/code`, and ports 8180 and 5432 free.
- The rate-limit budget is per minute: run the conformance script at most once a minute.
- Time: 90 minutes. The Keycloak part adds about 15 minutes for the first image download.
- Source pack (optional): every new file is shown in full in this lesson. The finished code, the exercise starter and the solution are in your clone under `capstones/backend-supabase/source/phase-4-conformance-and-clients/05-conformance-and-clients/`. Files unchanged from chapter 04 are not repeated.

## Steps
### Step 1. Copy the platform script, unchanged
**PowerShell (folder `tasksteams-supabase`; replace `C:\code101` if you cloned elsewhere)**
```powershell
Copy-Item C:\code101\capstones\platform\source\phase-4-conformance\04-conformance-script\code\scripts\conformance.py scripts\conformance.py
```
**bash (folder `tasksteams-supabase`; replace `~/code101` if you cloned elsewhere)**
```bash
cp ~/code101/capstones/platform/source/phase-4-conformance/04-conformance-script/code/scripts/conformance.py scripts/conformance.py
```
This lesson does not repeat the 330 lines: the script is explained in [platform chapter 04](../../../platform/tutorials/phase-4-conformance/04-conformance-script.md), and it must stay **byte for byte** the platform's file. Check it yourself: the hash of your copy and of the original must be the same.

**PowerShell**
```powershell
Get-FileHash scripts\conformance.py, C:\code101\capstones\platform\source\phase-4-conformance\04-conformance-script\code\scripts\conformance.py | Select-Object Hash
```
**bash**
```bash
shasum -a 256 scripts/conformance.py ~/code101/capstones/platform/source/phase-4-conformance/04-conformance-script/code/scripts/conformance.py
```
Expected: the two hashes are identical (if they differ only because of line endings, that is harmless for Python).

What matters here: the script has 18 checks in one fixed order. The first four are **identity and infrastructure** and are written for Keycloak: "keycloak discovery", "token for alice", "token for bob" and "postgres reachable" (port 5432). The next 14 are **API checks** and only talk to `BASE_URL` with a bearer token from the function `token_for(username)`.

### Step 2. The Supabase token mode
We must not edit the platform script (a change to the contract belongs to the platform). Instead we **import it** and replace what differs: the four checks and `token_for`.

**File: `scripts/conformance_supabase.py`**
```python
#!/usr/bin/env python3
"""Platform conformance with Supabase Auth as the token issuer. Standard library only.

  python scripts/conformance_supabase.py --identity-only   Auth keys and two tokens
  python scripts/conformance_supabase.py --infra-only      the above and Postgres on port 54322
  python scripts/conformance_supabase.py                   the above, then the 14 API checks against BASE_URL

The 14 API checks are the platform's own functions from scripts/conformance.py (an unchanged copy in this folder).
Only the four identity and infrastructure checks and the way a token is obtained are different.
Exit code 0 means all passed.

With tokens from Keycloak or Authentik (AUTH_MODE=oidc) use the platform script itself, pointed at the Supabase database:
  POSTGRES_PORT=54322 python scripts/conformance.py          (PowerShell: $env:POSTGRES_PORT = "54322")
"""
import argparse
import os
import sys

import supabase_env as env

env.load()
os.environ.setdefault("POSTGRES_PORT", "54322")  # the platform script reads its settings when it is imported

import conformance as base  # noqa: E402  (after the environment is ready)

API_URL = env.need("API_URL").rstrip("/")
PUBLISHABLE_KEY = env.need("PUBLISHABLE_KEY")
ISSUER = os.environ.get("TOKEN_ISSUER", f"{API_URL}/auth/v1")
PASSWORDS = {
    "alice": os.environ.get("SMOKE_ALICE_PASSWORD", "alice-local-fake"),
    "bob": os.environ.get("SMOKE_BOB_PASSWORD", "bob-local-fake"),
}


def token_for(username):
    """Password grant against Supabase Auth; the platform helpers call this function by name."""
    if username not in base.tokens:
        res = base.call(
            "POST",
            f"{API_URL}/auth/v1/token?grant_type=password",
            body={"email": f"{username}@tasksteams.test", "password": PASSWORDS[username]},
            headers={"apikey": PUBLISHABLE_KEY},
        )
        assert res.status == 200, f"token endpoint answered {res.status}: {res.text[:200]}"
        base.tokens[username] = res.json["access_token"]
    return base.tokens[username]


def check_keys():
    res = base.call("GET", f"{API_URL}/auth/v1/.well-known/jwks.json", headers={"apikey": PUBLISHABLE_KEY})
    base.expect(res, 200)
    keys = res.json.get("keys", [])
    algorithms = {key.get("alg") for key in keys}
    assert keys and algorithms <= {"ES256", "RS256"}, f"expected asymmetric public keys, got {sorted(map(str, algorithms))}: is auth.signing_keys_path set?"
    return f"{len(keys)} public key(s): {', '.join(sorted(algorithms))}"


def check_alice_token():
    claims = base.claims_of(token_for("alice"))
    assert claims["iss"] == ISSUER, f"iss is {claims['iss']}, expected {ISSUER}"
    audience = claims["aud"] if isinstance(claims["aud"], list) else [claims["aud"]]
    assert "authenticated" in audience, f"aud is {claims['aud']}"
    assert claims["sub"] == base.ALICE_ID, f"sub is {claims['sub']}"
    assert claims["role"] == "authenticated", f"postgres role claim is {claims['role']}"
    assert "admin" in claims["roles"], f"roles are {claims['roles']}"
    assert {"tasks:read", "tasks:write", "tasks:admin"} <= set(claims["scope"].split()), "scopes missing"
    return "iss, aud authenticated, sub, role admin, three scopes"


def check_bob_token():
    claims = base.claims_of(token_for("bob"))
    assert claims["roles"] == ["member"], f"roles are {claims['roles']}"
    return "role member only"


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--identity-only", action="store_true", help="only the Auth keys and the two tokens")
    parser.add_argument("--infra-only", action="store_true", help="skip the API checks (no API needed)")
    args = parser.parse_args()
    base.token_for = token_for  # the platform's api() helper looks token_for up by name when it is called
    checks = [
        ("supabase auth keys", check_keys),
        ("token for alice", check_alice_token),
        ("token for bob", check_bob_token),
    ]
    if not args.identity_only:
        checks.append(("postgres reachable", base.check_postgres))
    if not args.identity_only and not args.infra_only:
        checks += [
            ("health", base.check_health),
            ("me", base.check_me),
            ("create team", base.check_create_team),
            ("create project", base.check_create_project),
            ("create task with Idempotency-Key", base.check_create_task_idempotent),
            ("get task with ETag", base.check_get_task_etag),
            ("update with If-Match", base.check_update_if_match),
            ("stale If-Match gives 412", base.check_stale_if_match),
            ("cursor pagination", base.check_cursor_pagination),
            ("401 without token", base.check_no_token),
            ("403 for member on admin route", base.check_member_forbidden),
            ("problem details shape", base.check_problem_shape),
            ("audit log", base.check_audit_log),
            ("cleanup", base.check_cleanup),
        ]
    results = [base.run(name, check) for name, check in checks]
    print(f"{sum(results)} passed, {len(results) - sum(results)} failed")
    return 0 if all(results) else 1


if __name__ == "__main__":
    sys.exit(main())
```
How it works:
- `import conformance as base` loads the platform script as a module (both files sit in `scripts/`). Before that the wrapper sets `POSTGRES_PORT=54322`, because the platform script reads its settings the moment it is imported; the Supabase database is on 54322, not 5432.
- `token_for` replaces the platform's function of the same name: instead of Keycloak's password grant it calls Supabase Auth's (`/auth/v1/token?grant_type=password`, e-mail `alice@tasksteams.test`). The platform's helper `api()` looks `token_for` up in its own module **when it runs**, so the line `base.token_for = token_for` in `main()` is what swaps it.
- The three identity checks are Supabase's version of "discovery and two tokens": the public keys exist and are asymmetric; alice's token has the right `iss`, `aud` (`authenticated`, Supabase's fixed audience), `sub` (the seed id), the Postgres `role` claim, `roles` and all three scopes; bob's token has exactly `["member"]`.
- `postgres reachable` and the 14 API checks are the platform's functions, **unchanged**: `base.check_postgres`, `base.check_health` and the others named in the list of `checks`. `base.run` prints `PASS` or `FAIL` and the counts.
- `--identity-only` and `--infra-only` let you test the layers one at a time.

### Step 3. Predict, then run the checks
**Predict before you run.** With the stack from chapter 04 running, how many checks does `--identity-only` run, and how many does the full run? What would the first line say if you forgot `signing_keys_path`?

**Terminal (folder `tasksteams-supabase`)**
```bash
python scripts/conformance_supabase.py --identity-only
python scripts/conformance_supabase.py --infra-only
python scripts/conformance_supabase.py
```
(Windows: `py` instead of `python` if needed.) Expected output of the last command (derived from the code of the two scripts; ids and the first line's key count are what you will see):
```text
PASS  supabase auth keys (1 public key(s): ES256)
PASS  token for alice (iss, aud authenticated, sub, role admin, three scopes)
PASS  token for bob (role member only)
PASS  postgres reachable (127.0.0.1:54322 answers the Postgres protocol)
PASS  health (200, status ok, no token needed)
PASS  me (alice is admin, RateLimit headers present)
PASS  create team (201, Location and ETag set, team <a uuid>)
PASS  create project (201, project <a uuid>)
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
**Answers:** `--identity-only` runs 3 checks (`3 passed, 0 failed`), `--infra-only` 4, the full run 18. Without the signing key the first line would be `FAIL  supabase auth keys: expected asymmetric public keys, got []: is auth.signing_keys_path set?` and every API check that needs a token would fail with a 401.

What each of the 14 API checks proves about *this* backend:

| Check | What in this project makes it pass |
|-------|------------------------------------|
| `health` | public route, database `SELECT 1` |
| `me` | `ensure_user`, the three `RateLimit-*` headers from `rateLimit` |
| `create team` | `create_team` stored function, `Location` and `ETag` from `created()` |
| `create task with Idempotency-Key` | the stored answer replays; another body is a 422 |
| `get task with ETag`, `update with If-Match`, `stale If-Match gives 412` | the version trigger, `requireIfMatch`, `checkVersion` |
| `cursor pagination` | keyset cursor over `created_at` and `id` |
| `401 without token`, `403 for member on admin route` | `requireUser`, `need`, `requireAdmin` |
| `problem details shape` | `validate` pointers, `problemBody` |
| `audit log` | the audit trigger with `app.current_user_id` |
| `cleanup` | cascade delete, then 404 |

### Step 4. Switch to Keycloak tokens (mode `oidc`)
The clients of the other capstones sign in with Keycloak and send **its** tokens. The function can verify those too, with no change to the clients.

1. Start only Keycloak from the platform capstone (it needs nothing else). In a **second terminal**:

   **PowerShell**
   ```powershell
   cd C:\code101\capstones\platform\source\phase-4-conformance\04-conformance-script\code
   Copy-Item .env.example .env
   docker compose -p platform up -d --wait keycloak
   ```
   **bash**
   ```bash
   cd ~/code101/capstones/platform/source/phase-4-conformance/04-conformance-script/code
   cp .env.example .env
   docker compose -p platform up -d --wait keycloak
   ```
   `.env.example` holds the fake local settings (Keycloak admin `kcadmin`, port `8180`, database port `5432`); you change nothing. The first start pulls the Keycloak image and takes a few minutes; the command returns when the container is `Healthy` (typical wording: `Container platform-keycloak-1  Healthy`). Keycloak publishes `http://localhost:8180`; the realm `tasksteams` and its users alice, bob and carol are imported with the **same ids** as the seed. Check: open `http://localhost:8180/realms/tasksteams` in a browser: a small JSON document with `"realm":"tasksteams"` appears.
2. Back in `tasksteams-supabase`: `python scripts/use_mode.py oidc` copies `.env.oidc.example` to `supabase/functions/.env` (expected: `mode oidc: copied .env.oidc.example to .env; restart the stack (supabase stop, supabase start)`); then `supabase stop` and `supabase start` (the function environment is read at start). The proxy container keeps running.
3. Run the platform script itself against the Supabase database port:
   **bash**
   ```bash
   POSTGRES_PORT=54322 python scripts/conformance.py
   ```
   **PowerShell**
   ```powershell
   $env:POSTGRES_PORT = "54322"; python scripts/conformance.py
   ```
   (In PowerShell the variable stays set in that terminal: `Remove-Item Env:POSTGRES_PORT` removes it.)
Expected: the same 18 lines with the platform's own names for the first four (`keycloak discovery`, `token for alice`, `token for bob`, `postgres reachable`) and `18 passed, 0 failed` at the end. Differences you will notice: the token comes from Keycloak (`aud` is `tasks-api`, roles from `realm_access.roles`, scopes chosen by the smoke client), and the algorithm is `RS256`.

For **Authentik** (free choice; the settings of every backend are in [IDENTITY-PROVIDERS.md](../../../IDENTITY-PROVIDERS.md)): use the comment lines in `.env.oidc.example` (issuer `http://localhost:9000/application/o/tasks-teams/`, keys `http://host.docker.internal:9000/application/o/tasks-teams/jwks/`) and also set `TOKEN_AUDIENCE=tasks-clients`, because Authentik's audience is the provider's client id (the roles come from the lesson's `roles` scope mapping, which returns `realm_access.roles`). The identity checks of the platform script (`token_for`) are Keycloak specific, so against Authentik tokens you need your own token source; the [Authentik guide](../../../../tutorials/authentik/GUIDE.md) shows how to get a token.

Why can the function accept Keycloak tokens although Supabase has a "third-party auth" feature? That feature lets **Supabase's own services** (Data API, Storage, Realtime) trust another provider; for custom OIDC providers it needs an https issuer and exists only on hosted projects (the CLI has no option for it). Our function verifies the token itself, so it works locally. The cost: Keycloak tokens do **not** pass the Data API, which is acceptable because the Data API is read-only convenience here and the contract is the function.

### Step 5. The client switch
**File: `scripts/check_clients.py`**
```python
#!/usr/bin/env python3
"""Check that the client configuration files in clients/ point at this backend. Standard library only.

  python scripts/check_clients.py
  python scripts/check_clients.py --api https://<ref>.supabase.co/functions/v1/api --issuer http://localhost:8180/realms/tasksteams

Exit code 0 means every setting is as expected.
"""
import argparse
import sys
from pathlib import Path

CLIENTS = Path(__file__).resolve().parent.parent / "clients"


def rules(api, issuer):
    emulator = api.replace("localhost", "10.0.2.2")  # the Android emulator reaches the host as 10.0.2.2
    return [
        ("angular/environment.ts", f"apiBaseUrl: '{api}'"),
        ("angular/environment.ts", f"issuer: '{issuer}'"),
        ("react/.env.example", f"VITE_API_BASE_URL={api}"),
        ("react/.env.example", f"VITE_OIDC_AUTHORITY={issuer}"),
        ("flutter/dev.json", f'"API_BASE_URL": "{emulator}"'),
        ("flutter/dev.json", f'"OIDC_ISSUER": "{issuer}"'),
        ("flutter/usb.json", f'"API_BASE_URL": "{api}"'),
        ("flutter/usb.json", f'"OIDC_ISSUER": "{issuer}"'),
        ("desktop/set-env.sh", f'export TASKS_API_BASE="{api}"'),
        ("desktop/set-env.sh", f'export API_BASE_URL="{api}"'),
        ("desktop/set-env.ps1", f'$env:TASKS_API_BASE = "{api}"'),
        ("desktop/set-env.ps1", f'$env:API_BASE_URL = "{api}"'),
    ]


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--api", default="http://localhost:8000", help="the API base URL the clients must use")
    parser.add_argument("--issuer", default="http://localhost:8180/realms/tasksteams", help="the token issuer the clients sign in with")
    args = parser.parse_args()
    failed = 0
    for name, expected in rules(args.api.rstrip("/"), args.issuer):
        path = CLIENTS / name
        passed = path.is_file() and expected in path.read_text(encoding="utf-8")
        failed += 0 if passed else 1
        print(("OK   " if passed else "FAIL ") + f"{name} has {expected}")
    total = len(rules(args.api, args.issuer))
    print(f"{total - failed} passed, {failed} failed")
    return 1 if failed else 0


if __name__ == "__main__":
    sys.exit(main())
```
The script only checks that the preset files in `clients/` say what they should; it cannot see inside the client projects. The files are the **values to put into each client**. Create the folders first (folder `tasksteams-supabase`):

**PowerShell**
```powershell
New-Item -ItemType Directory -Force -Path clients\angular, clients\react, clients\flutter, clients\desktop | Out-Null
```
**bash**
```bash
mkdir -p clients/angular clients/react clients/flutter clients/desktop
```
Then create these six files, each with exactly the text shown:

**File: `clients/angular/environment.ts`**
```ts
// Excerpt of src/environments/environment.ts in the web-angular capstone.
// With the Supabase backend these two values stay exactly as they are (the proxy answers on port 8000, Keycloak signs the user in).
export const environment = {
  apiBaseUrl: 'http://localhost:8000',
  issuer: 'http://localhost:8180/realms/tasksteams',
  // clientId, scopes and the other settings stay as in the web-angular capstone.
};
```
**File: `clients/react/.env.example`**
```text
VITE_API_BASE_URL=http://localhost:8000
VITE_OIDC_AUTHORITY=http://localhost:8180/realms/tasksteams
VITE_OIDC_CLIENT_ID=tasks-web
```
**File: `clients/flutter/dev.json`** (emulator)
```json
{
  "API_BASE_URL": "http://10.0.2.2:8000",
  "OIDC_ISSUER": "http://localhost:8180/realms/tasksteams",
  "OIDC_CLIENT_ID": "tasks-mobile",
  "OIDC_REDIRECT_URI": "com.code101.tasks:/oauth2redirect",
  "OIDC_LOGOUT_URI": "com.code101.tasks:/logout"
}
```
**File: `clients/flutter/usb.json`** (a phone on USB with `adb reverse`)
```json
{
  "API_BASE_URL": "http://localhost:8000",
  "OIDC_ISSUER": "http://localhost:8180/realms/tasksteams",
  "OIDC_CLIENT_ID": "tasks-mobile",
  "OIDC_REDIRECT_URI": "com.code101.tasks:/oauth2redirect",
  "OIDC_LOGOUT_URI": "com.code101.tasks:/logout"
}
```
**File: `clients/desktop/set-env.ps1`**
```powershell
# Dot-source this file in the terminal where you start a desktop app:  . .\set-env.ps1
# C app (desktop-c): reads these three variables.
$env:TASKS_API_BASE = "http://localhost:8000"
$env:TASKS_OIDC_ISSUER = "http://localhost:8180/realms/tasksteams"
$env:TASKS_OIDC_CLIENT = "tasks-desktop"
# C++ app (desktop-cpp): reads other names.
$env:API_BASE_URL = "http://localhost:8000"
$env:OIDC_ISSUER = "http://localhost:8180/realms/tasksteams"
```
**File: `clients/desktop/set-env.sh`**
```bash
#!/usr/bin/env bash
# Source this file in the terminal where you start a desktop app:  source ./set-env.sh
# C app (desktop-c): reads these three variables.
export TASKS_API_BASE="http://localhost:8000"
export TASKS_OIDC_ISSUER="http://localhost:8180/realms/tasksteams"
export TASKS_OIDC_CLIENT="tasks-desktop"
# C++ app (desktop-cpp): reads other names.
export API_BASE_URL="http://localhost:8000"
export OIDC_ISSUER="http://localhost:8180/realms/tasksteams"
```
Run the check:
```bash
python scripts/check_clients.py
```
Expected output (derived from the code):
```text
OK   angular/environment.ts has apiBaseUrl: 'http://localhost:8000'
OK   angular/environment.ts has issuer: 'http://localhost:8180/realms/tasksteams'
OK   react/.env.example has VITE_API_BASE_URL=http://localhost:8000
OK   react/.env.example has VITE_OIDC_AUTHORITY=http://localhost:8180/realms/tasksteams
OK   flutter/dev.json has "API_BASE_URL": "http://10.0.2.2:8000"
OK   flutter/dev.json has "OIDC_ISSUER": "http://localhost:8180/realms/tasksteams"
OK   flutter/usb.json has "API_BASE_URL": "http://localhost:8000"
OK   flutter/usb.json has "OIDC_ISSUER": "http://localhost:8180/realms/tasksteams"
OK   desktop/set-env.sh has export TASKS_API_BASE="http://localhost:8000"
OK   desktop/set-env.sh has export API_BASE_URL="http://localhost:8000"
OK   desktop/set-env.ps1 has $env:TASKS_API_BASE = "http://localhost:8000"
OK   desktop/set-env.ps1 has $env:API_BASE_URL = "http://localhost:8000"
12 passed, 0 failed
```
The summary table is the honest answer to "what changes for each client?":

| Client | Setting | Value with this backend | Changed from the client's default? |
|--------|---------|-------------------------|-------------------------------------|
| Angular (4200) | `apiBaseUrl` in `src/environments/environment.ts` | `http://localhost:8000` | no |
| React (5173) | `VITE_API_BASE_URL` | `http://localhost:8000` | no |
| Flutter, emulator | `API_BASE_URL` in `config/dev.json` | `http://10.0.2.2:8000` (and `adb reverse tcp:8180 tcp:8180` for Keycloak) | no |
| Flutter, USB phone | `API_BASE_URL` in `config/usb.json` | `http://localhost:8000` (and `adb reverse tcp:8000 tcp:8000`) | no |
| C desktop | `TASKS_API_BASE` | `http://localhost:8000` | no |
| C++ desktop | `API_BASE_URL` | `http://localhost:8000` | no |

All clients keep their **Keycloak sign-in**, which means the function must run in mode `oidc` for them. In mode `supabase` the tokens come from Supabase Auth, which none of the existing clients can obtain (they use the authorization code flow with PKCE against Keycloak): use curl, the scripts, or a client of your own that signs in with `supabase-js` and sends the access token as a bearer token.

Browser reminders: open the web apps at `http://localhost:4200` or `http://localhost:5173`, **never** `127.0.0.1` (the CORS allow-list and the redirect addresses contain `localhost`); the proxy publishes `127.0.0.1:8000`, and a browser tries both addresses of `localhost`.

### Step 6. Try a browser preflight yourself
**PowerShell**
```powershell
curl.exe -s -i -X OPTIONS http://127.0.0.1:8000/v1/me -H "Origin: http://localhost:4200" -H "Access-Control-Request-Method: GET" -H "Access-Control-Request-Headers: authorization"
curl.exe -s -i -X OPTIONS http://127.0.0.1:8000/v1/me -H "Origin: http://evil.example" -H "Access-Control-Request-Method: GET"
```
**bash**
```bash
curl -s -i -X OPTIONS http://127.0.0.1:8000/v1/me -H "Origin: http://localhost:4200" -H "Access-Control-Request-Method: GET" -H "Access-Control-Request-Headers: authorization"
curl -s -i -X OPTIONS http://127.0.0.1:8000/v1/me -H "Origin: http://evil.example" -H "Access-Control-Request-Method: GET"
```
Expected (derived from the Caddyfile and `cors`): the first answers `204` with `Access-Control-Allow-Origin: http://localhost:4200`, `Access-Control-Allow-Methods: GET, POST, PUT, PATCH, DELETE` and the allowed headers. The second is passed on to the gateway: either the function answers `403` as problem details (`This origin is not allowed.`), or the local gateway answers the preflight itself with a success status; in both cases there is **no** `Access-Control-Allow-Origin` header (the proxy removes the gateway's `*`), so a browser blocks the call. Which of the two you see depends on the gateway; hosted, the function answers.

## Run it
The full commands are in Steps 3 to 5. A compact run for a clean machine, in the project folder (mode `supabase`; Windows: `py` instead of `python` if needed):
```bash
python scripts/make_signing_key.py
python scripts/use_mode.py supabase
supabase start
python scripts/create_fixture_users.py
docker compose -p tasksteams-supabase up -d --wait
python scripts/conformance_supabase.py
python scripts/check_clients.py
```
Expected (typical for the first four lines, derived for the rest): `wrote supabase/signing_keys.json with 1 ES256 key (git-ignored, never commit it)`, `mode supabase: copied .env.supabase.example to .env; restart the stack (supabase stop, supabase start)`, `fixture users ready: 3`, then `18 passed, 0 failed` and `12 passed, 0 failed`. Clean up when you are done:
```bash
docker compose -p tasksteams-supabase down -v --remove-orphans
supabase stop --no-backup
```
If you started Keycloak, in the platform folder of Step 4 (the second terminal): `docker compose -p platform down -v --remove-orphans`. Expected: the containers are `Removed`.

## How it works
1. **Black-box.** The script knows only HTTP. It cannot tell a Python, a Go or a Supabase backend apart; that is the point of a contract.
2. **A second provider without touching the checks.** The platform script is a module: its checks are plain functions and `api()` finds `token_for` by name. The wrapper replaces the token source and the four identity checks and reuses the rest. This chapter's wrapper does it for Supabase Auth.
3. **Two modes, one function.** The function reads `AUTH_MODE` at start. It never asks which client is calling.
4. **Misconception:** "the clients must be changed to use Supabase". They talk to `http://localhost:8000`; the proxy and the function make Supabase look like any other backend.
5. **Misconception:** "Supabase Auth replaces Keycloak for the sign-in screens". It cannot be the PKCE provider of those clients; for them it is the token **verifier's** other option, not their sign-in server.

## Try it
**Rung 1, guided.** The CORS rule of the API as two small functions. Create a folder `try05` next to `tasksteams-supabase`, save the file below in it as `cors_rule.py` (or copy `exercise/starter/cors_rule.py` from your clone), and fill the four TODOs. Run it inside `try05` with `python cors_rule.py` (Windows: `py cors_rule.py`).

**File: `exercise/starter/cors_rule.py`**
```python
"""Exercise 05: the CORS rule of the API as two small functions."""

ALLOWED = ["http://localhost:4200", "http://localhost:5173"]


def cors_headers(origin):
    """The CORS response headers for a request that carries this Origin header (None when it carries none)."""
    # TODO 1: no Origin header (a phone app, a desktop app, curl): return an empty dict
    # TODO 2: an origin that is not in ALLOWED: return an empty dict (the browser then blocks the answer)
    # TODO 3: an allowed origin: return {"Access-Control-Allow-Origin": origin, "Vary": "Origin"} (never "*")
    return None


def preflight_status(origin):
    """The status of an OPTIONS preflight request."""
    # TODO 4: 204 for an allowed origin, 403 for anything else
    return None


if __name__ == "__main__":
    for origin in (None, "http://localhost:4200", "http://localhost:5173", "http://evil.example", "http://localhost:4200.evil.example"):
        print(origin, cors_headers(origin), preflight_status(origin))
```
Goal: five lines; the two allowed origins get the two headers and `204`; the others (including the look-alike `http://localhost:4200.evil.example`) get `{}` and `403`.

**Rung 2, change.** Add `http://localhost:3000` to the allow-list **in the code of the real system**: which three files would you touch (`.env.supabase.example`, `Caddyfile` twice)? Write the list and the reason for each.

**Rung 3, stretch (optional).** The proxy and the function both implement the allow-list. Design a way to keep them in step from one setting. What does your design add to the Compose file? No single answer.

<details><summary>Solution (rung 1)</summary>

**File: `exercise/solution/cors_rule.py`**
```python
"""Exercise 05: the CORS rule of the API as two small functions."""

ALLOWED = ["http://localhost:4200", "http://localhost:5173"]


def cors_headers(origin):
    """The CORS response headers for a request that carries this Origin header (None when it carries none)."""
    if origin is None or origin not in ALLOWED:
        return {}
    return {"Access-Control-Allow-Origin": origin, "Vary": "Origin"}


def preflight_status(origin):
    """The status of an OPTIONS preflight request."""
    return 204 if origin in ALLOWED else 403


if __name__ == "__main__":
    for origin in (None, "http://localhost:4200", "http://localhost:5173", "http://evil.example", "http://localhost:4200.evil.example"):
        print(origin, cors_headers(origin), preflight_status(origin))
```
Expected output:
```text
None {} 403
http://localhost:4200 {'Access-Control-Allow-Origin': 'http://localhost:4200', 'Vary': 'Origin'} 204
http://localhost:5173 {'Access-Control-Allow-Origin': 'http://localhost:5173', 'Vary': 'Origin'} 204
http://evil.example {} 403
http://localhost:4200.evil.example {} 403
```
The rule is an **exact** match against the list, never a prefix or a wildcard: the look-alike host fails because `in ALLOWED` compares whole strings. Apps without an `Origin` header (phones, desktop, curl) are not browsers, so CORS does not apply to them.
</details>

## Check yourself
1. Which four checks of the platform script are replaced for Supabase Auth, and which 14 are reused? <details><summary>Answer</summary>The identity and infrastructure checks (discovery, two tokens, Postgres) are replaced or re-pointed; the 14 API checks are the platform's functions, unchanged.</details>
2. Why must `POSTGRES_PORT` be 54322? <details><summary>Answer</summary>The Supabase database listens on 54322; the platform script's default is the platform Postgres on 5432.</details>
3. Which client setting changes when you move from the Python backend to this one? <details><summary>Answer</summary>None: the base URL stays `http://localhost:8000`.</details>
4. **Predict:** you run `conformance_supabase.py` twice within a minute. Can the second run hit a limit? <details><summary>Answer</summary>One run makes roughly 40 authenticated requests, the budget is 100 per minute per user, so two quick runs may reach 429 for alice. Wait a minute (the window resets) or raise `RATE_LIMIT_PER_MINUTE` locally.</details>
5. **Find the bug:** a web client shows a CORS error at `http://127.0.0.1:5173`. Why? <details><summary>Answer</summary>The origin `http://127.0.0.1:5173` is not in the allow-list (`http://localhost:5173` is); open the app at `localhost`.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| `FAIL  supabase auth keys: expected asymmetric public keys, got []` (message from the script) | no signing key: Auth signs with the legacy secret | `python scripts/make_signing_key.py`, `supabase stop`, `supabase start` |
| every API check fails with `expected HTTP 200, got 401` | the function mode and the token issuer differ | `use_mode.py supabase` with the script for Supabase tokens; `use_mode.py oidc` with the platform script |
| `token endpoint answered 400` from the platform script | Keycloak is not running or not ready | `docker compose -p platform up -d --wait keycloak` and wait |
| `ConnectionRefusedError` in `postgres reachable` (typical) | the script tried port 5432 | set `POSTGRES_PORT=54322` |
| `FAIL ... HTTP 429` (typical text) | too many runs within a minute | wait a minute |
| `FAIL  create team: ... 422` mentioning `Idempotency-Key` | a previous run left a key with a different body (keys live 24 hours; the script uses random keys, so this means a clock or reset problem) | `supabase db reset` and create the users again |
| `502` from port 8000 | the stack is stopped | `supabase start` |
| in the browser: `Access to fetch ... blocked by CORS policy` | the page is not at `http://localhost:4200` or `:5173` | use those exact origins |

## Best practice
Test a contract from the outside with the same black-box checks for every implementation, and add a new identity provider by wrapping the checks, never by editing them. Source: OpenAPI Initiative, "OpenAPI Specification 3.1.1" https://spec.openapis.org/oas/v3.1.1.html and Supabase, "Securing Edge Functions" https://supabase.com/docs/guides/functions/auth

## Going further
- Platform chapter [04 the conformance script](../../../platform/tutorials/phase-4-conformance/04-conformance-script.md) and the [Authentik guide](../../../../tutorials/authentik/GUIDE.md) for the Authentik side.
- The client capstones: [web-angular](../../../web-angular/README.md), [web-react](../../../web-react/README.md), [mobile-flutter](../../../mobile-flutter/README.md), [desktop-c](../../../desktop-c/README.md), [desktop-cpp](../../../desktop-cpp/README.md).
- Chapter 06 hardens this stack and ships it to a hosted Supabase project.

## Summary
- You ran 18 conformance checks against this backend with Supabase Auth tokens and with Keycloak tokens.
- You added a token source to the platform script without editing its 14 API checks.
- You pointed every client capstone at port 8000 and listed the (empty) set of changes.
- You tested a CORS preflight by hand and wrote the rule as code.

## Next lesson
06. Production hardening: secrets, hosting on Supabase, limits, backups and a pre-deployment check.
