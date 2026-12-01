---
track: capstone
level: 201
phase: 6
phase_name: production
lesson: 06
title: "Hardening and migration from Keycloak"
time: 75 min
prerequisites: [capstone-platform-authentik-03]
versions: { authentik: "2026.8.7", python: "3.10+", caddy_image: "caddy:2 (example only)" }
verified: not yet run
source: capstones/platform-authentik/source/phase-6-production/06-hardening-and-migration/
assets: []
---

# 06. Hardening and migration from Keycloak

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

## What you will be able to do
By the end of this lesson you will be able to:
- list what must change before an Authentik instance is shown to real users: HTTPS in front, trusted proxy networks, no smoke grant, no demo users, MFA, reputation, backups, an upgrade path;
- check a production settings file with a script and read its failures;
- turn the users of a Keycloak realm export into an Authentik blueprint and explain what is **not** copied;
- run a migration as a parallel run with a claim-parity checklist and a one-step rollback.

## Recap
1. Which setting turns the smoke grant on, and which two objects does it control? <details><summary>Answer</summary>`TASKS_SMOKE_ENABLED` (any non-empty value). It adds `client_credentials` to the provider's grant types and creates the two app passwords.</details>
2. Why can a backend accept only one issuer? <details><summary>Answer</summary>Each backend has one issuer setting and compares it exactly with `iss`. Two providers with two issuers cannot both be valid at once, so you switch by changing settings.</details>
3. Which claim keeps the database user ids stable when users move from Keycloak to Authentik? <details><summary>Answer</summary>`sub`, which the claims mapping fills from `attributes.tasks_user_id`, the Keycloak user id.</details>

## Why it matters
A lab is a house with the doors open on purpose. Before real people live in it you lock the doors (HTTPS, MFA, no demo keys), keep a spare key somewhere else (backups), and decide how to renovate without the family sleeping outside (upgrades, a parallel run, a rollback). This chapter is a checklist you can verify with a script and a migration plan you can rehearse with the fixtures.

## What you will build
Files, not a running service: a production settings template and a checker script, an example Caddy proxy (not runnable in the lab), a converter from a Keycloak realm export to a blueprint, and a parity checklist exercise. You also get a written plan for MFA, reputation, backup, upgrade, migration and rollback.

## Before you start
- Chapters 01 to 03 done; chapters 04 and 05 only if you own such a client.
- Python 3.10+ (standard library only). Docker only for the optional backup commands.
- The proxy example needs a real host name and open ports 80 and 443, so it is **not** part of the local lab. Everything else runs on your computer.
- Time: about **75 minutes**.
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `capstones/platform-authentik/source/phase-6-production/06-hardening-and-migration/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`). The packaged zip is `platform-authentik-phase-6-production.zip` in the repository folder `packs/`.
- Reference: the official [hardening page](https://docs.goauthentik.io/security/security-hardening/), the [reverse proxy page](https://docs.goauthentik.io/install-config/reverse-proxy/) and the general [Authentik guide](../../../../tutorials/authentik/GUIDE.md).

## Steps

### Step 1. HTTPS in front: the reverse proxy
Authentik should never be exposed to the internet in plain HTTP. The usual layout is a **reverse proxy** (a server that sits in front, terminates TLS and forwards requests). The official page asks the proxy to overwrite `X-Forwarded-Host` or `Host`, `X-Forwarded-Proto` and `X-Forwarded-For`, to support WebSocket upgrades (HTTP/1.1), and tells Authentik which source addresses it may believe: `AUTHENTIK_LISTEN__TRUSTED_PROXY_CIDRS` (a list of networks; setting it **replaces** the default list of private networks, and it must not include networks from which untrusted clients can reach Authentik directly).

The two files below are an **example only**. Caddy was chosen because its configuration is short; the official page shows nginx. Both need a real host name.

**File: `production/Caddyfile.example`**
```text
# EXAMPLE ONLY. Replace sso.example.com with your host name.
# Caddy obtains and renews the certificate by itself for a public name, redirects http to https,
# and sends X-Forwarded-For, X-Forwarded-Proto and the original Host to Authentik.
sso.example.com {
    reverse_proxy server:9000
}
```
**File: `production/docker-compose.proxy.example.yml`**
```yaml
# EXAMPLE ONLY, not part of the local lab: it needs a real host name, DNS and open ports 80 and 443.
# Adds a Caddy reverse proxy in front of Authentik. Start it with:
#   docker compose -p platform-authentik -f docker-compose.yml -f production/docker-compose.proxy.example.yml up -d
services:
  caddy:
    image: docker.io/library/caddy:2
    restart: unless-stopped
    ports:
      - "80:80"
      - "443:443"
    volumes:
      - ./production/Caddyfile.example:/etc/caddy/Caddyfile:ro
      - caddy_data:/data
    depends_on:
      - server
  server:
    environment:
      AUTHENTIK_LISTEN__TRUSTED_PROXY_CIDRS: ${AUTHENTIK_LISTEN__TRUSTED_PROXY_CIDRS:?name the network of the proxy}
volumes:
  caddy_data:
```
| Part | Meaning |
|------|---------|
| `-f docker-compose.yml -f production/...` | Two Compose files are **merged**: the second adds the `caddy` service and one variable to `server` |
| `ports: "80:80", "443:443"` | The proxy is the only public door, **on all interfaces on purpose**. Authentik itself stays on `127.0.0.1:9000` |
| `./production/Caddyfile.example:...:ro` | The proxy configuration, read-only |
| `caddy_data:/data` | Where Caddy keeps certificates and keys, so they survive a restart |
| `reverse_proxy server:9000` | Forward to the Authentik container by its service name; Caddy adds the forwarded headers and keeps the original `Host` |
| `AUTHENTIK_LISTEN__TRUSTED_PROXY_CIDRS: ${...:?...}` | Required: you must name the network that the proxy connects from (for a Compose network, its subnet; read it with `docker network inspect`) |

**The issuer changes when the host changes.** With `https://sso.example.com` the issuer becomes `https://sso.example.com/application/o/tasks-teams/`. Everything that contains the old issuer must change **together**:

| Where | What to change |
|-------|----------------|
| Backends (four families) | the issuer, the key address (now HTTPS and public), and **remove** `Auth__RequireHttpsMetadata=false` |
| Web apps | `issuer` or `VITE_OIDC_AUTHORITY`, and the registered redirect addresses (the real origin, not `localhost:4200`) |
| Mobile apps | `OIDC_ISSUER` / `oidcIssuer`; cleartext stays forbidden in release builds |
| Desktop apps | `TASKS_OIDC_ISSUER` / `OIDC_ISSUER`; the loopback redirect stays |
| The blueprint | the redirect addresses of the provider: real HTTPS origins with `strict` matching; no `localhost` entries in production |

### Step 2. The settings checker
Write the production settings in a file and let a script say what is still wrong. The template has **intentional** problems.

**File: `production/production.env.example`**
```text
# Production template. Replace every CHANGE_ME, delete the demo lines, then run: python scripts/prod_check.py production/production.env
# (copy this file to production/production.env first; Git must never see it).
AUTHENTIK_TAG=2026.8.7
PUBLIC_URL=https://sso.example.com
# The network the reverse proxy connects from (a Compose network, not the whole internet).
AUTHENTIK_LISTEN__TRUSTED_PROXY_CIDRS=172.18.0.0/16
PG_PASS=CHANGE_ME
AUTHENTIK_SECRET_KEY=CHANGE_ME
# Lab leftovers. A production instance has neither the smoke grant nor the demo users.
TASKS_SMOKE_ENABLED=1
TASKS_ALICE_PASSWORD=alice-local-fake
```
**File: `scripts/prod_check.py`**
```python
#!/usr/bin/env python3
"""Check a production settings file against the rules of chapter 06. Standard library only.

  python scripts/prod_check.py [env-file]        default: production/production.env.example

It only reads KEY=VALUE lines. Exit code 0 when every rule passes.
"""
import re
import sys
from pathlib import Path


def read_env(path):
    values = {}
    for line in Path(path).read_text(encoding="utf-8").splitlines():
        line = line.strip()
        if line and not line.startswith("#") and "=" in line:
            key, _, value = line.partition("=")
            values[key.strip()] = value.strip()
    return values


def is_strong(value, minimum):
    return len(value) >= minimum and not re.search(r"CHANGE_ME|local|demo|fake", value, re.IGNORECASE)


RULES = [
    ("the image version is pinned (YYYY.M.P)", lambda env: bool(re.fullmatch(r"\d{4}\.\d{1,2}\.\d+", env.get("AUTHENTIK_TAG", "")))),
    ("PUBLIC_URL uses https", lambda env: env.get("PUBLIC_URL", "").startswith("https://")),
    ("trusted proxy networks are set and narrow",
     lambda env: env.get("AUTHENTIK_LISTEN__TRUSTED_PROXY_CIDRS", "") not in ("", "0.0.0.0/0", "::/0")),
    ("PG_PASS is long and not a placeholder", lambda env: is_strong(env.get("PG_PASS", ""), 24)),
    ("AUTHENTIK_SECRET_KEY is long and not a placeholder", lambda env: is_strong(env.get("AUTHENTIK_SECRET_KEY", ""), 50)),
    ("the smoke grant is off (TASKS_SMOKE_ENABLED is empty)", lambda env: env.get("TASKS_SMOKE_ENABLED", "") == ""),
    ("no demo user passwords (TASKS_*_PASSWORD)",
     lambda env: not any(key.startswith("TASKS_") and key.endswith("_PASSWORD") for key in env)),
]


def main():
    path = sys.argv[1] if len(sys.argv) > 1 else "production/production.env.example"
    env = read_env(path)
    failed = 0
    for label, rule in RULES:
        ok = rule(env)
        print(f"{'PASS' if ok else 'FAIL'}  {label}")
        failed += 0 if ok else 1
    print(f"{len(RULES) - failed} passed, {failed} failed")
    return 0 if failed == 0 else 1


if __name__ == "__main__":
    sys.exit(main())
```
How it works: `read_env` collects `KEY=VALUE` lines. `RULES` is a list of a text and a small function (a `lambda`) that returns true or false for the settings. `is_strong` demands a minimum length and rejects words that betray a placeholder or demo value. `main` prints one line per rule.

**Predict**, then run (folder `platform-authentik-lab`):
```text
python scripts/prod_check.py
```
Expected output (derived from the code; the exit code is 1):
```text
PASS  the image version is pinned (YYYY.M.P)
PASS  PUBLIC_URL uses https
PASS  trusted proxy networks are set and narrow
FAIL  PG_PASS is long and not a placeholder
FAIL  AUTHENTIK_SECRET_KEY is long and not a placeholder
FAIL  the smoke grant is off (TASKS_SMOKE_ENABLED is empty)
FAIL  no demo user passwords (TASKS_*_PASSWORD)
3 passed, 4 failed
```
The four failures are the four things to fix: generate real secrets (the lab's `make_env.py` shows how), switch the smoke grant off, and remove the demo user variables.

### Step 3. Switch off the lab leftovers
In production:
1. Leave `TASKS_SMOKE_ENABLED` **empty** in the worker's environment and apply the blueprint again: `grant_types` loses `client_credentials` (the provider entry is `present`, so it is overwritten). The conditions of the two token entries become false, but **an already created app password is not deleted by that**: delete both in the admin interface (Directory, Tokens and App passwords, search `tasks-smoke`).
2. Do not create the demo users. Use your own blueprint without the three user entries, or delete the users after the first start. Their passwords are public.
3. `akadmin`: set a strong password and an MFA device (Step 4). The hardened alternative to the browser setup is `AUTHENTIK_BOOTSTRAP_PASSWORD_HASH` on the worker (a hash made with `docker compose run --rm server hash_password`; only read on the first start; in a `.env` file the hash needs single quotes because it contains `$`). Official page: Automated install.
4. `.env` and the hash file stay out of Git; production secrets come from a secret store, not from a file in a repository.

### Step 4. MFA, reputation and the rest of the hardening page (manual, in the admin interface)
These changes are done in the web interface (menu labels can differ slightly between versions). They are not in the blueprint on purpose: they alter the shared default flows, and a wrong edit locks everybody out. Rehearse them on the lab first, and keep a second administrator session open while you test.

| Control | What the official hardening page says | What you do |
|---------|---------------------------------------|-------------|
| Multi-factor authentication | The single most effective change; add an **Authenticator Validation stage** to the authentication flow. **Not configured action** defaults to *Continue*, which lets users without a device sign in with a password alone | Create the stage; set *Not configured action* to *Force the user to configure an authenticator* (or *Deny* if you enrol out of band); limit **Device classes** to what you accept (WebAuthn removes phishable factors); set **WebAuthn user verification** to *Required*; bind the stage into `default-authentication-flow` after the password stage |
| Brute force | A **Reputation policy** scores failed logins down and successes up; it passes when the score is at or **below** its threshold, so it passes for bad actors. Binding it **without Negate** locks out everyone except the attacker | Create the policy with a threshold; bind it to the authentication flow with **Negate** on (deny) or to a CAPTCHA stage; set the lower and upper limits under System, Settings |
| Password policy | The shipped policy needs 8 characters and applies only to the password change flow | Raise the minimum to 15 and enable the haveibeenpwned check (needs outbound access); bind it wherever users choose passwords |
| Account enumeration | Keep *Pretend user exists* on; turn *Show matched user* off | Edit the Identification stage of the authentication flow; limit *User fields* to what you need |
| Sessions | *Session duration* `seconds=0` ends the session when the browser closes; *Remember device* defaults to 30 days | Set values that match your policy; keep them short |
| Notifications | Rules on `login_failed` and `suspicious_request` surface spikes | Add notification rules and a transport you read |

Keycloak's realm file switches brute-force protection on (5 failures, a growing wait). Authentik has no such default: after this step you have the same protection only if you did the reputation work.

**Optional, unverified idea: a PKCE tripwire.** Authentik cannot require PKCE (ADR-11). An expression policy bound to the application can refuse an authorization request that arrives without `S256`; it sees `request.context["oauth_response_type"]`, `["oauth_code_challenge"]` and `["oauth_code_challenge_method"]` on the authorization request (read in the source, not run). Three warnings keep it from being a trap: bound next to the group bindings with the engine mode `any` it would admit everybody, because it returns true for requests without those keys, so it must **replace** the group bindings (one policy that checks the group and PKCE); policy results are cached per binding and user, so a failure can stick for a few minutes; and the token endpoint also runs application policies (for `client_credentials`), which carry no challenge. Treat it as a lab experiment, not as a control.

### Step 5. Backups and restore
Authentik's state is PostgreSQL. The official page: the database is the most important part; use PostgreSQL tools; keep the copy off the database host; `/data` (the `media` volume) and your blueprints are optional but recommended; **certificates and keys are in the database**, so the dump also protects the signing key (treat the dump like a secret).

**Commands. Folder: `platform-authentik-lab`** (the single quotes keep your shell from expanding `$POSTGRES_USER`; the variables are the container's)

Backup (Windows PowerShell and macOS/Linux, the same text):
```text
docker compose -p platform-authentik exec -T postgresql sh -c 'pg_dump -U "$POSTGRES_USER" -d "$POSTGRES_DB" -Fc -f /tmp/authentik.dump'
docker compose -p platform-authentik cp postgresql:/tmp/authentik.dump ./authentik.dump
```
The first command writes a compressed dump **inside** the container; the second copies it to your folder. (Redirecting binary output with `>` in Windows PowerShell 5.1 would corrupt it, which is why the dump goes to a file first.) Restore on an **empty or throwaway** instance:
```text
docker compose -p platform-authentik stop server worker
docker compose -p platform-authentik cp ./authentik.dump postgresql:/tmp/authentik.dump
docker compose -p platform-authentik exec -T postgresql sh -c 'pg_restore -U "$POSTGRES_USER" -d "$POSTGRES_DB" --clean --if-exists /tmp/authentik.dump'
docker compose -p platform-authentik start server worker
```
Test the restore before you need it, on a copy: a backup nobody has restored is a hope, not a backup. Also keep `AUTHENTIK_SECRET_KEY` (it signs sessions and protects stored secrets) in the secret store.

### Step 6. Upgrades
From the official upgrade page: read the release notes of the target version; **back up the database first** (there is no downgrade); upgrade **one major release at a time** and to the latest minor of each before the next; the server and all outposts must have the same version. For this Compose file: change `AUTHENTIK_TAG` in `.env` (and the default in `docker-compose.yml`), then
```text
docker compose -p platform-authentik pull
docker compose -p platform-authentik up -d --wait
```
and check **Dashboards, Overview** for the version. After the upgrade run `python scripts/check_discovery.py` and `python scripts/conformance_authentik.py --identity-only` (smoke grant on, on a staging copy). The blueprint is re-applied by the new version; read the instance status. Authentik checks for new releases once an hour unless `AUTHENTIK_DISABLE_UPDATE_CHECK` is set.

### Step 7. Migration from Keycloak: the plan
A migration is a **parallel run** followed by a switch of settings, because every backend accepts exactly one issuer.

| Phase | What happens | Check |
|-------|--------------|-------|
| 1 Inventory | List realm roles, groups, clients and their redirect addresses, token lifetimes, user count and what each backend and client reads | the table of the TDD section 7 against your realm |
| 2 Export users | Export the realm **with users** (the admin console's partial export, or `kc.sh export`) and keep the file in a secret place | the file has `users` with `id`, `username`, `email`, `realmRoles` |
| 3 Convert | Run the converter of Step 8; review the generated blueprint | usernames, e-mail addresses, groups and `tasks_user_id` per user |
| 4 Load into a staging Authentik | Add the generated file to `blueprints/` next to `tasks-teams.yaml` | blueprint status Successful |
| 5 Passwords | They are **not** migrated (see below). Send each user a recovery link or let them use your enrolment or recovery flow | a user signs in once |
| 6 Parity | Compare claims user by user (Step 9) | no differences |
| 7 Rehearse | Run `conformance_authentik.py` against a staging backend with the Authentik settings | `18 passed, 0 failed` |
| 8 Switch | In a quiet window change the three backend settings and the client configuration; restart; users sign in again (Keycloak refresh tokens no longer work) | conformance and one real sign-in per client |
| 9 Rollback window | Keep Keycloak running, unchanged, for at least one release cycle | see below |

**Why passwords are not copied.** Keycloak stores a hash and a salt as separate fields in its own format; Authentik accepts a pre-hashed password only as a Django-format value (`password_hash` in a blueprint, the "Other hashed-password import paths" of the Automated install page). Turning one into the other is possible only for matching algorithms and is easy to get subtly wrong; this capstone does not attempt it. Plan for a one-time password reset (a recovery link per user) and say so to your users in advance. User **ids** are different: they are preserved through `tasks_user_id`, so the Tasks and Teams database needs no migration at all.

**Rollback.** Because Keycloak was never touched: restore the three backend settings and the client configuration, restart, and sign in again. What is lost: sessions and refresh tokens (users sign in again), password changes made only at Authentik, and anything that was created at Authentik but not in Keycloak (new users, group changes). Decide before the switch how those are carried back, or freeze changes during the window.

### Step 8. The converter
**File: `production/sample-realm.json`**
```json
{
  "realm": "tasksteams",
  "users": [
    {
      "id": "a11ce000-0000-4000-8000-000000000001",
      "username": "alice",
      "email": "alice@tasksteams.test",
      "firstName": "Alice",
      "lastName": "Admin",
      "enabled": true,
      "realmRoles": ["admin"]
    },
    {
      "id": "b0b00000-0000-4000-8000-000000000002",
      "username": "bob",
      "email": "bob@tasksteams.test",
      "firstName": "Bob",
      "lastName": "Member",
      "enabled": true,
      "realmRoles": ["member"]
    },
    {
      "id": "da7e0000-0000-4000-8000-000000000004",
      "username": "dave",
      "email": "dave@tasksteams.test",
      "firstName": "Dave",
      "lastName": "Guest",
      "enabled": false,
      "realmRoles": []
    }
  ]
}
```
A realm export has many more fields; the converter reads only the ones above. **File: `scripts/keycloak_to_blueprint.py`**
```python
#!/usr/bin/env python3
"""Turn the users of a Keycloak realm export into an Authentik blueprint. Standard library only.

  python scripts/keycloak_to_blueprint.py realm-export.json --out blueprints/migrated-users.yaml
  python scripts/keycloak_to_blueprint.py realm-export.json            (prints the blueprint)

Keeps username, name, e-mail, enabled flag and the Keycloak user id (as attributes.tasks_user_id, which
becomes the token's sub). Realm roles admin and member become the groups tasks-admins and tasks-members.
Passwords are NOT copied: Keycloak stores hash and salt separately, and Authentik expects its own hash format.
Give every user a recovery link or a new password in the admin interface.
"""
import argparse
import json
import sys
from pathlib import Path

GROUP_FOR_ROLE = {"admin": "tasks-admins", "member": "tasks-members"}

HEADER = """# yaml-language-server: $schema=https://goauthentik.io/blueprints/schema.json
# Generated by scripts/keycloak_to_blueprint.py from a Keycloak realm export. No passwords are included.
version: 1
metadata:
  name: Migrated Keycloak users
entries:
  - model: authentik_blueprints.metaapplyblueprint
    attrs:
      identifiers:
        name: Tasks and Teams identity
      required: true"""


def q(value):
    """A JSON string is also a valid YAML double-quoted scalar."""
    return json.dumps(value)


def user_entry(user):
    groups = sorted({GROUP_FOR_ROLE[role] for role in user.get("realmRoles", []) if role in GROUP_FOR_ROLE})
    name = " ".join(part for part in (user.get("firstName"), user.get("lastName")) if part) or user["username"]
    lines = [
        "  - model: authentik_core.user",
        "    state: created",
        "    identifiers:",
        f"      username: {q(user['username'])}",
        "    attrs:",
        f"      name: {q(name)}",
        f"      email: {q(user.get('email', ''))}",
        f"      is_active: {'true' if user.get('enabled', True) else 'false'}",
        "      type: internal",
    ]
    if groups:
        lines.append("      groups:")
        lines += [f"        - !Find [authentik_core.group, [name, {q(group)}]]" for group in groups]
    else:
        lines.append("      groups: []")
    if user.get("id"):
        lines += ["      attributes:", f"        tasks_user_id: {q(user['id'])}"]
    return "\n".join(lines)


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("realm_file", help="a Keycloak realm export (JSON) that contains users")
    parser.add_argument("--out", help="write the blueprint to this file instead of printing it")
    args = parser.parse_args()
    realm = json.loads(Path(args.realm_file).read_text(encoding="utf-8"))
    users = [user for user in realm.get("users", []) if not user["username"].startswith("service-account-")]
    text = HEADER + "\n" + "\n".join(user_entry(user) for user in users) + "\n"
    if args.out:
        with open(args.out, "w", encoding="utf-8", newline="\n") as handle:
            handle.write(text)
    else:
        sys.stdout.write(text)
    print(f"{len(users)} user(s) converted", file=sys.stderr)
    return 0


if __name__ == "__main__":
    sys.exit(main())
```
How it works:

| Part | Meaning |
|------|---------|
| `GROUP_FOR_ROLE` | The same mapping as the scope mapping of chapter 02, in the other direction: Keycloak realm role to Authentik group |
| `HEADER` | Fixed start of the generated blueprint. The `metaapplyblueprint` entry (required) makes sure `Tasks and Teams identity` is applied first, so the groups exist when this file looks them up |
| `q(value)` | `json.dumps` of a string gives a double-quoted, escaped string, which is also valid YAML; this avoids writing a YAML library |
| `user_entry` | One `authentik_core.user` entry per user: `state: created`, no `password`, the groups found with `!Find`, and `attributes.tasks_user_id` from the Keycloak `id` |
| `service-account-` filter | Keycloak creates a technical user for each client with a service account; those are not people |
| `--out` | Write to a file (Unix line ends); without it the blueprint is printed and the count goes to the error stream |

**Commands. Folder: `platform-authentik-lab`**
```text
python scripts/keycloak_to_blueprint.py production/sample-realm.json
```
Expected output (the blueprint, derived from the code; the count goes to the error stream and is not part of it):
```text
# yaml-language-server: $schema=https://goauthentik.io/blueprints/schema.json
# Generated by scripts/keycloak_to_blueprint.py from a Keycloak realm export. No passwords are included.
version: 1
metadata:
  name: Migrated Keycloak users
entries:
  - model: authentik_blueprints.metaapplyblueprint
    attrs:
      identifiers:
        name: Tasks and Teams identity
      required: true
  - model: authentik_core.user
    state: created
    identifiers:
      username: "alice"
    attrs:
      name: "Alice Admin"
      email: "alice@tasksteams.test"
      is_active: true
      type: internal
      groups:
        - !Find [authentik_core.group, [name, "tasks-admins"]]
      attributes:
        tasks_user_id: "a11ce000-0000-4000-8000-000000000001"
  - model: authentik_core.user
    state: created
    identifiers:
      username: "bob"
    attrs:
      name: "Bob Member"
      email: "bob@tasksteams.test"
      is_active: true
      type: internal
      groups:
        - !Find [authentik_core.group, [name, "tasks-members"]]
      attributes:
        tasks_user_id: "b0b00000-0000-4000-8000-000000000002"
  - model: authentik_core.user
    state: created
    identifiers:
      username: "dave"
    attrs:
      name: "Dave Guest"
      email: "dave@tasksteams.test"
      is_active: false
      type: internal
      groups: []
      attributes:
        tasks_user_id: "da7e0000-0000-4000-8000-000000000004"
```
and on the error stream `3 user(s) converted`. Notice: dave is **disabled** in Keycloak, so he is disabled here; alice and bob already exist from chapter 02, and `state: created` leaves existing users alone. In a real migration the realm has your real users.

### Step 9. The claim-parity checklist
Run this before every switch, per user (the exercise automates the comparison):

| Claim or fact | Keycloak | Authentik | Same? |
|---------------|----------|-----------|-------|
| `sub` | Keycloak user id | `tasks_user_id` | must be identical |
| `preferred_username`, `email`, `name` | profile and email scopes | managed scopes `profile`, `email` | identical text |
| roles | `realm_access.roles` | mapping from groups | identical list |
| `aud` | `tasks-api` | list containing `tasks-api` | contains |
| scopes | default and optional client scopes | requested scopes | same names |
| lifetime | 5 minutes | 5 minutes | within one second |
| `iss` | realm URL | application URL with last slash | different **by design**; settings carry it |
| refresh tokens | issued by default | only with `offline_access` | clients ask for it |
| logout | Keycloak endpoint, back-channel for desktop | end-session with `id_token_hint`; revocation endpoint | check every client |

## Run it
```text
python scripts/prod_check.py
python scripts/keycloak_to_blueprint.py production/sample-realm.json
```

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
```mermaid
flowchart LR
    KC["Keycloak<br/>8180, unchanged"] -->|"realm export with users"| CV["keycloak_to_blueprint.py"]
    CV -->|"migrated-users.yaml"| AK["Authentik (staging)<br/>9000"]
    AK -->|"recovery links"| U["Users set a new password"]
    CF["conformance_authentik.py"] -->|"18 checks"| BE["Backend with Authentik settings"]
    BE -->|"keys"| AK
    SW["Switch: three settings + client config"] --> BE
    RB["Rollback: restore the old settings"] --> KC
```
The migration never edits Keycloak and never touches the Tasks and Teams database. Everything that changes is configuration, which is why it can be rehearsed and reverted.

Misconception: "moving to another identity provider means moving the users' data." The identity provider holds identities; the application data is keyed by the stable `sub`. Keep the `sub` and the data does not move.

## Try it
**Rung 1, guided.** Two users have drifted after a migration. Copy `exercise/starter/parity_checklist.py` into a folder of your own and finish `differences`. No Docker needed.

**File: `exercise/starter/parity_checklist.py`**
```python
"""Exercise 6: claim parity after a migration, as plain Python (no Docker needed).

The Keycloak users and the claims Authentik sends for the same people are written below.
Finish the function differences so that it lists every claim that is not the same, then read the output.
Run it:  python parity_checklist.py
"""
KEYCLOAK_USERS = [
    {"id": "a11ce000-0000-4000-8000-000000000001", "username": "alice", "email": "alice@tasksteams.test", "realmRoles": ["admin"]},
    {"id": "b0b00000-0000-4000-8000-000000000002", "username": "bob", "email": "bob@tasksteams.test", "realmRoles": ["member"]},
    {"id": "ca401000-0000-4000-8000-000000000003", "username": "carol", "email": "carol@tasksteams.test", "realmRoles": ["member"]},
]

AUTHENTIK_CLAIMS = {
    "alice": {"sub": "a11ce000-0000-4000-8000-000000000001", "preferred_username": "alice",
              "email": "alice@tasksteams.test", "realm_access": {"roles": ["admin"]}},
    "bob": {"sub": "b0b00000-0000-4000-8000-000000000002", "preferred_username": "bob",
            "email": "bob@tasksteams.test", "realm_access": {"roles": ["admin", "member"]}},
    "carol": {"sub": "7d2d0e0c-1111-4222-8333-444455556666", "preferred_username": "carol",
              "email": "carol@tasksteams.test", "realm_access": {"roles": ["member"]}},
}


def differences(user, claims):
    """Return a list of text lines, one for each difference between the Keycloak user and the Authentik claims."""
    found = []
    # TODO 1: when claims["sub"] is not user["id"], append f"sub keycloak={user['id']} authentik={claims['sub']}".
    # TODO 2: compare the sorted role lists (user["realmRoles"] and claims["realm_access"]["roles"]);
    # when they differ, append f"roles keycloak={sorted_keycloak} authentik={sorted_authentik}".
    return found


for user in KEYCLOAK_USERS:
    found = differences(user, AUTHENTIK_CLAIMS[user["username"]])
    print(f"{user['username']} OK" if not found else f"{user['username']} DIFF " + "; ".join(found))
```
Expected output when you are done:
```text
alice OK
bob DIFF roles keycloak=['member'] authentik=['admin', 'member']
carol DIFF sub keycloak=ca401000-0000-4000-8000-000000000003 authentik=7d2d0e0c-1111-4222-8333-444455556666
```
Which fix belongs to which difference? Bob is in both groups in Authentik (remove him from `tasks-admins`); carol lacks the `tasks_user_id` attribute (set it, which changes her `sub` back to the Keycloak id).

**Rung 2, change.** Extend `differences` to compare `email` and `preferred_username` too (the Keycloak user has `username` and `email`; the claims have `preferred_username` and `email`). Add a fourth user to both lists whose e-mail differs in capital letters and decide whether that is a difference (hint: e-mail comparison is usually case-insensitive).

**Rung 3, stretch.** Write the **rollback runbook** for your own system as a numbered list of at most ten lines: who does what, in which order, how long the window is, and which two checks tell you that the rollback worked. Name one thing that cannot be rolled back.

<details><summary>Solution of rung 1</summary>

**File: `exercise/solution/parity_checklist.py`**
```python
"""Exercise 6: claim parity after a migration, as plain Python (no Docker needed).

Solution. Run it:  python parity_checklist.py
"""
KEYCLOAK_USERS = [
    {"id": "a11ce000-0000-4000-8000-000000000001", "username": "alice", "email": "alice@tasksteams.test", "realmRoles": ["admin"]},
    {"id": "b0b00000-0000-4000-8000-000000000002", "username": "bob", "email": "bob@tasksteams.test", "realmRoles": ["member"]},
    {"id": "ca401000-0000-4000-8000-000000000003", "username": "carol", "email": "carol@tasksteams.test", "realmRoles": ["member"]},
]

AUTHENTIK_CLAIMS = {
    "alice": {"sub": "a11ce000-0000-4000-8000-000000000001", "preferred_username": "alice",
              "email": "alice@tasksteams.test", "realm_access": {"roles": ["admin"]}},
    "bob": {"sub": "b0b00000-0000-4000-8000-000000000002", "preferred_username": "bob",
            "email": "bob@tasksteams.test", "realm_access": {"roles": ["admin", "member"]}},
    "carol": {"sub": "7d2d0e0c-1111-4222-8333-444455556666", "preferred_username": "carol",
              "email": "carol@tasksteams.test", "realm_access": {"roles": ["member"]}},
}


def differences(user, claims):
    """Return a list of text lines, one for each difference between the Keycloak user and the Authentik claims."""
    found = []
    if claims["sub"] != user["id"]:
        found.append(f"sub keycloak={user['id']} authentik={claims['sub']}")
    keycloak_roles = sorted(user["realmRoles"])
    authentik_roles = sorted(claims["realm_access"]["roles"])
    if keycloak_roles != authentik_roles:
        found.append(f"roles keycloak={keycloak_roles} authentik={authentik_roles}")
    return found


for user in KEYCLOAK_USERS:
    found = differences(user, AUTHENTIK_CLAIMS[user["username"]])
    print(f"{user['username']} OK" if not found else f"{user['username']} DIFF " + "; ".join(found))
```
Rung 2 hint answered: compare `email.lower()` on both sides; a capital-letter difference is **not** a difference in practice, but flag it so that someone looks.
</details>

## Check yourself
1. Which two things must you remove or turn off first when a lab stack becomes production? <details><summary>Answer</summary>The smoke grant (and its app passwords) and the demo users with their public passwords.</details>
2. Why is the reputation policy bound with **Negate**? <details><summary>Answer</summary>The policy passes when the score is at or below its threshold, so it passes for bad actors; without Negate it would lock out everybody except the attacker.</details>
3. Predict: after the switch, a user still holds a Keycloak refresh token in an app. What happens? <details><summary>Answer</summary>The refresh fails (Authentik does not know the token), the app returns to its login page, and the user signs in at Authentik.</details>
4. Why does the Tasks and Teams database need no migration? <details><summary>Answer</summary>`users.id` is the token's `sub`, and the mapping keeps the Keycloak user id as `sub` through `attributes.tasks_user_id`.</details>
5. Why are passwords not part of the converter? <details><summary>Answer</summary>Keycloak and Authentik use different hash storage formats; the safe path is a recovery link per user.</details>

## Common mistakes
| Symptom or message | Cause | Fix |
|---|---|---|
| Endless loading or mixed-content errors behind the proxy | the proxy's address is not in the trusted networks, so Authentik ignores `X-Forwarded-Proto` and builds HTTP addresses | set `AUTHENTIK_LISTEN__TRUSTED_PROXY_CIDRS` to the network the proxy connects from |
| Everybody is locked out after the reputation policy | the policy was bound without **Negate** | bind it with Negate on; keep a second administrator session while testing |
| `FAIL  trusted proxy networks are set and narrow` | the variable is empty or `0.0.0.0/0` | name only the proxy's network |
| The old app password still works after switching the smoke grant off | the token object still exists | delete it in the admin interface; without the grant type the endpoint refuses the request, but remove the credential anyway |
| `pg_restore` reports errors about existing objects | restoring into a non-empty database without `--clean` | use `--clean --if-exists` as shown, on a throwaway database first |
| Upgrade fails with `migration inconsistency` in the server log (as the official page describes) | a major release was skipped | restore the backup and upgrade release by release |
| `python scripts/keycloak_to_blueprint.py` says the file has no users | the export was made without users | export the realm again with users included |

## Best practice
Treat the identity provider as the most sensitive system you run: put it behind TLS, require a second factor, rate-limit sign-in attempts, keep tested backups, upgrade in the documented order, and never test a change to the login flow without a second administrator session open. Source: Authentik, Hardening https://docs.goauthentik.io/security/security-hardening/ and OWASP API Security Top 10 2023, API2 Broken Authentication https://owasp.org/API-Security/editions/2023/en/0x11-t10/

## Going further
- The platform TDD risk table and the Keycloak production notes: [platform TDD](../../../platform/TDD.md#12-risks-open-questions-decisions).
- Authentik: Reverse proxy https://docs.goauthentik.io/install-config/reverse-proxy/ , Backup and restore https://docs.goauthentik.io/sys-mgmt/ops/backup-restore/ , Upgrade https://docs.goauthentik.io/install-config/upgrade/
- Read [CONTRACT-NOTES.md](../../CONTRACT-NOTES.md) for the gaps in the platform, backend and client capstones that this capstone found.

## Summary
- You listed what must change before real users arrive and checked a settings file with a script.
- You wrote down MFA, reputation, backup, restore and upgrade steps from the official pages and know which are manual.
- You converted Keycloak users to a blueprint, explained why passwords are not copied, and planned a parallel run with a claim-parity checklist and a rollback.

## Next lesson
This was the last chapter of the capstone. Return to the [README](../../README.md) to choose which backend and client to switch next, or to the [platform capstone](../../../platform/README.md) for the Keycloak path.
