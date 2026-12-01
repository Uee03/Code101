---
track: capstone
level: 201
phase: 2
phase_name: blueprint
lesson: 02
title: "Blueprint as code"
time: 90 min
prerequisites: [capstone-platform-authentik-01]
versions: { authentik: "2026.8.7", postgres_image: "16-alpine", docker: "Docker Engine or Desktop with Compose v2", python: "3.10+" }
verified: not yet run
source: capstones/platform-authentik/source/phase-2-blueprint/02-blueprint-as-code/
assets: []
---

# 02. Blueprint as code

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

## What you will be able to do
By the end of this lesson you will be able to:
- read and explain every entry of an Authentik blueprint: groups, scope mappings, one public provider, an application, bindings, users and app passwords;
- predict the claims of an access token from the scope mapping alone, including `sub`, `aud`, `azp` and `realm_access.roles`;
- mount the blueprint into the worker, apply it, and check that the discovery document and the keys are right;
- explain why this capstone uses **one** provider with the client id `tasks-clients` and not one per client, and where that differs from Keycloak and from the 101 lesson.

## Recap
1. What does `${PG_PASS:?message}` do in a Compose file? <details><summary>Answer</summary>It uses the value of `PG_PASS` or stops Compose with the message, so a missing secret is a clear error.</details>
2. Which command removes the containers, the network and the volumes of the project? <details><summary>Answer</summary>`docker compose -p platform-authentik down -v --remove-orphans`.</details>
3. Which realm file of the platform capstone defines the users alice, bob and carol, and what are their fake passwords? <details><summary>Answer</summary>`keycloak/realm-tasksteams.json`; `alice-local-fake`, `bob-local-fake`, `carol-local-fake`.</details>

## Why it matters
A recipe card beats cooking from memory: anyone can cook the same dish again, and you can see what changed when it tastes different. A blueprint is the recipe card of your identity provider. Instead of clicking through the admin interface (and forgetting one click), you describe the groups, users, scopes and the client in one reviewed file; Authentik applies it, and applies it again when the file changes. The Keycloak twin of this chapter is the realm JSON file that is imported once.

## What you will build
One file, `blueprints/tasks-teams.yaml`, mounted read-only into the worker. It creates: the groups `tasks-admins` and `tasks-members`; four scope mappings (the three `tasks:*` scopes and one mapping that adds the claims every backend reads); one **public** OAuth2/OpenID provider with the client id `tasks-clients`; the application `tasks-teams` bound to the two groups; the users alice, bob and carol with the same names, e-mail addresses and fake passwords as the Keycloak realm; and, only while the smoke grant is on, two app passwords for the conformance script of chapter 03. A script, `check_discovery.py`, proves the result.

## Before you start
- Chapter 01 done: the stack runs (`python scripts/check_stack.py` prints two `200` lines) and you created `akadmin`. If you cleaned up, repeat chapter 01 first, or unzip `platform-authentik-phase-2-blueprint.zip` and use its `code` folder (it is the whole stack at the end of this chapter).
- Ports as in chapter 01: only `127.0.0.1:9000` is published.
- Time: about **90 minutes** (the file is long; reading it is the work).
- Source pack (optional): every file is shown in full in this lesson, except the Compose file, where the changed region is shown, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `capstones/platform-authentik/source/phase-2-blueprint/02-blueprint-as-code/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`). The packaged zip is `platform-authentik-phase-2-blueprint.zip` in the repository folder `packs/`.
- Reference: the blueprint file structure and tags are in the [official docs](https://docs.goauthentik.io/customize/blueprints/); the general [Authentik guide](../../../../tutorials/authentik/GUIDE.md) explains the objects.
- All users, passwords and keys are practice values.

## Steps

### Step 1. Add the new settings to `.env.example` and `.env`
This chapter needs the three demo-user passwords and the switch of the smoke grant. Replace your `.env.example` with this file (the first nine lines are unchanged from chapter 01).

**File: `.env.example`**
```text
# Disposable local practice only. Never commit a real .env file.
# scripts/make_env.py copies this file to .env and appends the generated secrets.
# Pinned teaching version, read from https://docs.goauthentik.io/compose.yml on 2026-12-01 (same as the Authentik 101 lesson).
AUTHENTIK_TAG=2026.8.7
# Host port of the web interface (inside the container Authentik always listens on 9000). Keycloak uses 8180.
COMPOSE_PORT_HTTP=9000
# Database name and user inside Authentik's own database container (it publishes no port).
PG_DB=authentik
PG_USER=authentik
# Demo users: the same fake passwords as the Keycloak realm of the platform capstone. Never reuse them.
TASKS_ALICE_PASSWORD=alice-local-fake
TASKS_BOB_PASSWORD=bob-local-fake
TASKS_CAROL_PASSWORD=carol-local-fake
# Any non-empty value turns on the smoke grant (client_credentials with an app password) and creates the two app passwords.
# Empty means off. Production: always off.
TASKS_SMOKE_ENABLED=1
```
Now run the script **again**. This is the "later runs" branch of `make_env.py`: it keeps your `.env` (and the secrets in it) and adds only what is missing.

**Commands. Folder: `platform-authentik-lab`**
```text
python scripts/make_env.py
```
(On macOS and Linux use `python3`.) Expected output:
```text
kept .env, added 4 missing setting(s)
```
The four settings are the three passwords and `TASKS_SMOKE_ENABLED`. Do **not** use `--force` here: new database and key secrets would no longer fit your running database.

### Step 2. Mount the blueprint folder and pass the settings to the worker
Only the `worker` changes. The blueprint is applied by the worker, so the worker needs the folder and the values that the blueprint reads with `!Env`. Create the folder first: `mkdir blueprints` (Windows PowerShell) or `mkdir -p blueprints` (macOS and Linux). Then edit `docker-compose.yml`: the `worker` service becomes this (the `server` and `postgresql` services do not change; the changed lines are the last six of `environment:` and the second line of `volumes:`).

**File: `docker-compose.yml` (the changed region, the whole `worker` service)**
```yaml
  worker:
    image: ${AUTHENTIK_IMAGE:-ghcr.io/goauthentik/server}:${AUTHENTIK_TAG:-2026.8.7}
    restart: unless-stopped
    command: worker
    environment:
      AUTHENTIK_POSTGRESQL__HOST: postgresql
      AUTHENTIK_POSTGRESQL__NAME: ${PG_DB:-authentik}
      AUTHENTIK_POSTGRESQL__USER: ${PG_USER:-authentik}
      AUTHENTIK_POSTGRESQL__PASSWORD: ${PG_PASS:?run scripts/make_env.py first}
      AUTHENTIK_SECRET_KEY: ${AUTHENTIK_SECRET_KEY:?run scripts/make_env.py first}
      TASKS_SMOKE_ENABLED: ${TASKS_SMOKE_ENABLED:-}
      TASKS_ALICE_PASSWORD: ${TASKS_ALICE_PASSWORD:?run scripts/make_env.py to add the missing settings}
      TASKS_BOB_PASSWORD: ${TASKS_BOB_PASSWORD:?run scripts/make_env.py to add the missing settings}
      TASKS_CAROL_PASSWORD: ${TASKS_CAROL_PASSWORD:?run scripts/make_env.py to add the missing settings}
      SMOKE_ALICE_APP_PASSWORD: ${SMOKE_ALICE_APP_PASSWORD:-}
      SMOKE_BOB_APP_PASSWORD: ${SMOKE_BOB_APP_PASSWORD:-}
    shm_size: 512mb
    volumes:
      - media:/data
      - ./blueprints:/blueprints/custom:ro
    depends_on:
      postgresql:
        condition: service_healthy
```
| Change | Why |
|--------|-----|
| `TASKS_SMOKE_ENABLED: ${TASKS_SMOKE_ENABLED:-}` | Passes the switch; `:-` with nothing after it means "empty when not set" |
| `TASKS_*_PASSWORD: ${...:?...}` | The three demo passwords are **required**: the blueprint cannot create users without them, so Compose stops early with a hint |
| `SMOKE_*_APP_PASSWORD: ${...:-}` | The two generated keys; empty when smoke is off |
| `./blueprints:/blueprints/custom:ro` | A bind mount of your folder to the folder where Authentik looks for extra blueprints (the container reads `/blueprints`; `custom` is the subfolder the docs use). `:ro` makes it read-only, so the container can never rewrite your file |
| no `env_file` | Only the variables listed here reach the worker, not the whole `.env` |

### Step 3. Decide the design first (read, 10 minutes)
Four decisions shape the file. They are numbered like the ADRs of the [TDD](../../TDD.md#4-architecture).

| Decision | What the file does | Why |
|----------|--------------------|-----|
| ADR-1 one provider `tasks-clients` | One application, one provider, one client id for Angular, React, Flutter, Kotlin, C and C++ | Authentik's issuer contains the application slug. One provider per client (`tasks-web`, `tasks-mobile`, `tasks-desktop`, like the Keycloak realm) would give three issuers, and every backend accepts exactly one `TOKEN_ISSUER`. The alternative "same issuer for all providers" (`issuer_mode: global`) makes the issuer `http://localhost:9000/` while the discovery document stays under `/application/o/<slug>/.well-known/openid-configuration`, so clients that build the discovery address from the issuer break (see "If you need separate client ids" in the TDD). Price: one lifetime and one list of redirect URIs for all clients, and every client changes its client id |
| ADR-3 claims on scope `openid` | One scope mapping with `scope_name: openid` adds `sub`, `aud`, `azp`, `roles` and `realm_access` | Keycloak adds roles and the audience through default client scopes. Authentik has none: only requested scopes count, and every OpenID Connect client sends `openid`. The 101 lesson used a separate scope `roles` that each client had to ask for |
| ADR-4 override `sub` and `aud` | `sub` comes from `attributes.tasks_user_id`; `aud` is `[client id, "tasks-api"]` | The seed data and the backends use the Keycloak user ids and the audience `tasks-api`; this keeps both unchanged |
| ADR-7 users `state: created` | The three users are created once | A blueprint is applied again on every file change and every hour; `present` would reset a password you changed |

The 101 lesson made the same single-provider choice but left the seed-id and audience mismatch as an "honest caveat" (a new user row, `TOKEN_AUDIENCE=tasks-clients`). This capstone removes that caveat with the mapping, and R-1 of the TDD records that it relies on how Authentik merges mapping claims.

### Step 4. Create `blueprints/tasks-teams.yaml`
Read it top to bottom once; the tables after it explain every part. YAML basics you need: indentation (spaces, never tabs) shows nesting, `- ` starts a list item, `key: value` is a mapping, `|` starts a multi-line text block, and `!Name` is a **tag** that Authentik evaluates (explained below).

**File: `blueprints/tasks-teams.yaml`**
```yaml
# yaml-language-server: $schema=https://goauthentik.io/blueprints/schema.json
# Tasks and Teams identity for Authentik 2026.8.7. Demo values only. Read from the worker's environment: see docker-compose.yml.
version: 1
metadata:
  name: Tasks and Teams identity
  labels:
    blueprints.goauthentik.io/description: "Groups, demo users, scope mappings, one public PKCE provider and the application for the Tasks and Teams capstones"
entries:
  # The default flows must exist before this file looks them up.
  - model: authentik_blueprints.metaapplyblueprint
    attrs:
      identifiers:
        name: Default - Provider authorization flow (implicit consent)
      required: false
  - model: authentik_blueprints.metaapplyblueprint
    attrs:
      identifiers:
        name: Default - Provider invalidation flow
      required: false
  # Groups: the source of the roles admin and member.
  - model: authentik_core.group
    id: group-admins
    identifiers:
      name: tasks-admins
    attrs:
      is_superuser: false
  - model: authentik_core.group
    id: group-members
    identifiers:
      name: tasks-members
    attrs:
      is_superuser: false
  # Scope mappings. The three tasks scopes add no claims; they only have to exist on the provider.
  - model: authentik_providers_oauth2.scopemapping
    id: scope-read
    identifiers:
      name: Tasks scope tasks:read
    attrs:
      scope_name: tasks:read
      description: Read teams, projects, tasks and comments
      expression: "return {}"
  - model: authentik_providers_oauth2.scopemapping
    id: scope-write
    identifiers:
      name: Tasks scope tasks:write
    attrs:
      scope_name: tasks:write
      description: Create and change teams, projects, tasks and comments
      expression: "return {}"
  - model: authentik_providers_oauth2.scopemapping
    id: scope-admin
    identifiers:
      name: Tasks scope tasks:admin
    attrs:
      scope_name: tasks:admin
      description: Administrative operations such as deleting teams and reading the audit log
      expression: "return {}"
  # The claims every backend relies on. Keycloak adds them through default client scopes;
  # Authentik has none, so they hang on the scope that every OpenID Connect client sends.
  - model: authentik_providers_oauth2.scopemapping
    id: scope-claims
    identifiers:
      name: Tasks claims (scope openid)
    attrs:
      scope_name: openid
      description: Your identity in Tasks and Teams
      expression: |
        role_for_group = {
            "tasks-admins": "admin",
            "tasks-members": "member",
        }
        roles = sorted({
            role_for_group[group.name]
            for group in request.user.groups.all()
            if group.name in role_for_group
        })
        return {
            "sub": request.user.attributes.get("tasks_user_id") or str(request.user.uuid),
            "aud": [provider.client_id, "tasks-api"],
            "azp": provider.client_id,
            "roles": roles,
            "realm_access": {"roles": roles},
        }
  # One public provider for the web, mobile and desktop clients (ADR-1).
  - model: authentik_providers_oauth2.oauth2provider
    id: provider
    identifiers:
      client_id: tasks-clients
    attrs:
      name: Tasks and Teams provider
      client_type: public
      authorization_flow: !Find [authentik_flows.flow, [slug, default-provider-authorization-implicit-consent]]
      invalidation_flow: !Find [authentik_flows.flow, [slug, default-provider-invalidation-flow]]
      signing_key: !Find [authentik_crypto.certificatekeypair, [name, authentik Self-signed Certificate]]
      grant_types: !If
        - !Env TASKS_SMOKE_ENABLED
        - [authorization_code, refresh_token, client_credentials]
        - [authorization_code, refresh_token]
      access_code_validity: minutes=1
      access_token_validity: minutes=5
      refresh_token_validity: hours=8
      include_claims_in_id_token: true
      sub_mode: user_uuid
      issuer_mode: per_provider
      property_mappings:
        - !Find [authentik_providers_oauth2.scopemapping, [managed, goauthentik.io/providers/oauth2/scope-profile]]
        - !Find [authentik_providers_oauth2.scopemapping, [managed, goauthentik.io/providers/oauth2/scope-email]]
        - !Find [authentik_providers_oauth2.scopemapping, [managed, goauthentik.io/providers/oauth2/scope-offline_access]]
        - !KeyOf scope-claims
        - !KeyOf scope-read
        - !KeyOf scope-write
        - !KeyOf scope-admin
      redirect_uris:
        - {matching_mode: strict, url: "http://localhost:4200/auth/callback", redirect_uri_type: authorization}
        - {matching_mode: strict, url: "http://localhost:5173/auth/callback", redirect_uri_type: authorization}
        - {matching_mode: strict, url: "com.code101.tasks:/oauth2redirect", redirect_uri_type: authorization}
        - {matching_mode: regex, url: 'http://127\.0\.0\.1:\d+/callback', redirect_uri_type: authorization}
        - {matching_mode: strict, url: "http://localhost:4200/login", redirect_uri_type: logout}
        - {matching_mode: strict, url: "http://localhost:5173/login", redirect_uri_type: logout}
        - {matching_mode: strict, url: "com.code101.tasks:/logout", redirect_uri_type: logout}
  - model: authentik_core.application
    id: app
    identifiers:
      slug: tasks-teams
    attrs:
      name: Tasks and Teams
      provider: !KeyOf provider
      policy_engine_mode: any
      meta_hide: true
  # Only the two groups may use the application (any one binding is enough).
  - model: authentik_policies.policybinding
    identifiers:
      target: !KeyOf app
      group: !KeyOf group-admins
      order: 0
    attrs:
      enabled: true
      negate: false
      timeout: 30
  - model: authentik_policies.policybinding
    identifiers:
      target: !KeyOf app
      group: !KeyOf group-members
      order: 1
    attrs:
      enabled: true
      negate: false
      timeout: 30
  # Demo users. state: created keeps a password you change later (ADR-7).
  - model: authentik_core.user
    state: created
    id: user-alice
    identifiers:
      username: alice
    attrs:
      name: Alice Admin
      email: alice@tasksteams.test
      is_active: true
      type: internal
      password: !Env TASKS_ALICE_PASSWORD
      groups:
        - !KeyOf group-admins
      attributes:
        tasks_user_id: a11ce000-0000-4000-8000-000000000001
  - model: authentik_core.user
    state: created
    id: user-bob
    identifiers:
      username: bob
    attrs:
      name: Bob Member
      email: bob@tasksteams.test
      is_active: true
      type: internal
      password: !Env TASKS_BOB_PASSWORD
      groups:
        - !KeyOf group-members
      attributes:
        tasks_user_id: b0b00000-0000-4000-8000-000000000002
  - model: authentik_core.user
    state: created
    id: user-carol
    identifiers:
      username: carol
    attrs:
      name: Carol Member
      email: carol@tasksteams.test
      is_active: true
      type: internal
      password: !Env TASKS_CAROL_PASSWORD
      groups:
        - !KeyOf group-members
      attributes:
        tasks_user_id: ca401000-0000-4000-8000-000000000003
  # App passwords for scripts/conformance_authentik.py. Only when the smoke grant is on and the keys exist.
  - model: authentik_core.token
    conditions:
      - !Condition [AND, !Env TASKS_SMOKE_ENABLED, !Env SMOKE_ALICE_APP_PASSWORD]
    identifiers:
      identifier: tasks-smoke-alice
    attrs:
      intent: app_password
      user: !KeyOf user-alice
      expiring: false
      description: "Smoke script only (demo). Delete it when TASKS_SMOKE_ENABLED is off."
      key: !Env SMOKE_ALICE_APP_PASSWORD
  - model: authentik_core.token
    conditions:
      - !Condition [AND, !Env TASKS_SMOKE_ENABLED, !Env SMOKE_BOB_APP_PASSWORD]
    identifiers:
      identifier: tasks-smoke-bob
    attrs:
      intent: app_password
      user: !KeyOf user-bob
      expiring: false
      description: "Smoke script only (demo). Delete it when TASKS_SMOKE_ENABLED is off."
      key: !Env SMOKE_BOB_APP_PASSWORD
```

**The frame.** Each entry has `model` (which kind of object, written `app.model`), optional `id` (a name other entries can refer to with `!KeyOf`), `identifiers` (how to **find** the object; if it does not exist it is created from identifiers plus attrs), `attrs` (the values to set; for `state: present`, the default, they overwrite manual changes on every apply) and optional `state` and `conditions`.

| Part of the file | What it does and why |
|------------------|----------------------|
| `# yaml-language-server: $schema=...` | A comment that tells editors with the YAML extension where the schema lives, so they can check field names |
| `version: 1`, `metadata.name` | The blueprint format version and the name shown in Customization, Blueprints. `labels` carry optional descriptions |
| two `metaapplyblueprint` entries | Blueprints are applied in no guaranteed order. These make sure the two default flows that the provider needs exist before the lookups below. `required: false` means "no error if that blueprint instance cannot be found" |
| groups `tasks-admins`, `tasks-members` | The source of roles. `is_superuser: false`: a group with that switch could change everything in Authentik, including the sign-in flows |
| scope mappings `tasks:read`, `tasks:write`, `tasks:admin` | `scope_name` is what a client puts in its `scope` parameter. `return {}` adds no claim. They exist so that Authentik **keeps** these names in the `scope` claim: a scope that no mapping of the provider defines is dropped |
| scope mapping `Tasks claims (scope openid)` | Python run for every token; see the next table |
| provider `tasks-clients` | `identifiers: client_id` is the key. `client_type: public`: no secret, PKCE for the code flow. `authorization_flow` implicit consent: our own apps need no "allow this app?" page. `invalidation_flow`: what sign-out from the app runs. `signing_key`: **required** for RS256; with no key Authentik signs with HS256 and the client secret and publishes no public key, so no backend could verify the token |
| `grant_types: !If ...` | `!If [condition, when true, when false]`. `!Env TASKS_SMOKE_ENABLED` is the worker's variable (read in `common.py` at the tag 2026.8.7: a variable that is missing or empty gives `None`, which is false; any other text, even `false`, is true). With the smoke grant on, `client_credentials` is added. Never `implicit`, `hybrid`, `password` or `device_code` |
| lifetimes | `access_token_validity: minutes=5` (default `hours=1`) matches Keycloak's 5 minutes; `refresh_token_validity: hours=8` (default `days=30`); `access_code_validity: minutes=1` for the authorization code |
| `include_claims_in_id_token: true` | Authentik builds the access token from the same data as the ID token, so the claims of the mappings appear in both only when this is on. **The backends read the access token** |
| `sub_mode: user_uuid`, `issuer_mode: per_provider` | `sub_mode` is the fallback; the mapping overrides `sub`. Per-provider issuer gives `http://localhost:9000/application/o/tasks-teams/` |
| `property_mappings` | Which scopes exist on this provider. `!Find [model, [field, value]]` returns the primary key of the object: here Authentik's own managed mappings for `profile`, `email` and `offline_access` (no refresh token without `offline_access`), then ours with `!KeyOf id` |
| `redirect_uris` | The exact addresses Authentik may send the browser back to. `strict` means identical text; `regex` means the **whole** address must match (`fullmatch`). The one regex covers the desktop apps, which pick a free loopback port at every start (RFC 8252): `http://127\.0\.0\.1:\d+/callback` (`\.` is a literal dot, `\d+` is one or more digits). `logout` entries are the addresses allowed after sign-out; the mobile one is new compared with the 101 lesson |
| application `tasks-teams` | `identifiers: slug` is the key and becomes part of the issuer. `provider: !KeyOf provider`. `meta_hide: true` keeps the tile off the dashboard (its launch address would be a guess) |
| two `policybinding` entries | Bind each group to the application: only members of the two groups may use it. The engine mode `any` means one match is enough |
| users | `state: created`: create once, never touch again. `password: !Env ...` sets the password from the worker's environment (only blueprints may set a plain password). `type: internal`. `groups: [ !KeyOf ... ]`. `attributes.tasks_user_id` holds the Keycloak user id that becomes the token's `sub` |
| two `token` entries | `intent: app_password`: a token that can be used as a password for non-interactive logins. `conditions: [ !Condition [AND, a, b] ]` makes the entry apply only when both the switch and the key are non-empty, so a missing key does not roll back the whole blueprint. `key: !Env ...` is the secret value |

The scope mapping, line by line:

| Code | Meaning |
|------|---------|
| `role_for_group = {...}` | Lookup table from Authentik group names to the role names the backends know |
| `roles = sorted({... for group in request.user.groups.all() if group.name in role_for_group})` | For each group of the signed-in user (`request.user`, direct groups only) that is in the table, take the role; a set removes duplicates; `sorted` gives a stable list. Alice gets `["admin"]`, bob and carol `["member"]`, a user in no matching group `[]` |
| `"sub": request.user.attributes.get("tasks_user_id") or str(request.user.uuid)` | The Keycloak user id when the user has the attribute, otherwise Authentik's own user UUID |
| `"aud": [provider.client_id, "tasks-api"]` | `provider` is the OAuth2 provider being used. The ID token must contain the client id (OpenID Connect rule); the backends need `tasks-api` |
| `"azp": provider.client_id` | "Authorized party". OpenID Connect asks for it when there are several audiences; Authentik adds it to access tokens itself, this adds it to the ID token as well |
| `"roles"`, `"realm_access": {"roles": roles}` | The flat claim and the Keycloak-shaped one that every backend already reads |
| `return {...}` | A scope mapping **must return a dictionary**; each key becomes a claim. Authentik merges the dictionaries of all mappings of the requested scopes into the token; keys that the mapping sets override Authentik's own `sub` and `aud` (read in `id_token.py` at the tag 2026.8.7, not run, not promised by the docs; see risk R-1; only `azp` is reset by Authentik in access tokens) |

### Step 5. Apply the blueprint
Recreate the worker so that it gets the new variables and the folder (the server and database stay as they are):

**Commands. Folder: `platform-authentik-lab`**
```text
docker compose -p platform-authentik up -d --wait
```
Typical output ends with the three containers `Healthy` (the worker line says `Recreated` or `Started`). The worker discovers the file within a short time and applies it. Check it in the admin interface (sign in as `akadmin`, `http://localhost:9000/if/admin/`): **Customization, Blueprints**. The instance `Tasks and Teams identity` should show the status **Successful**. If it shows an error, open it: the message names the entry and the field that Authentik rejected (R-2). You can also read the worker log:
```text
docker compose -p platform-authentik logs --tail 40 worker
```

### Step 6. Create `scripts/check_discovery.py`, predict, run
Every OpenID Connect server publishes a **discovery document**: one JSON file with its addresses. The **JWKS** is the list of public keys that verify token signatures.

**Predict.** Before you run the script, write down (a) the exact `issuer` value including its last character, (b) the `jwks_uri`, and (c) the signing algorithm of the ID tokens.

**File: `scripts/check_discovery.py`**
```python
#!/usr/bin/env python3
"""Check the discovery document and the keys of the Tasks and Teams application. Standard library only.

  python scripts/check_discovery.py [base_url] [slug]

Open Authentik as "localhost": the issuer is built from the address of the request,
and the backends expect http://localhost:9000/application/o/tasks-teams/ (with the last slash).
Exit code 0 when every check passes.
"""
import json
import sys
import urllib.error
import urllib.request

BASE_URL = (sys.argv[1] if len(sys.argv) > 1 else "http://localhost:9000").rstrip("/")
SLUG = sys.argv[2] if len(sys.argv) > 2 else "tasks-teams"
ISSUER = f"{BASE_URL}/application/o/{SLUG}/"
WANTED_SCOPES = {"tasks:read", "tasks:write", "tasks:admin", "offline_access"}


def get_json(url):
    with urllib.request.urlopen(url, timeout=10) as response:
        return json.load(response)


def main():
    url = f"{ISSUER}.well-known/openid-configuration"
    print(f"Discovery URL: {url}")
    try:
        doc = get_json(url)
        keys = get_json(doc["jwks_uri"])["keys"]
    except (urllib.error.URLError, KeyError, ValueError) as err:  # no answer, 404 before the blueprint is applied, bad JSON
        print(f"FAIL discovery or keys could not be read: {err}")
        return 1
    checks = [
        (doc.get("issuer") == ISSUER, f"issuer is {ISSUER}", f"issuer is {doc.get('issuer')}, expected {ISSUER}"),
        (doc.get("id_token_signing_alg_values_supported") == ["RS256"], "id tokens are signed with RS256",
         f"signing algorithms are {doc.get('id_token_signing_alg_values_supported')}"),
        ("S256" in doc.get("code_challenge_methods_supported", []), "PKCE method S256 is offered",
         "S256 is not offered"),
        (WANTED_SCOPES <= set(doc.get("scopes_supported", [])), "scopes tasks:read tasks:write tasks:admin offline_access are offered",
         f"missing scopes: {sorted(WANTED_SCOPES - set(doc.get('scopes_supported', [])))}"),
        (any(key.get("kty") == "RSA" for key in keys), "the key list has an RSA key", "no RSA key in the key list"),
    ]
    for ok, good, bad in checks:
        print(f"OK   {good}" if ok else f"FAIL {bad}")
    failed = sum(1 for ok, _, _ in checks if not ok)
    print(f"{len(checks) - failed} passed, {failed} failed")
    return 0 if failed == 0 else 1


if __name__ == "__main__":
    sys.exit(main())
```
How it works: the issuer is built as `<base>/application/o/<slug>/` (the slash at the end is part of it). `get_json` downloads and parses. The `checks` list holds, for each check, a condition, the text to print when it passes and the text when it fails. `HTTPError` is a kind of `URLError`, so a 404 (blueprint not yet applied) is caught and reported. Why `localhost` and not `127.0.0.1`? Authentik builds the issuer from the address you used, so `127.0.0.1` would produce a different issuer.

**Commands. Folder: `platform-authentik-lab`**
```text
python scripts/check_discovery.py
```
Expected output (derived from the code and the discovery layout, not captured):
```text
Discovery URL: http://localhost:9000/application/o/tasks-teams/.well-known/openid-configuration
OK   issuer is http://localhost:9000/application/o/tasks-teams/
OK   id tokens are signed with RS256
OK   PKCE method S256 is offered
OK   scopes tasks:read tasks:write tasks:admin offline_access are offered
OK   the key list has an RSA key
5 passed, 0 failed
```
Compare with your prediction. Notice the **trailing slash** of the issuer and that PKCE `S256` is offered (the document also offers `plain`; the clients of this course never use it).

### Step 7. Sign in as alice and try a redirect address
Open a **private (incognito) window**, so that your `akadmin` session in the normal window stays untouched. Go to `http://localhost:9000/` and sign in as `alice` with `alice-local-fake`. Expected result: Authentik's user interface for alice; the dashboard is empty because the application is hidden (`meta_hide`). Sign out and repeat as `bob` with `bob-local-fake`.

Now play a client. This address is one line; `%3A` and `%2F` are escaped `:` and `/`. It uses the public PKCE example pair of RFC 7636 Appendix B, fine for practice (a real app makes a new random verifier every time):
```text
http://localhost:9000/application/o/authorize/?client_id=tasks-clients&redirect_uri=http%3A%2F%2Flocalhost%3A5173%2Fauth%2Fcallback&response_type=code&scope=openid%20profile%20offline_access%20tasks%3Aread%20tasks%3Awrite&state=k3J9xQ&code_challenge=E9Melhoa2OwvFrEMTJguCHaoeK1t8URWbuGJSstw-cM&code_challenge_method=S256
```
Sign in as alice. The browser is sent to `http://localhost:5173/auth/callback?code=...&state=k3J9xQ`. Nothing listens there yet, so the browser shows a connection error: that is expected, and the address bar proves that the registered redirect worked. Now change only the path to `%2Fother` (so the address is `redirect_uri=http%3A%2F%2Flocalhost%3A5173%2Fother`) and open it again. **Predict:** what happens? Authentik refuses and shows an error page about the redirect address instead of redirecting (the exact wording depends on the version). Strict matching means a one-character difference is a different address.

### Step 8. Watch a re-apply (optional, 5 minutes)
Edit the blueprint: change `access_token_validity: minutes=5` to `minutes=10`, save, and look at Customization, Blueprints after about a minute: the instance was applied again (the worker watches the folder). Change it back. Users are not touched by re-applying because they are `state: created`: to see that, change alice's password in the admin interface (Directory, Users, alice, Set password), save the blueprint again, and sign in with the **new** password.

## Run it
After Step 1 and Step 2, with the blueprint in place:
```text
python scripts/make_env.py
docker compose -p platform-authentik up -d --wait
python scripts/check_discovery.py
```
Expected: `kept .env, added 4 missing setting(s)` the first time, and five `OK` lines followed by `5 passed, 0 failed`.

If you start from the unzipped pack (the `code` folder has no `.env` yet), the first command writes a fresh file and you can also look at the health of the server. Expected output (typical; not yet run):
```text
wrote .env with 4 generated secrets
```
```text
python scripts/check_stack.py
```
```text
live  http://127.0.0.1:9000/-/health/live/ 200
ready http://127.0.0.1:9000/-/health/ready/ 200
```

## How it works
```mermaid
sequenceDiagram
    autonumber
    participant F as blueprints/tasks-teams.yaml
    participant W as worker
    participant D as PostgreSQL
    participant S as server
    F->>W: file appears or changes in /blueprints/custom
    W->>W: read YAML, resolve tags (!Env, !Find, !KeyOf, !If)
    W->>D: one transaction: groups, mappings, provider, application, bindings, users, tokens
    Note over W,D: any bad entry rolls everything back
    S->>D: later, on a token request: read the provider and run the mappings
```
The blueprint is applied in **one transaction**: either all entries are created or none, and the instance shows the error. When a client asks for a token, the **server** (not the worker) runs the scope mappings of the scopes that were requested and merges the dictionaries into the token.

Misconception: "the blueprint file is only a starting point, I can edit everything in the admin interface afterwards." For `state: present` objects the next apply overwrites your manual change to the fields listed in `attrs`. That is the point of configuration as code; make changes in the file. Users are the exception on purpose (`created`).

## Try it
**Rung 1, guided.** The blueprint's claim logic is plain Python. Copy `exercise/starter/claims_for.py` into a folder of your own (for example `try02`) and finish the two functions. No Docker needed.

**File: `exercise/starter/claims_for.py`**
```python
"""Exercise 2: the claims logic of the blueprint, as plain Python (no Docker needed).

The scope mapping "Tasks claims (scope openid)" turns a user into claims. Finish the two functions.
Run it:  python claims_for.py
"""
ROLE_FOR_GROUP = {"tasks-admins": "admin", "tasks-members": "member"}

USERS = {
    "alice": {"groups": ["tasks-admins"], "attributes": {"tasks_user_id": "a11ce000-0000-4000-8000-000000000001"},
              "uuid": "11111111-1111-4111-8111-111111111111"},
    "bob": {"groups": ["tasks-members"], "attributes": {"tasks_user_id": "b0b00000-0000-4000-8000-000000000002"},
            "uuid": "22222222-2222-4222-8222-222222222222"},
    "dave": {"groups": ["tasks-members", "book-club"], "attributes": {},
             "uuid": "44444444-4444-4444-8444-444444444444"},
    "erin": {"groups": ["book-club"], "attributes": {},
             "uuid": "55555555-5555-4555-8555-555555555555"},
}


def roles_for(groups):
    """Return the sorted list of roles for the group names; groups without a role are ignored."""
    # TODO 1: look every group name up in ROLE_FOR_GROUP, keep the ones that exist, remove duplicates, sort.
    return []


def subject_for(user):
    """Return the value of the sub claim: attributes.tasks_user_id when it is set, otherwise the user UUID."""
    # TODO 2: use the attribute when it is present and not empty, otherwise the uuid.
    return ""


for name, user in USERS.items():
    print(f"{name} roles={roles_for(user['groups'])} sub={subject_for(user)}")
```
Expected output when you are done:
```text
alice roles=['admin'] sub=a11ce000-0000-4000-8000-000000000001
bob roles=['member'] sub=b0b00000-0000-4000-8000-000000000002
dave roles=['member'] sub=44444444-4444-4444-8444-444444444444
erin roles=[] sub=55555555-5555-4555-8555-555555555555
```
**Rung 2, change.** Add a fourth demo user `dave` (a member, e-mail `dave@tasksteams.test`, password from a new variable `TASKS_DAVE_PASSWORD`) to `blueprints/tasks-teams.yaml` and to `.env.example`, pass the variable to the worker, apply, and sign in as dave. Goal: dave can sign in and `inspect_token`-style claims (chapter 03) would show `member`. Do not copy an existing user block blindly: decide which `tasks_user_id` dave gets and why a made-up UUID is acceptable for a new user.

**Rung 3, stretch.** The mapping falls back to Authentik's user UUID when `tasks_user_id` is missing. Is that safe? Argue for or against making the attribute mandatory (for example by returning no `sub` override and letting the backend reject), and name one failure each choice causes.

<details><summary>Solution of rung 1</summary>

**File: `exercise/solution/claims_for.py`**
```python
"""Exercise 2: the claims logic of the blueprint, as plain Python (no Docker needed).

Solution. Run it:  python claims_for.py
"""
ROLE_FOR_GROUP = {"tasks-admins": "admin", "tasks-members": "member"}

USERS = {
    "alice": {"groups": ["tasks-admins"], "attributes": {"tasks_user_id": "a11ce000-0000-4000-8000-000000000001"},
              "uuid": "11111111-1111-4111-8111-111111111111"},
    "bob": {"groups": ["tasks-members"], "attributes": {"tasks_user_id": "b0b00000-0000-4000-8000-000000000002"},
            "uuid": "22222222-2222-4222-8222-222222222222"},
    "dave": {"groups": ["tasks-members", "book-club"], "attributes": {},
             "uuid": "44444444-4444-4444-8444-444444444444"},
    "erin": {"groups": ["book-club"], "attributes": {},
             "uuid": "55555555-5555-4555-8555-555555555555"},
}


def roles_for(groups):
    """Return the sorted list of roles for the group names; groups without a role are ignored."""
    return sorted({ROLE_FOR_GROUP[group] for group in groups if group in ROLE_FOR_GROUP})


def subject_for(user):
    """Return the value of the sub claim: attributes.tasks_user_id when it is set, otherwise the user UUID."""
    return user["attributes"].get("tasks_user_id") or user["uuid"]


for name, user in USERS.items():
    print(f"{name} roles={roles_for(user['groups'])} sub={subject_for(user)}")
```
Rung 3 discussion: a silent fallback keeps a new user working but creates a `users` row with an id that is not in any seed or Keycloak record, so a later migration cannot match it. Making the attribute mandatory fails loudly, but every new user then needs the attribute before first sign-in.
</details>

## Check yourself
1. Which entry makes a missing smoke key harmless instead of rolling back the blueprint? <details><summary>Answer</summary>The `conditions` list of the token entries: `!Condition [AND, !Env TASKS_SMOKE_ENABLED, !Env SMOKE_ALICE_APP_PASSWORD]` skips the entry unless both are non-empty.</details>
2. Predict: bob's access token, which values do `roles` and `realm_access.roles` have? <details><summary>Answer</summary>Both `["member"]`: bob is in `tasks-members` only.</details>
3. Why is the signing key required on the provider? <details><summary>Answer</summary>Without it Authentik signs with HS256 and the client secret and publishes no public key, so a backend cannot verify RS256 signatures from the JWKS.</details>
4. Why does the redirect address `http://localhost:5173/auth/callback/` (extra slash) fail? <details><summary>Answer</summary>`strict` matching means identical text; only the regular expression entry matches by pattern, and it is limited to `127.0.0.1` loopback addresses.</details>
5. Why are users `state: created` while groups and the provider are `present`? <details><summary>Answer</summary>A re-apply of `present` entries overwrites their attributes; for users that would reset passwords. Structure should always match the file; people should not.</details>

## Common mistakes
| Symptom or message | Cause | Fix |
|---|---|---|
| `required variable TASKS_ALICE_PASSWORD is missing a value: run scripts/make_env.py to add the missing settings` (typical message) | `.env` has no demo settings yet | Replace `.env.example` (Step 1) and run `python scripts/make_env.py` |
| The blueprint instance is missing from Customization, Blueprints | The folder is not mounted (typo in `volumes`), or the file is not directly in `blueprints/`, or the worker was not recreated | Check `./blueprints:/blueprints/custom:ro`, run `docker compose -p platform-authentik up -d`, wait a minute |
| The instance shows an error | A field name or value was rejected; the whole file was rolled back (typical) | Read the message, fix the named entry, save; it is applied again by itself |
| `check_discovery.py` prints `FAIL discovery or keys could not be read: HTTP Error 404: Not Found` (typical) | The blueprint is not applied yet, or the slug differs | Wait and repeat; check Customization, Blueprints |
| `FAIL issuer is http://127.0.0.1:9000/...` | You passed `127.0.0.1` as the base URL | Use `http://localhost:9000` |
| Sign-in as alice says the username or password is wrong | The user was created in an earlier run with another password, and `created` never updates it | Set the password in the admin interface, or start fresh with `down -v` |
| YAML error mentioning tabs or indentation | A tab character or a mis-aligned line | Use spaces only; keep the nesting of the listing |

## Best practice
Keep identity configuration in one reviewed file, apply it automatically, never put real secrets in it (read them with `!Env`), and use `state: created` for objects that people change later. Source: Authentik, Blueprints https://docs.goauthentik.io/customize/blueprints/ and file structure https://docs.goauthentik.io/customize/blueprints/v1/structure/

## Going further
- The platform twin of this chapter is [03 Identity with Keycloak](../../../platform/tutorials/phase-3-identity/03-keycloak-identity.md) (the realm file).
- The OAuth 2.0 provider page of the Authentik docs explains issuer mode, redirect URIs and grant types: https://docs.goauthentik.io/add-secure-apps/providers/oauth2/
- Next, the same tokens meet the backends.

## Summary
- You read a complete blueprint and explained groups, scope mappings, the public provider, the application, the bindings, the users and the app passwords.
- You predicted the claims of a token from the mapping alone, including `sub`, `aud`, `azp` and the roles.
- You mounted the blueprint into the worker, applied it and proved the discovery document and the keys with a script.
- You explained why one provider with the client id `tasks-clients` serves every client, and how that differs from the Keycloak realm.

## Next lesson
03. Backend switch and conformance: point each backend at Authentik with environment variables only, inspect a real token, and run the unchanged 18 conformance checks.
