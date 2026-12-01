---
track: capstone
level: 201
phase: 3
phase_name: backend-switch
lesson: 03
title: "Backend switch and conformance"
time: 75 min
prerequisites: [capstone-platform-authentik-02, one-backend-capstone]
versions: { authentik: "2026.8.7", python: "3.10+", docker: "Docker Engine or Desktop with Compose v2" }
verified: not yet run
source: capstones/platform-authentik/source/phase-3-backend-switch/03-backend-switch/
assets: []
---

# 03. Backend switch and conformance

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

## What you will be able to do
By the end of this lesson you will be able to:
- switch any of the four backends (Python, ASP.NET, Go, Rust) from Keycloak to Authentik by changing environment variables only, and name the three values that change;
- decode an access token without verifying it, and compare it claim by claim with what the backends expect;
- run the platform's own conformance checks against Authentik with `18 passed, 0 failed` as the target;
- say what to do when `sub` or `aud` does not look as designed (the fallback of risk R-1).

## Recap
1. Which scope does the claims mapping hang on, and why that one? <details><summary>Answer</summary>`openid`. Authentik has no default scopes, only requested ones, and every OpenID Connect client sends `openid`.</details>
2. Why is the issuer `http://localhost:9000/application/o/tasks-teams/` and not `http://127.0.0.1:9000/...`? <details><summary>Answer</summary>Authentik builds the issuer from the host of the request. The apps and the scripts use `localhost`, so the token says `localhost`.</details>
3. What does `state: created` do for the three users? <details><summary>Answer</summary>They are created once and never overwritten, so a password you change survives every re-apply of the blueprint.</details>

## Why it matters
Think of a bank that changes its stamp: the shops that accept its cheques only need to learn three things, which stamp to expect, which signature book to compare it with, and for which shop the cheque was written. The backends are those shops. They do not care how people sign in; they check the token. If Authentik issues tokens with the same claims in the same shape, the backends change **settings, not code**, and the platform's conformance script is the proof.

## What you will build
Three small configuration files (one per backend family), a token inspector `inspect_token.py`, and the conformance runner `conformance_authentik.py`, which imports the platform's own `conformance.py` unchanged and replaces only the four identity checks and the way a token is obtained. The exit check: `python scripts/conformance_authentik.py` prints `18 passed, 0 failed` while your backend runs on port 8000.

## Before you start
- Chapter 02 done: the stack runs and `python scripts/check_discovery.py` prints `5 passed, 0 failed`. Or unzip `platform-authentik-phase-3-backend-switch.zip`; its `code` folder is the whole stack at the end of this chapter.
- Python 3.10+ (standard library only). For the **full** run (18 checks) you also need: the platform's Postgres running on 5432 (`docker compose -p platform up -d --wait` in the platform capstone's final `code` folder; Keycloak may run along, it is not used) and **one** backend capstone running on 8000 with the platform's database. Without a backend you can still do everything up to Step 6 and run `--identity-only`.
- Ports: Authentik 9000, backend 8000, Postgres 5432, Keycloak 8180 (optional). Nothing new.
- Time: about **75 minutes**.
- Source pack (optional): every file except the copied platform script is shown in full in this lesson, so you can follow without the pack. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `capstones/platform-authentik/source/phase-3-backend-switch/03-backend-switch/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`). The packaged zip is `platform-authentik-phase-3-backend-switch.zip` in the repository folder `packs/`.
- Reference: the backend capstones each have an Authentik appendix; this chapter replaces the guesswork in them with checked values. Gaps are listed in [CONTRACT-NOTES.md](../../CONTRACT-NOTES.md).

## Steps

### Step 1. What a backend checks, and what changes
Every backend validates a bearer token with the same rules (platform TDD section 7): RS256 only, signature from the key list, exact issuer, audience, expiry, then scope and role.

| Check | Keycloak value | Authentik value | Setting that carries it |
|-------|----------------|-----------------|-------------------------|
| Issuer `iss` | `http://localhost:8180/realms/tasksteams` | `http://localhost:9000/application/o/tasks-teams/` | issuer |
| Key list (JWKS) | `.../protocol/openid-connect/certs` | `http://127.0.0.1:9000/application/o/tasks-teams/jwks/` | JWKS URL (or metadata address) |
| Audience `aud` | `tasks-api` | `tasks-api` (a list with the client id; the mapping of chapter 02) | audience: **unchanged** |
| Roles | `realm_access.roles` | `realm_access.roles` (the mapping) | none: **unchanged** |
| Subject `sub` | Keycloak user id | the same id (`tasks_user_id`) | none: **unchanged** |

So three settings change (issuer, key address, and for ASP.NET the metadata address) and the audience setting keeps its value. The key address uses `127.0.0.1`: the keys are public and do not depend on the host name. The issuer must be written exactly as it appears in the token: `localhost` and the last slash.

### Step 2. The settings of each backend
The names come from the backend TDDs. Pick the file of **one** backend and copy its lines over the Keycloak lines in that backend's own configuration (never into this lab's `.env`).

| Backend | Where the settings live | Names |
|---------|-------------------------|-------|
| Python (FastAPI) and Rust (Axum) | the backend's `.env` (Python) or its environment (Rust) | `TOKEN_ISSUER`, `TOKEN_AUDIENCE`, `JWKS_URL` |
| Go | the backend's `.env` or environment | `KEYCLOAK_ISSUER`, `KEYCLOAK_AUDIENCE`, `KEYCLOAK_JWKS_URL` (the names still say Keycloak) |
| ASP.NET (FastEndpoints) | environment variables, or the same keys in `appsettings` | `Auth__Issuer`, `Auth__MetadataAddress`, `Auth__Audience`, `Auth__RequireHttpsMetadata` |

**File: `backends/python-rust.env.example`**
```text
# Python and Rust backends: copy these three lines over the Keycloak values in the backend's own .env.
# Only identity values change; the code does not.
# The issuer is written with "localhost" and the last slash, exactly as it appears in the token.
TOKEN_ISSUER=http://localhost:9000/application/o/tasks-teams/
TOKEN_AUDIENCE=tasks-api
JWKS_URL=http://127.0.0.1:9000/application/o/tasks-teams/jwks/
# Backend in a container: keep the issuer, change only the key address (the keys are public, so the host name does not matter):
# JWKS_URL=http://host.docker.internal:9000/application/o/tasks-teams/jwks/
```
**File: `backends/go.env.example`**
```text
# Go backend: the variables still say KEYCLOAK, but they only name the issuer, the audience and the key address.
# The issuer is written with "localhost" and the last slash, exactly as it appears in the token.
KEYCLOAK_ISSUER=http://localhost:9000/application/o/tasks-teams/
KEYCLOAK_AUDIENCE=tasks-api
KEYCLOAK_JWKS_URL=http://127.0.0.1:9000/application/o/tasks-teams/jwks/
# Backend in a container: keep the issuer, change only the key address:
# KEYCLOAK_JWKS_URL=http://host.docker.internal:9000/application/o/tasks-teams/jwks/
```
**File: `backends/dotnet.env.example`**
```text
# ASP.NET backend: environment variables (double underscore = nested section), or the same keys in appsettings.
# The issuer is written with "localhost" and the last slash, exactly as it appears in the token.
Auth__Issuer=http://localhost:9000/application/o/tasks-teams/
Auth__MetadataAddress=http://127.0.0.1:9000/application/o/tasks-teams/.well-known/openid-configuration
Auth__Audience=tasks-api
Auth__RequireHttpsMetadata=false
# Backend in a container: keep the issuer, change only the metadata address:
# Auth__MetadataAddress=http://host.docker.internal:9000/application/o/tasks-teams/.well-known/openid-configuration
```
Notes:
- The lines beginning with `#` are comments; the three or four live lines are the whole change.
- **Backend in a container (A-16).** Inside a container `127.0.0.1` is the container itself, so it cannot reach Authentik on your computer. Docker Desktop (Windows and macOS) provides the name `host.docker.internal` for the host; on Linux add `extra_hosts: ["host.docker.internal:host-gateway"]` to the backend's Compose service. Only the **key address** changes; the issuer stays `localhost`, because that is what the token says.
- ASP.NET reads the key list from the address inside the discovery document. Because it fetches that document from `127.0.0.1`, Authentik answers with `127.0.0.1` addresses inside it, which is fine for fetching keys; the issuer check still uses `Auth__Issuer`.
- `Auth__RequireHttpsMetadata=false` allows the plain-HTTP metadata address of the lab. Production uses HTTPS and removes it (chapter 06).
- Restart the backend after changing its settings. Keycloak stays untouched: you can switch back by restoring the old three lines.

### Step 3. Create `scripts/inspect_token.py`
Before you point a backend at the tokens, look at one. The script can fetch a token for alice or bob with the smoke grant (client_credentials with the app password that the blueprint created from `SMOKE_ALICE_APP_PASSWORD` and `SMOKE_BOB_APP_PASSWORD` in your `.env`), or read a token you give it. It decodes the middle part of the JWT, which is only base64url text, **not** encryption. It does not verify the signature: only a backend that checks the signature may trust a token.

**File: `scripts/inspect_token.py`**
```python
#!/usr/bin/env python3
"""Show what is inside an Authentik access token and compare it with what the backends expect.
Standard library only.

  python scripts/inspect_token.py --user alice        get a token with the smoke grant, then inspect it
  python scripts/inspect_token.py --token <jwt>       inspect a token you already have
  python scripts/inspect_token.py --token-file t.txt  the same, read from a file

The token is decoded, NOT verified. Never make a decision from a token you did not verify:
the backends verify the signature, this script only reads.
Exit code 1 when a parity check fails.
"""
import argparse
import base64
import json
import os
import re
import sys
import urllib.error
import urllib.parse
import urllib.request
from pathlib import Path

UUID_PATTERN = re.compile(r"^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$")


def load_env_file():
    """Read KEY=VALUE lines of ../.env into os.environ; real environment variables win."""
    env_file = Path(__file__).resolve().parent.parent / ".env"
    if env_file.is_file():
        for line in env_file.read_text(encoding="utf-8").splitlines():
            line = line.strip()
            if line and not line.startswith("#") and "=" in line:
                key, _, value = line.partition("=")
                os.environ.setdefault(key.strip(), value.strip())


def request_json(url, form=None):
    data = urllib.parse.urlencode(form).encode() if form is not None else None
    request = urllib.request.Request(url, data=data, headers={"Accept": "application/json"})
    try:
        with urllib.request.urlopen(request, timeout=15) as response:
            return response.status, json.load(response)
    except urllib.error.HTTPError as err:  # the server answered with an error status
        text = err.read().decode("utf-8", errors="replace")
        try:
            return err.code, json.loads(text)
        except ValueError:
            return err.code, {"raw": text[:300]}


def decode_part(token, index):
    part = token.split(".")[index]
    return json.loads(base64.urlsafe_b64decode(part + "=" * (-len(part) % 4)))


def get_token(base_url, client_id, user):
    password = os.environ.get(f"SMOKE_{user.upper()}_APP_PASSWORD", "")
    if not password:
        sys.exit(f"no SMOKE_{user.upper()}_APP_PASSWORD in .env: run scripts/make_env.py and restart the stack")
    status, body = request_json(f"{base_url}/application/o/token/", {
        "grant_type": "client_credentials",
        "client_id": client_id,
        "username": user,
        "password": password,
        "scope": "openid profile email tasks:read tasks:write tasks:admin",
    })
    if status != 200:
        sys.exit(f"token endpoint answered {status}: {json.dumps(body)[:300]}")
    return body["access_token"]


def parity_checks(claims, header, issuer, jwks):
    audience = claims.get("aud") if isinstance(claims.get("aud"), list) else [claims.get("aud")]
    access = claims.get("realm_access")
    roles = access.get("roles", []) if isinstance(access, dict) else []
    kids = {key.get("kid") for key in jwks}
    return [
        ("iss equals the issuer of the discovery document", claims.get("iss") == issuer, claims.get("iss")),
        ("aud contains tasks-api", "tasks-api" in audience, claims.get("aud")),
        ("sub is a UUID", bool(UUID_PATTERN.match(str(claims.get("sub", "")))), claims.get("sub")),
        ("scope has tasks:read and tasks:write", {"tasks:read", "tasks:write"} <= set(str(claims.get("scope", "")).split()),
         claims.get("scope")),
        ("realm_access.roles holds admin or member", bool(roles) and set(roles) <= {"admin", "member"}, roles),
        ("roles equals realm_access.roles", claims.get("roles") == roles, claims.get("roles")),
        ("preferred_username is present", bool(claims.get("preferred_username")), claims.get("preferred_username")),
        ("email is present", bool(claims.get("email")), claims.get("email")),
        ("exp minus iat is 300 seconds, give or take one", 299 <= claims.get("exp", 0) - claims.get("iat", 0) <= 301,
         claims.get("exp", 0) - claims.get("iat", 0)),
        ("header alg is RS256", header.get("alg") == "RS256", header.get("alg")),
        ("header kid is in the JWKS", header.get("kid") in kids, header.get("kid")),
    ]


def main():
    load_env_file()
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    source = parser.add_mutually_exclusive_group(required=True)
    source.add_argument("--user", choices=["alice", "bob"], help="get a token for this fixture user")
    source.add_argument("--token", help="a JWT to inspect")
    source.add_argument("--token-file", help="a file that holds a JWT")
    args = parser.parse_args()

    base_url = os.environ.get("AUTHENTIK_URL", "http://localhost:9000").rstrip("/")
    slug = os.environ.get("AUTHENTIK_SLUG", "tasks-teams")
    client_id = os.environ.get("AUTHENTIK_CLIENT_ID", "tasks-clients")
    status, doc = request_json(f"{base_url}/application/o/{slug}/.well-known/openid-configuration")
    if status != 200:
        sys.exit(f"discovery answered {status}: is the stack up and the blueprint applied?")
    status, key_set = request_json(doc["jwks_uri"])
    jwks = key_set.get("keys", []) if status == 200 else []
    print(f"issuer   {doc['issuer']}")
    print(f"jwks_uri {doc['jwks_uri']}")

    if args.user:
        token = get_token(base_url, client_id, args.user)
    elif args.token:
        token = args.token.strip()
    else:
        token = Path(args.token_file).read_text(encoding="utf-8").strip()
    header, claims = decode_part(token, 0), decode_part(token, 1)
    print(f"header   {json.dumps(header, sort_keys=True)}")
    print("claims")
    for name in sorted(claims):
        print(f"  {name:<20} {json.dumps(claims[name])}")

    failed = 0
    for label, ok, value in parity_checks(claims, header, doc["issuer"], jwks):
        print(f"{'OK  ' if ok else 'FAIL'} {label}: {json.dumps(value)}")
        failed += 0 if ok else 1
    print("all parity checks passed" if failed == 0 else f"{failed} parity check(s) FAILED")
    return 0 if failed == 0 else 1


if __name__ == "__main__":
    sys.exit(main())
```
How it works:

| Part | Meaning |
|------|---------|
| `load_env_file()` | Reads your lab `.env` so the app passwords are found without exporting variables; a variable already set in your shell wins |
| `request_json()` | One helper for GET and POST. An HTTP error status is returned, not raised, so the script can print the server's answer |
| `decode_part()` | Takes part 0 (header) or 1 (payload) of `header.payload.signature`, adds the missing `=` padding that JWTs leave out, decodes base64url and parses JSON |
| `get_token()` | `POST /application/o/token/` with `grant_type=client_credentials`, the client id, the user name and the **app password** as `password`. Scopes must be requested in the call. This is the documented machine-to-machine path of Authentik (the docs say a `password` grant is treated the same) |
| `parity_checks()` | One line per claim that the backends read: `iss`, `aud` (string or list), `sub`, `scope`, `realm_access.roles`, `roles`, `preferred_username`, `email`, lifetime, header `alg` and `kid` (the `kid` must be in the key list) |
| exit code | 1 when any check fails, so you can use it in scripts |

**The request, by hand.** `get_token()` sends exactly the documented "request with username and app password" of the machine-to-machine page, read in `token/client_credentials.py` at the tag 2026.8.7: a form `POST` to `/application/o/token/` with `grant_type=client_credentials`, `client_id`, `username`, `password` (the app password) and `scope`. No client secret is sent: for a **public** provider the secret is only checked for the authorization code, refresh, device and token exchange grants (`token/base.py`). What the provider needs: `client_credentials` in `grant_types` (the blueprint adds it while `TASKS_SMOKE_ENABLED` is non-empty), a token of intent `app_password` whose key is the password, and an active user who may use the application (the group bindings). `scope` matters: only requested scopes that exist on the provider are kept (the rest are dropped without an error), and the claims of the `openid` mapping (`roles`, `realm_access`, `sub`, `aud`) appear only when `openid` is requested.

Windows PowerShell (folder `platform-authentik-lab`):
```powershell
$alice = ((Get-Content .env | Where-Object { $_ -like 'SMOKE_ALICE_APP_PASSWORD=*' }) -split '=', 2)[1]
$resp = Invoke-RestMethod -Method Post -Uri http://localhost:9000/application/o/token/ -Body @{
    grant_type = "client_credentials"; client_id = "tasks-clients"; username = "alice"
    password = $alice; scope = "openid profile email tasks:read tasks:write tasks:admin" }
$resp.token_type; $resp.expires_in
```
macOS and Linux:
```bash
ALICE="$(grep '^SMOKE_ALICE_APP_PASSWORD=' .env | cut -d= -f2)"
curl -s -X POST http://localhost:9000/application/o/token/ \
  -d grant_type=client_credentials -d client_id=tasks-clients -d username=alice \
  --data-urlencode "password=$ALICE" \
  --data-urlencode "scope=openid profile email tasks:read tasks:write tasks:admin"
```
Expected (derived from the code, not run): `Bearer` and `300`; the JSON also holds `access_token`, `id_token` and `scope`, and **no** `refresh_token` (the client credentials answer never has one). The token is a working credential: do not paste it into chats. The same endpoint accepts the documented alternative `client_secret=<base64 of username:app password>` instead of the two fields `username` and `password`; this lesson uses the first form. Claims of the token: `sub` is the `tasks_user_id` of the user (mapping override), `preferred_username` is `alice` (managed `profile` scope), `aud` is `["tasks-clients", "tasks-api"]`, `roles` and `realm_access.roles` are `["admin"]`.

### Step 4. Predict, run, read
**Predict** for alice: the `aud` (string or list, which values?), the `sub`, the `roles`, and the difference `exp - iat`. Then run:

**Commands. Folder: `platform-authentik-lab`**
```text
python scripts/inspect_token.py --user alice
```
(On macOS and Linux use `python3`.) Expected output (derived from the mapping and the script; the key id, the claim list in the middle and the order of the scopes differ):
```text
issuer   http://localhost:9000/application/o/tasks-teams/
jwks_uri http://localhost:9000/application/o/tasks-teams/jwks/
header   {"alg": "RS256", "kid": "<a key id>", "typ": "JWT"}
claims
  ... one line per claim, sorted by name ...
OK   iss equals the issuer of the discovery document: "http://localhost:9000/application/o/tasks-teams/"
OK   aud contains tasks-api: ["tasks-clients", "tasks-api"]
OK   sub is a UUID: "a11ce000-0000-4000-8000-000000000001"
OK   scope has tasks:read and tasks:write: "openid profile email tasks:read tasks:write tasks:admin"
OK   realm_access.roles holds admin or member: ["admin"]
OK   roles equals realm_access.roles: ["admin"]
OK   preferred_username is present: "alice"
OK   email is present: "alice@tasksteams.test"
OK   exp minus iat is 300 seconds, give or take one: 300
OK   header alg is RS256: "RS256"
OK   header kid is in the JWKS: "<a key id>"
all parity checks passed
```
Run it again with `--user bob`: the roles line shows `["member"]`, and `sub` is `b0b00000-0000-4000-8000-000000000002`. Notice that bob's token **has** the scope `tasks:admin`: the smoke script asks for all three, as the Keycloak smoke client does. That is why "bob may not read the audit log" must be decided by his **role**, not only by the scope (check `403 for member on admin route`).

**If a line says FAIL (R-1).** The overrides of `sub` and `aud` rely on how Authentik merges scope-mapping claims over its own: in `IDToken.to_dict()` the claims of the mappings are copied over the standard fields, and the access token is built from that dictionary (`id_token.py` at the tag 2026.8.7, read by the authors; the documentation promises only that mapping claims reach the tokens, not that they may replace `sub` or `aud`; not run). Two conditions must hold: the provider has `include_claims_in_id_token: true` (the blueprint sets it) and the requested scopes contain `openid` (the mapping hangs on it). `azp` is the exception: `to_access_token()` sets `azp` to the client id **after** the merge, so the mapping's `azp` only appears in the ID token; both values are `tasks-clients`, so nothing is lost. The documented way to choose `sub` is the provider's `sub_mode` (hashed user id, user id, user UUID, user name, e-mail, UPN), none of which can produce the Keycloak ids. What to do on a FAIL:

| Symptom | Meaning | Fallback |
|---------|---------|----------|
| `FAIL aud contains tasks-api`, `aud` is `"tasks-clients"` | the override of `aud` was ignored | set the backend audience to `tasks-clients` (`TOKEN_AUDIENCE`, `KEYCLOAK_AUDIENCE`, `Auth__Audience`); the conformance check `token for alice` then still fails on `aud`, because the platform script is not edited |
| `sub` is a UUID but not `a11ce000-...` | the override of `sub` was ignored | the backend creates new `users` rows for the Authentik ids; seed memberships do not belong to them; conformance check `token for alice` fails on `sub`. Report it |
| `FAIL realm_access.roles ... []` | the user is in no matching group, or the mapping did not run | check the group membership of the user and that the mapping `Tasks claims (scope openid)` is on the provider |
| token endpoint answered 400 or 403 | `invalid_grant`: the smoke grant is off (`client_credentials` not in the provider's grant types, so `TASKS_SMOKE_ENABLED` is empty), the user or the app password is wrong, or the user may not use the application. `invalid_client`: the client id is not `tasks-clients` | `TASKS_SMOKE_ENABLED`, the keys in `.env`, the group bindings; read the answer text printed by the script |

### Step 5. Copy the platform's conformance script and create the wrapper
The 14 API checks live in the platform's `conformance.py`. This capstone does **not** fork them (ADR-8): you copy the platform file unchanged and the wrapper imports it.

**Commands. Folder: `platform-authentik-lab`** (adjust the path to where your platform capstone is)

Windows PowerShell:
```powershell
Copy-Item ..\platform\source\phase-4-conformance\04-conformance-script\code\scripts\conformance.py scripts\conformance.py
```
macOS and Linux:
```bash
cp ../platform/source/phase-4-conformance/04-conformance-script/code/scripts/conformance.py scripts/conformance.py
```
The copy is the same text as the platform file (270 lines, shown in full in the platform chapter 04 and in the pack of this chapter). Do not edit it.

**File: `scripts/conformance_authentik.py`**
```python
#!/usr/bin/env python3
"""Platform conformance with Authentik as the identity provider. Standard library only.

  python scripts/conformance_authentik.py --identity-only   discovery and two tokens (Authentik only)
  python scripts/conformance_authentik.py --infra-only      the above and Postgres (the platform database)
  python scripts/conformance_authentik.py                   the above, then the 14 API checks against BASE_URL

The 14 API checks are the platform's own functions from scripts/conformance.py (an unchanged copy in this folder).
Only the identity checks and the way a token is obtained are different. Exit code 0 means all passed.
"""
import argparse
import os
import sys
from pathlib import Path

import conformance as base


def load_env_file():
    """Read KEY=VALUE lines of ../.env into os.environ; real environment variables win."""
    env_file = Path(__file__).resolve().parent.parent / ".env"
    if not env_file.is_file():
        return
    for line in env_file.read_text(encoding="utf-8").splitlines():
        line = line.strip()
        if line and not line.startswith("#") and "=" in line:
            key, _, value = line.partition("=")
            os.environ.setdefault(key.strip(), value.strip())


load_env_file()
AUTHENTIK_URL = os.environ.get("AUTHENTIK_URL", "http://localhost:9000").rstrip("/")
SLUG = os.environ.get("AUTHENTIK_SLUG", "tasks-teams")
CLIENT_ID = os.environ.get("AUTHENTIK_CLIENT_ID", "tasks-clients")
ISSUER = os.environ.get("AUTHENTIK_ISSUER", f"{AUTHENTIK_URL}/application/o/{SLUG}/")
APP_PASSWORDS = {
    "alice": os.environ.get("SMOKE_ALICE_APP_PASSWORD", ""),
    "bob": os.environ.get("SMOKE_BOB_APP_PASSWORD", ""),
}
SCOPES = "openid profile email tasks:read tasks:write tasks:admin"


def token_for(username):
    """Machine-to-machine grant: client_credentials with the user's name and app password."""
    if username not in base.tokens:
        password = APP_PASSWORDS.get(username, "")
        assert password, f"no app password for {username}: run scripts/make_env.py and restart the stack"
        res = base.call("POST", f"{AUTHENTIK_URL}/application/o/token/", form={
            "grant_type": "client_credentials",
            "client_id": CLIENT_ID,
            "username": username,
            "password": password,
            "scope": SCOPES,
        })
        assert res.status == 200, f"token endpoint answered {res.status}: {res.text[:200]}"
        base.tokens[username] = res.json["access_token"]
    return base.tokens[username]


def check_discovery():
    res = base.call("GET", f"{AUTHENTIK_URL}/application/o/{SLUG}/.well-known/openid-configuration")
    base.expect(res, 200)
    doc = res.json
    assert doc["issuer"] == ISSUER, f"issuer is {doc['issuer']}, expected {ISSUER}"
    assert "S256" in doc["code_challenge_methods_supported"], "PKCE S256 is not offered"
    return "issuer matches, PKCE S256 offered"


def check_alice_token():
    claims = base.claims_of(token_for("alice"))
    assert claims["iss"] == ISSUER, f"iss is {claims['iss']}"
    audience = claims["aud"] if isinstance(claims["aud"], list) else [claims["aud"]]  # aud may be a string or a list
    assert "tasks-api" in audience, f"aud is {claims['aud']}"
    assert claims["sub"] == base.ALICE_ID, f"sub is {claims['sub']}"
    assert "admin" in claims["realm_access"]["roles"], "role admin missing"
    assert {"tasks:read", "tasks:write", "tasks:admin"} <= set(claims["scope"].split()), "scopes missing"
    return "iss, aud tasks-api, sub, role admin, three scopes"


def check_bob_token():
    roles = base.claims_of(token_for("bob"))["realm_access"]["roles"]
    assert "member" in roles and "admin" not in roles, f"roles are {roles}"
    return "role member only"


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--identity-only", action="store_true", help="only discovery and the two tokens")
    parser.add_argument("--infra-only", action="store_true", help="skip the API checks (no backend needed)")
    args = parser.parse_args()
    base.token_for = token_for  # the platform's api() helper looks token_for up by name when it is called
    checks = [
        ("authentik discovery", check_discovery),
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

| Part | Meaning |
|------|---------|
| `import conformance as base` | Python puts the script's own folder first on the module path, so this finds the copy next to it. Everything from the platform (`call`, `run`, `claims_of`, the 14 API checks, the shared `tokens` dictionary) is reached as `base.name` |
| `load_env_file()` and the constants | Same idea as the inspector. `AUTHENTIK_ISSUER` is a separate name from `TOKEN_ISSUER` on purpose: `TOKEN_ISSUER` belongs to your backend and may still say Keycloak in your shell |
| `token_for()` | The Authentik way to get a token without a browser: the smoke grant. It stores the token in `base.tokens`, the platform's cache |
| `check_discovery`, `check_alice_token`, `check_bob_token` | The same assertions as the platform's three identity checks and the **same result texts**, so a pass looks the same with either provider; only the discovery URL, the issuer and the way a token is fetched differ |
| `base.token_for = token_for` | The platform's `api()` helper calls `token_for` **by name when a check runs**, so replacing the name in the platform module is enough to make all 14 API checks use Authentik tokens, with no change to them |
| the three modes | `--identity-only` (3 checks, no Postgres needed), `--infra-only` (adds Postgres: 4, like the platform script) and the default (18) |

### Step 6. Run the identity checks
**Commands. Folder: `platform-authentik-lab`**
```text
python scripts/conformance_authentik.py --identity-only
```
Expected output:
```text
PASS  authentik discovery (issuer matches, PKCE S256 offered)
PASS  token for alice (iss, aud tasks-api, sub, role admin, three scopes)
PASS  token for bob (role member only)
3 passed, 0 failed
```
With the platform's Postgres running, `--infra-only` adds `PASS  postgres reachable (127.0.0.1:5432 answers the Postgres protocol)` and prints `4 passed, 0 failed`.

### Step 7. Switch the backend and run all 18 checks
1. Start the platform's Postgres if it is not running, and make sure the seed data is loaded (the platform capstone's chapter 02 and the compose file do both).
2. Stop the backend, replace its three or four identity settings with the lines from Step 2 (**only** those), start it again on port 8000.
3. Run the whole script:

**Commands. Folder: `platform-authentik-lab`**
```text
python scripts/conformance_authentik.py
```
Expected output (derived from the platform script; ids differ):
```text
PASS  authentik discovery (issuer matches, PKCE S256 offered)
PASS  token for alice (iss, aud tasks-api, sub, role admin, three scopes)
PASS  token for bob (role member only)
PASS  postgres reachable (127.0.0.1:5432 answers the Postgres protocol)
PASS  health (200, status ok, no token needed)
PASS  me (alice is admin, RateLimit headers present)
PASS  create team (201, Location and ETag set, team <team id>)
PASS  create project (201, project <project id>)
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
The backend is conformant with Authentik when the last line says `18 passed, 0 failed`. If your backend scored fewer with Keycloak (for example the RateLimit headers of an unfinished chapter), it scores the same here: the IdP cannot change those checks. To switch back to Keycloak restore the old settings and run `python scripts/conformance.py` of the platform.

## Run it
```text
python scripts/inspect_token.py --user alice
python scripts/conformance_authentik.py --identity-only
python scripts/conformance_authentik.py
```
The last one needs the platform Postgres and a backend with the Authentik settings.

If you start from the unzipped pack (the `code` folder has no `.env` yet), create it and bring the stack up first. Expected output (typical; not yet run):
```text
python scripts/make_env.py
docker compose -p platform-authentik up -d --wait
python scripts/check_discovery.py
```
```text
wrote .env with 4 generated secrets
...
5 passed, 0 failed
```

## How it works
```mermaid
sequenceDiagram
    autonumber
    participant S as conformance_authentik.py
    participant A as Authentik token endpoint
    participant B as Backend on 8000
    participant K as Authentik JWKS
    S->>A: POST client_credentials, client_id, username, app password, scope
    A->>S: access token (RS256, iss, aud list, sub, roles)
    S->>B: GET /v1/me with Authorization Bearer
    B->>K: GET the key list once, cached by kid
    B->>B: verify signature, iss, aud, exp, scope and role
    B->>S: 200 and the user row (id equals sub)
```
The backend never talks to Authentik per request: it caches the keys and verifies each token locally. That is why a **revoked** token still works until it expires (5 minutes).

Misconception: "a backend must be changed to support another identity provider." Not when the provider emits the same claims. The work is in the provider's claim design (chapter 02), and the checking code stays identical.

## Try it
**Rung 1, guided.** Claim parity as plain Python, no Docker. Copy `exercise/starter/claims_parity.py` into a folder of your own and finish the two functions.

**File: `exercise/starter/claims_parity.py`**
```python
"""Exercise 3: claim parity between Keycloak and Authentik, as plain Python (no Docker needed).

Two decoded access tokens of bob are written below. A backend needs the claims in REQUIRED.
Finish the function missing_claims, then answer the question printed at the end.
Run it:  python claims_parity.py
"""
REQUIRED = ["iss", "aud", "sub", "scope", "preferred_username", "email", "realm_access"]

KEYCLOAK_TOKEN = {
    "iss": "http://localhost:8180/realms/tasksteams",
    "aud": "tasks-api",
    "sub": "b0b00000-0000-4000-8000-000000000002",
    "scope": "openid email profile tasks:read tasks:write tasks:admin",
    "preferred_username": "bob",
    "email": "bob@tasksteams.test",
    "realm_access": {"roles": ["member"]},
}

# What Authentik would send if the scope mapping of chapter 02 were NOT assigned to the provider.
AUTHENTIK_WITHOUT_MAPPING = {
    "iss": "http://localhost:9000/application/o/tasks-teams/",
    "aud": "tasks-clients",
    "sub": "6cd4be9e0b1b5a2f6d3a",
    "scope": "openid profile email tasks:read tasks:write",
    "preferred_username": "bob",
    "email": "bob@tasksteams.test",
}


def missing_claims(claims):
    """Return the names from REQUIRED that are not keys of claims, in the order of REQUIRED."""
    # TODO: build the list with a loop or a list comprehension.
    return []


def audience_list(claims):
    """aud may be a string or a list; return a list."""
    # TODO: return claims["aud"] when it already is a list, otherwise a list with the single value.
    return []


for name, token in [("keycloak", KEYCLOAK_TOKEN), ("authentik without mapping", AUTHENTIK_WITHOUT_MAPPING)]:
    print(f"{name}: missing={missing_claims(token)} aud has tasks-api={'tasks-api' in audience_list(token)}")
print("Question: which single scope mapping of chapter 02 repairs the second token, and on which scope name does it hang?")
```
Expected output when you are done (the last line is the question; the answer is yours to give):
```text
keycloak: missing=[] aud has tasks-api=True
authentik without mapping: missing=['realm_access'] aud has tasks-api=False
Question: which single scope mapping of chapter 02 repairs the second token, and on which scope name does it hang?
```
**Rung 2, change.** In your copy of the blueprint, comment out the mapping `scope-claims` in the provider's `property_mappings` (put `#` in front of the line `- !KeyOf scope-claims`), let the worker apply it, run `inspect_token.py --user alice`, and write down which lines turn `FAIL`. Restore the line. Do you see the same failures as in the second token of rung 1?

**Rung 3, stretch.** Design a **negative test** for a backend: which single altered claim in a real token, and which expected status, would prove that the backend verifies `aud`? (Hint: you cannot change a signed token without breaking the signature; think about which setting you can change instead.)

<details><summary>Solution of rung 1</summary>

**File: `exercise/solution/claims_parity.py`**
```python
"""Exercise 3: claim parity between Keycloak and Authentik, as plain Python (no Docker needed).

Solution. Run it:  python claims_parity.py
"""
REQUIRED = ["iss", "aud", "sub", "scope", "preferred_username", "email", "realm_access"]

KEYCLOAK_TOKEN = {
    "iss": "http://localhost:8180/realms/tasksteams",
    "aud": "tasks-api",
    "sub": "b0b00000-0000-4000-8000-000000000002",
    "scope": "openid email profile tasks:read tasks:write tasks:admin",
    "preferred_username": "bob",
    "email": "bob@tasksteams.test",
    "realm_access": {"roles": ["member"]},
}

# What Authentik would send if the scope mapping of chapter 02 were NOT assigned to the provider.
AUTHENTIK_WITHOUT_MAPPING = {
    "iss": "http://localhost:9000/application/o/tasks-teams/",
    "aud": "tasks-clients",
    "sub": "6cd4be9e0b1b5a2f6d3a",
    "scope": "openid profile email tasks:read tasks:write",
    "preferred_username": "bob",
    "email": "bob@tasksteams.test",
}


def missing_claims(claims):
    """Return the names from REQUIRED that are not keys of claims, in the order of REQUIRED."""
    return [name for name in REQUIRED if name not in claims]


def audience_list(claims):
    """aud may be a string or a list; return a list."""
    audience = claims["aud"]
    return audience if isinstance(audience, list) else [audience]


for name, token in [("keycloak", KEYCLOAK_TOKEN), ("authentik without mapping", AUTHENTIK_WITHOUT_MAPPING)]:
    print(f"{name}: missing={missing_claims(token)} aud has tasks-api={'tasks-api' in audience_list(token)}")
print("Question: which single scope mapping of chapter 02 repairs the second token, and on which scope name does it hang?")
print("Answer: Tasks claims (scope openid), on the scope name openid.")
```
The solution prints one more line, the answer: `Answer: Tasks claims (scope openid), on the scope name openid.` Rung 3 hint answered: change the backend's **expected** audience to a wrong value (for example `TOKEN_AUDIENCE=tasks-other`), restart, and `GET /v1/me` must answer 401; restore it afterwards.
</details>

## Check yourself
1. Which three settings change when you switch a Python backend, and which one keeps its value? <details><summary>Answer</summary>`TOKEN_ISSUER` and `JWKS_URL` change; `TOKEN_AUDIENCE` keeps `tasks-api`. (The third change, for ASP.NET, is `Auth__MetadataAddress` instead of `JWKS_URL`.)</details>
2. Why is the key address `127.0.0.1` while the issuer says `localhost`? <details><summary>Answer</summary>The keys are public and do not depend on the host name; the issuer is a string compared exactly with the token's `iss`, which Authentik built from the request host `localhost`.</details>
3. Predict: what happens to the 14 API checks if `base.token_for = token_for` is removed from the wrapper? <details><summary>Answer</summary>They would call the platform's own `token_for`, which asks Keycloak on port 8180 with the password grant; without Keycloak they fail, and with Keycloak they would not test Authentik at all.</details>
4. A token has `"aud": ["tasks-clients", "tasks-api"]`. Does a backend that expects `tasks-api` accept it? <details><summary>Answer</summary>Yes. All four backends accept `aud` as a string or a list that contains the expected audience.</details>

## Common mistakes
| Symptom or message | Cause | Fix |
|---|---|---|
| `FAIL  token for alice: token endpoint answered 400: ...` (typical) | the smoke grant is off, the key in `.env` differs from the one the worker has, or the worker was not recreated | check `TASKS_SMOKE_ENABLED=1` and the two `SMOKE_*` lines, run `docker compose -p platform-authentik up -d`, wait a minute; the answer text names the cause |
| `FAIL  token for alice: iss is http://127.0.0.1:9000/...` | `AUTHENTIK_URL` points at `127.0.0.1` | leave `AUTHENTIK_URL` at its default `http://localhost:9000` |
| `ModuleNotFoundError: No module named 'conformance'` | the platform script was not copied next to the wrapper, or you run Python from another folder with a different path | copy it to `scripts/conformance.py` and run `python scripts/conformance_authentik.py` |
| `FAIL  postgres reachable: ... Connection refused` (typical) | the platform Postgres is not running | start it, or use `--identity-only` |
| `FAIL  health: ... Connection refused` | no backend on port 8000 | start the backend |
| Backend answers 401 to every call, log says issuer or audience mismatch | the issuer in the backend settings lacks the last slash, says `127.0.0.1`, or still points at Keycloak | copy the lines of Step 2 exactly; compare with `iss` printed by `inspect_token.py` |
| Backend in Docker cannot fetch keys | `127.0.0.1` inside the container | use the `host.docker.internal` key address (Step 2) and, on Linux, `extra_hosts` |

## Best practice
Validate on the resource server only what the token says, with the issuer's public keys: signature algorithm pinned, exact issuer, audience, expiry; and keep the claim design in one place (here the scope mapping). Source: RFC 8725, JSON Web Token Best Current Practices https://www.rfc-editor.org/info/rfc8725 and RFC 9068, JWT profile for OAuth 2.0 access tokens https://www.rfc-editor.org/info/rfc9068

## Going further
- The Keycloak side of the same checks is [04 The conformance script](../../../platform/tutorials/phase-4-conformance/04-conformance-script.md) of the platform capstone.
- The Authentik docs on machine-to-machine access: https://docs.goauthentik.io/add-secure-apps/providers/oauth2/machine_to_machine
- Next, the clients.

## Summary
- You switched a backend from Keycloak to Authentik with three or four environment values and no code change.
- You decoded a real token without verifying it and compared it with what the backends expect, and you know the fallback when an override does not work.
- You ran the platform's own checks through a thin wrapper and read what `18 passed, 0 failed` proves.

## Next lesson
04. Web clients switch: change the Angular or React configuration to the new issuer, client id and scopes, and learn why Angular needs one extra line.
