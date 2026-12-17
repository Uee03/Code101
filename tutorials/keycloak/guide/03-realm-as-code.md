---
title: "Guide 03: Configure Keycloak as code (realm import and export, kcadm, Terraform, Operator)"
verified: not yet run
updated: 2026-12-11
---

# Guide 03: Realm as code

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

Back to the [guide](../GUIDE.md). Previous: [02 HTTPS and proxy](02-https-and-proxy.md). Sources: the Keycloak server guides *Importing and exporting realms*, *Running Keycloak in a container* and *Bootstrapping and recovering an admin account*; the Server Administration chapter *Admin CLI* and "Master realm access control" (26.8.2 source); the *Upgrading* guide (migration changes of 26.8.2); the Operator guides *Automating a realm import* and *Basic deployment*; and for Terraform the provider's README and resource pages (read 2026-12-11). This page is the counterpart of the Authentik guide's [blueprints page](../../authentik/guide/03-blueprints.md). The example is a made-up project `myapp`; rename it.

The guided lesson and the platform capstone create the same kind of objects by clicking or by importing one JSON file ([capstone chapter](../../../capstones/platform/tutorials/phase-3-identity/03-keycloak-identity.md)). This page shows every route to keep a realm in files.

## 1. What "as code" means in Keycloak (and how it differs from blueprints)

Authentik's blueprints are a **reconciler**: a YAML file is applied atomically, re-applied when it changes, and the objects it lists stay owned by the file. Keycloak has no built-in reconciler. What it has:

| Mechanism | What it does | Re-applies on change? |
|---|---|---|
| **Realm import at start** (`--import-realm`) | Reads `*.json` realm files from `data/import` while the server starts and **creates** realms. | **No.** If the realm already exists, the import is skipped. |
| **`kc.sh import`** | A command that imports realm files into the database, with the server stopped. | Overwrites existing realms by default (`--override true`). |
| **Partial import** (admin console or `kcadm.sh create partialImport`) | Adds resources to an existing, running realm; the choice for duplicates is `FAIL`, `SKIP` or `OVERWRITE`. | Only when you run it. |
| **`kcadm.sh`** | The Admin CLI: scripted create, read, update and delete calls to the Admin REST API. | Whatever your script does (write it idempotent). |
| **Terraform provider** | Declares realm objects; `terraform apply` creates, updates and deletes to match, and detects drift. | **Yes**, on every apply. The closest thing to blueprints. |
| **Operator `KeycloakRealmImport`** | The Kubernetes custom resource for a realm import. | **No:** "only supports creation of new realms and does not update or delete those". |

Consequence for how you work: a realm JSON file is a **seed**, not a source of truth you can keep editing and re-applying. To keep one authoritative description that is re-applied, use Terraform (section 8) or an idempotent `kcadm.sh` script (section 7), and use the JSON import for the first creation of a realm and for tests. A setting that Terraform owns is overwritten at the next apply when someone changes it in the admin console, exactly like a blueprint attribute.

## 2. Choose a tool

| I want to | Use |
|---|---|
| Start a **fresh dev or test** Keycloak with a known realm | `--import-realm` with a file in `data/import` (section 4) |
| Move a realm, with users, from one server to another | `kc.sh export` then `kc.sh import` (sections 5 and 6) |
| Add clients or roles to a running realm from a file | Partial import in the admin console, or `kcadm.sh create partialImport` (section 5) |
| Script a few operations in CI or a deploy step | `kcadm.sh` (section 7) |
| Keep realm configuration in Git and re-apply it | Terraform (section 8) |
| Do the import on Kubernetes | `KeycloakRealmImport` (section 9) |
| Back up Keycloak | The **database** ([01, section G](01-install.md#g-backup-and-restore)); a realm export is not a backup mechanism per the docs |

## 3. A complete realm file

The file name matters: the docs say a realm file used for import from a directory or at startup must be named `<realm name>-realm.json` (and user files `<realm-name>-users-<n>.json`). Our realm is `myapp`, so the file is `myapp-realm.json`. JSON cannot have comments, so the explanation follows in a table. The platform capstone's `realm-tasksteams.json` is a larger, verified file in the same format; this one is smaller.

**Folder: `~/keycloak-guide-dev/import`** (the dev lab of [01, A1](01-install.md#a1-the-dev-lab-one-container-development-mode)). **File: `import/myapp-realm.json`**

```json
{
  "realm": "myapp",
  "displayName": "My App",
  "enabled": true,
  "sslRequired": "external",
  "registrationAllowed": false,
  "resetPasswordAllowed": false,
  "loginWithEmailAllowed": true,
  "duplicateEmailsAllowed": false,
  "bruteForceProtected": true,
  "accessTokenLifespan": 300,
  "ssoSessionIdleTimeout": 1800,
  "ssoSessionMaxLifespan": 36000,
  "revokeRefreshToken": true,
  "refreshTokenMaxReuse": 0,
  "eventsEnabled": true,
  "eventsListeners": ["jboss-logging"],
  "roles": {
    "realm": [
      { "name": "app-admin", "description": "Administers the application" },
      { "name": "app-user", "description": "Uses the application" }
    ]
  },
  "groups": [
    { "name": "staff", "path": "/staff", "realmRoles": ["app-user"] }
  ],
  "clients": [
    {
      "clientId": "myapp-web",
      "name": "My App web client (single-page app)",
      "enabled": true,
      "protocol": "openid-connect",
      "publicClient": true,
      "standardFlowEnabled": true,
      "implicitFlowEnabled": false,
      "directAccessGrantsEnabled": false,
      "serviceAccountsEnabled": false,
      "redirectUris": ["https://app.example.com/*", "http://localhost:4200/*"],
      "webOrigins": ["https://app.example.com", "http://localhost:4200"],
      "attributes": {
        "pkce.code.challenge.method": "S256",
        "post.logout.redirect.uris": "https://app.example.com/*##http://localhost:4200/*"
      },
      "protocolMappers": [
        {
          "name": "myapp-api-audience",
          "protocol": "openid-connect",
          "protocolMapper": "oidc-audience-mapper",
          "consentRequired": false,
          "config": {
            "included.client.audience": "myapp-api",
            "id.token.claim": "false",
            "access.token.claim": "true",
            "introspection.token.claim": "true"
          }
        }
      ]
    },
    {
      "clientId": "myapp-api",
      "name": "My App API (resource server)",
      "description": "Only the audience of access tokens. The API validates tokens; it never logs in with this client.",
      "enabled": true,
      "protocol": "openid-connect",
      "publicClient": false,
      "standardFlowEnabled": false,
      "implicitFlowEnabled": false,
      "directAccessGrantsEnabled": false,
      "serviceAccountsEnabled": false,
      "fullScopeAllowed": false
    },
    {
      "clientId": "myapp-worker",
      "name": "My App background worker (client credentials)",
      "enabled": true,
      "protocol": "openid-connect",
      "publicClient": false,
      "clientAuthenticatorType": "client-secret",
      "secret": "${MYAPP_WORKER_SECRET}",
      "standardFlowEnabled": false,
      "implicitFlowEnabled": false,
      "directAccessGrantsEnabled": false,
      "serviceAccountsEnabled": true
    }
  ],
  "users": [
    {
      "username": "alice",
      "email": "alice@myapp.test",
      "emailVerified": true,
      "firstName": "Alice",
      "lastName": "Example",
      "enabled": true,
      "credentials": [{ "type": "password", "value": "${MYAPP_TEST_PASSWORD}", "temporary": false }],
      "realmRoles": ["app-admin"],
      "groups": ["/staff"]
    }
  ]
}
```

| Part | Meaning |
|---|---|
| `"realm": "myapp"` | The realm name: it is part of every endpoint and of the issuer (`.../realms/myapp`). It must match the file name `myapp-realm.json`. |
| `displayName`, `enabled` | Cosmetic name; a disabled realm refuses all logins. |
| `sslRequired: "external"` | HTTPS is required for clients that connect from outside private networks; the capstone's realm sets the same value. Allowed values (provider docs): `none`, `external`, `all`. |
| `registrationAllowed`, `resetPasswordAllowed`, `loginWithEmailAllowed`, `duplicateEmailsAllowed` | Login-page features. Registration and reset are off here (turn on reset when mail is set up). Duplicate e-mails must be false when login with e-mail is on. |
| `bruteForceProtected: true` | Locks accounts temporarily after repeated failures (default thresholds; the capstone sets them explicitly). |
| `accessTokenLifespan: 300` | Access tokens live 5 minutes (seconds in the file). |
| `ssoSessionIdleTimeout`, `ssoSessionMaxLifespan` | A browser session ends after 30 minutes idle or 10 hours at most. |
| `revokeRefreshToken: true`, `refreshTokenMaxReuse: 0` | Refresh-token rotation: each refresh token can be used once. |
| `eventsEnabled`, `eventsListeners: ["jboss-logging"]` | Stores login events and writes them to the server log. |
| `roles.realm` | Two realm roles. They appear in access tokens in `realm_access.roles` through the built-in `roles` scope. |
| `groups` | A group `staff` that carries the role `app-user`; members inherit it. |
| client `myapp-web` | A **public** client (a single-page app: no secret) using the authorization-code flow with **PKCE `S256`** (the attribute `pkce.code.challenge.method`). `redirectUris` list exactly where Keycloak may send users back (a trailing `*` wildcard is allowed; `https://app.example.com/*`); `webOrigins` are the allowed CORS origins. `post.logout.redirect.uris` holds several values separated by `##`. Direct access grants and implicit flow are off. |
| `protocolMappers` of `myapp-web` | An audience mapper on the client: tokens issued to the web client get `myapp-api` in `aud`, which is what the API checks ([04b](04b-apis-and-server-apps.md)). A client-level mapper avoids defining a realm-level client scope here (see the note below). |
| client `myapp-api` | A client that only exists to be an **audience**: no login flows, `fullScopeAllowed: false`. The same pattern as `tasks-api` in the capstone. |
| client `myapp-worker` | A **confidential** client with a service account (`serviceAccountsEnabled`): the client-credentials grant for a background job. Its `secret` is a placeholder (next row). |
| `"${MYAPP_WORKER_SECRET}"`, `"${MYAPP_TEST_PASSWORD}"` | **Placeholders**: Keycloak replaces `${NAME}` in any realm file with the environment variable `NAME` at import. This keeps secrets out of Git. The docs warn: "There are currently no restrictions on what environment variables may be referenced", so never accept a realm file from someone you do not trust, and a literal `${` in a value is read as a placeholder. If a variable is missing I did not read what happens (check the log after import). |
| `users` | A test user only for the lab. **Do not ship users or passwords in a production realm file**: create people through registration, federation or your own process. |

**Client scopes.** This file has no `clientScopes` key and the clients do not list `defaultClientScopes`. My understanding of the import code is that a realm without that key gets the built-in scopes (`profile`, `email`, `roles`, `web-origins` and others) and that clients without the lists get the realm defaults. **That is not stated in the docs I read, so check it after the first import** (admin console: realm `myapp`, **Client scopes**, and a decoded token with `realm_access.roles`). The reverse also matters: if you add a `clientScopes` array of your own, list every scope your clients need, built-ins included, as the capstone's file does (all four of its clients rely on `basic`, `profile`, `email`, `roles` and `web-origins` defined there).

## 4. Import at start (`--import-realm`)

Facts (import and export guide): `start --import-realm` makes the server read "any realm configuration file from the `data/import` directory"; only regular files with the `.json` extension are read, **sub-directories are ignored**; in the container image the directory is `/opt/keycloak/data/import`. The server "will not fully start until the imports are complete". **If a realm already exists, the import of that realm is skipped** ("to avoid re-creating realms and potentially lose state between server restarts"); to re-create realms run the `import` command first. The container guide adds that this "may only make sense to do in Dev mode".

Add the file to the dev lab of 01 without editing its `compose.yaml`: Compose merges a file named `compose.override.yaml` automatically. **File: `compose.override.yaml`**

```yaml
services:
  keycloak:
    command: ["start-dev", "--import-realm"]
    environment:
      MYAPP_WORKER_SECRET: ${MYAPP_WORKER_SECRET:?run the .env step first}
      MYAPP_TEST_PASSWORD: ${MYAPP_TEST_PASSWORD:?run the .env step first}
    volumes:
      - ./import:/opt/keycloak/data/import:ro
```

| Line | Meaning |
|---|---|
| `command: ["start-dev", "--import-realm"]` | Replaces the command of the base file (a list is replaced, not merged). For the production stack the command is `["start", "--optimized", "--import-realm"]`. |
| `environment` | The two variables the realm file refers to. Compose adds them to the base file's variables. |
| `volumes: ./import:/opt/keycloak/data/import:ro` | Mounts the folder with `myapp-realm.json` read-only at the import directory. It is added next to the named volume `kc_data` of the base file. |

Add the two secrets to `.env` (once; `New-HexSecret` is the function from 01, A1):

```powershell
Add-Content -Path .env -Value "MYAPP_WORKER_SECRET=$(New-HexSecret 24)", "MYAPP_TEST_PASSWORD=$(New-HexSecret 12)" -Encoding ascii
```

```bash
printf '%s\n' "MYAPP_WORKER_SECRET=$(openssl rand -hex 24)" "MYAPP_TEST_PASSWORD=$(openssl rand -hex 12)" >> .env
```

Start and check:

```text
docker compose config -q
docker compose up -d
docker compose logs --tail 30 keycloak
```

Expect, among the lines, a message that the realm `myapp` was imported (typical wording, not captured), then the usual startup line. Open `http://localhost:8080/realms/myapp/.well-known/openid-configuration`: JSON with `"issuer":"http://localhost:8080/realms/myapp"`. Sign in to the account console as `alice` with the password from `.env` at `http://localhost:8080/realms/myapp/account`.

**Re-import after a change:** because the realm now exists, editing the file does nothing on the next start. Throw the lab away (`docker compose down -v`, which deletes the data volume) or delete the realm in the admin console, then start again. That is a feature of the dev loop: a clean realm from the file, every time.

## 5. The `import` command, and partial import

**The command** (guide): `import` and `export` "are server launches that perform the import or export, then exit before bringing up the full server". They are not meant to run next to a running server (port and other conflicts). `kc.sh import` **overrides** existing realms by default (`--override true`), and "it is required that all Keycloak nodes are stopped prior to using the import command with the override option", because the command does not attach to the cache cluster and the other nodes would then keep inconsistent caches. The guide's advice: instead of overwriting, delete the realm through the Admin API first. The options: `--dir <dir>` (a folder of files named by the convention above) or `--file <file>`, and `--override false` to skip realms that exist. With the production stack's image, from its folder, with the exported folder `export` next to the Compose file:

```powershell
docker compose stop keycloak
docker compose run --rm -v "${PWD}/export:/import:ro" keycloak import --dir /import --override false --optimized
docker compose start keycloak
```

```bash
docker compose stop keycloak
docker compose run --rm -v "$PWD/export:/import:ro" keycloak import --dir /import --override false --optimized
docker compose start keycloak
```

`run` starts a one-off container from the `keycloak` service (so the database variables are set); `-v` mounts your files read-only; everything after the service name goes to `kc.sh`, which is the image's entry point. `--optimized` skips the build check as for `start`. Not run; mounting a host folder from Windows PowerShell depends on the file sharing of Docker Desktop.

**Partial import** adds to a running realm. Admin console: realm settings, **Action** menu, **Partial import**, pick the file, choose which resources to import (the file can be an admin-console export or a full CLI export; users in it are offered too), and decide what happens to resources that already exist: **Fail import**, **Skip** or **Overwrite** (guide). The same from the command line (Admin CLI chapter):

```text
kcadm.sh create realms -s realm=myapp2 -s enabled=true
kcadm.sh create partialImport -r myapp2 -s ifResourceExists=SKIP -o -f myapp-realm.json
```

The first line creates an empty realm (the docs: "If the realm does not yet exist, create it first"); the second imports the file's resources into it. `ifResourceExists` is `FAIL`, `SKIP` or `OVERWRITE`; `-o` prints the result; `-f` reads the file. Placeholders in the file are **not** resolved by this route as far as I can tell (the docs mention placeholders only for the realm import files); substitute them before sending.

## 6. Export: what you get, what you do not

**CLI export** (server stopped):

```text
bin/kc.sh export --dir ./export --users different_files --users-per-file 100
bin/kc.sh export --file ./myapp-realm.json --realm myapp
```

| Option | Meaning |
|---|---|
| `--dir <dir>` | One file per realm, plus user files. Use this above 50,000 users: a single file "can produce large files which may run the export / import process out of memory". |
| `--file <file>` | All exported realms in one file. |
| `--realm <name>` | Export one realm; without it every realm is exported. |
| `--users <strategy>` | `different_files` (default; user files of `--users-per-file`, default 50), `skip`, `realm_file` (users in the realm file) or `same_file` (all users in one file). |

The production-stack version with `docker compose run` is in [01, section G](01-install.md#g-backup-and-restore).

**Admin console export** (works while the server runs): realm settings, **Action** menu, **Partial export**, choose which resources, **Export**. The file is always named `realm-export.json`. The guide lists what to know:

- It exports the realm settings and, if you tick them, clients, roles and groups. **Users cannot be exported this way.**
- **"All sensitive values like passwords and client secrets will be masked with `*` symbols."** Importing such a file gives clients with a masked secret: set real secrets afterwards (or use placeholders).
- It is "not suitable for backups or data transfer between servers. Only CLI exports are suitable". It can make the server unresponsive for a while on big realms.

**Not exported by either route** (guide): user and admin events, persisted sessions, workflow state and revoked tokens. Consistency of a CLI export is guaranteed only with all nodes stopped.

**A workable authoring loop:** build the realm in the admin console of a throwaway Keycloak, run a **CLI export** of that realm to a file, clean it by hand (remove ids you do not want, replace secrets with `${PLACEHOLDERS}`, delete test users), commit it, and use it as the seed with `--import-realm`. Whatever tool you use to clean it, review the diff of every change.

## 7. `kcadm.sh`: the Admin CLI

`kcadm.sh` (Windows: `kcadm.bat`) lives in `bin/` of the distribution and of the image (`/opt/keycloak/bin/kcadm.sh`). It "makes HTTP requests to Admin REST endpoints": `create`, `get`, `update` and `delete` map to POST, GET, PUT and DELETE on `<server>/admin/realms/<realm>/<endpoint>`.

Facts (Admin CLI chapter):

- Log in with `kcadm.sh config credentials --server <url> --realm master --user <name>` (a user) or `--client <id>` with a secret (a service account). The session (access and refresh tokens) is kept in `~/.keycloak/kcadm.config` in the container; "ensure the configuration file is invisible to other users". With `--no-config` every call authenticates on its own and nothing is saved.
- Do not pass the password as an option: omit `--password` and you are prompted, or set the environment variable **`KC_CLI_PASSWORD`**. The chapter calls passwords on the command line "generally not recommended".
- `-r <realm>` targets a realm other than the login realm. `-s name=value` sets an attribute (the value is parsed as JSON if it can be, else sent as text), `-f file` (or `-f -` for standard input) sends a JSON document, `-o` prints the result, `-i` prints only the id of a created object, `--fields` and `--format csv --noquotes` shape the output, `-q key=value` filters. `update` first reads the object and merges your attributes into it; `-n` skips that read.
- The account you log in with needs Admin API permission: the `admin` realm role of `master`, or `realm-admin` of the `realm-management` client for one realm. **In 26.8.2 a token for the Admin REST API must also carry the `kc-admin-api` scope**; the built-in clients `admin-cli` and `security-admin-console` have it, **your own service-account client needs it assigned** ([01, section F](01-install.md#f-upgrade)).

**An idempotent script** for the same realm as section 3 (it creates what is missing, then re-applies the settings that must not drift). It runs **inside the container**, where `http://localhost:8080` is the plain-HTTP port of both stacks in 01.

**File: `myapp-setup.sh`**

```bash
#!/usr/bin/env bash
set -euo pipefail

KCADM=/opt/keycloak/bin/kcadm.sh
REALM=myapp

"$KCADM" config credentials --server http://localhost:8080 --realm master --user "$KC_ADMIN_USER"

if ! "$KCADM" get "realms/$REALM" --fields realm > /dev/null 2>&1; then
  "$KCADM" create realms -s "realm=$REALM" -s enabled=true
fi

for ROLE in app-admin app-user; do
  if ! "$KCADM" get "roles/$ROLE" -r "$REALM" --fields name > /dev/null 2>&1; then
    "$KCADM" create roles -r "$REALM" -s "name=$ROLE"
  fi
done

CID=$("$KCADM" get clients -r "$REALM" -q clientId=myapp-web --fields id --format csv --noquotes)
if [ -z "$CID" ]; then
  CID=$("$KCADM" create clients -r "$REALM" \
    -s clientId=myapp-web -s enabled=true -s publicClient=true \
    -s standardFlowEnabled=true -s directAccessGrantsEnabled=false \
    -s 'attributes={"pkce.code.challenge.method":"S256"}' \
    -i)
fi

"$KCADM" update "clients/$CID" -r "$REALM" \
  -s 'redirectUris=["https://app.example.com/*"]' \
  -s 'webOrigins=["https://app.example.com"]'

echo "myapp-web client id: $CID"
```

| Line | Meaning |
|---|---|
| `set -euo pipefail` | Stop at the first failing command, on unset variables and in failing pipes. |
| `config credentials ... --user "$KC_ADMIN_USER"` | Opens a session as your permanent admin. No password option: it is read from `KC_CLI_PASSWORD`. |
| `if ! kcadm get realms/$REALM ... ; then create` | "Create if missing": `get` fails for a missing realm (a non-zero exit status, as I expect from an HTTP 404), so the `create` runs only the first time. Output is discarded. |
| `for ROLE in ...` | The same for each realm role. |
| `CID=$(kcadm get clients -q clientId=myapp-web --fields id --format csv --noquotes)` | Looks up the client's internal id (a UUID) by its client ID. `-q clientId=...` is the filter; empty output means there is no such client. |
| `create clients ... -i` | Creates the client and prints only its id into `CID`. `attributes={...}` is a JSON value (a `-s` value is parsed as JSON). |
| `update clients/$CID -s redirectUris=... -s webOrigins=...` | **Always** re-applies the redirect URIs and origins, so a manual edit is corrected on the next run: these two settings are owned by the script, as `attrs` are in a blueprint. |

Run it (Windows PowerShell and bash). The script needs the admin name and password in the container's environment:

```powershell
docker compose cp .\myapp-setup.sh keycloak:/tmp/myapp-setup.sh
$env:KC_CLI_PASSWORD = Read-Host "Admin password"
docker compose exec -e KC_ADMIN_USER=<your admin> -e KC_CLI_PASSWORD keycloak bash /tmp/myapp-setup.sh
Remove-Item Env:KC_CLI_PASSWORD
```

```bash
docker compose cp ./myapp-setup.sh keycloak:/tmp/myapp-setup.sh
read -rs KC_CLI_PASSWORD && export KC_CLI_PASSWORD
docker compose exec -e KC_ADMIN_USER=<your admin> -e KC_CLI_PASSWORD keycloak bash /tmp/myapp-setup.sh
unset KC_CLI_PASSWORD
```

`docker compose cp` puts the file into the service container (the container must exist). `exec -e` passes the variables of your shell without writing the password into a file. Not run. Expected: possibly some `Created new realm` style lines from `kcadm.sh` (typical, not captured) and the last line `myapp-web client id: <uuid>`. Running it a second time must not fail and must print the same id.

More recipes in the Admin CLI chapter: roles (`create roles`, `add-roles`, `get-roles`), users (`create users`, `set-password`), client secrets (`get clients/$CID/client-secret`, `create clients/$CID/client-secret` to rotate), realm keys, event settings (`update events/config`) and cache flushing.

## 8. Terraform

The provider `keycloak/keycloak` (the successor of `mrparkers/keycloak`; maintained in the Keycloak GitHub organisation, tier "community" in the Terraform registry) reconciles realm objects on every `terraform apply`. Facts (README and docs, 2026-12-11): the registry's latest version is 5.11.0, published 2026-11-20; it "will officially support the latest three minor versions of Keycloak" and its CI list includes 26.8.2; to migrate state from the old provider run `terraform state replace-provider mrparkers/keycloak keycloak/keycloak`.

### 8.1 A client for Terraform

The provider authenticates with the **client-credentials grant** (recommended: "designed for machine to machine authentication"), a password grant, a signed JWT or a given access token. Create the client once, by hand or with `kcadm.sh`:

1. In the realm `master` (to manage the whole instance; in another realm to manage only that realm) create an OpenID Connect client `terraform`.
2. **Client authentication** on (confidential), **Standard flow** off, **Direct access grants** off, **Service accounts roles** on.
3. Give its service account the roles it needs: for the whole instance the realm role **`admin`** of the `master` realm; for one realm `foo` the client role `realm-admin` of the `realm-management` client of `foo` (provider docs, "Assigning roles"). With `kcadm.sh` the role assignment uses the `add-roles` command of the Admin CLI chapter: `kcadm.sh add-roles -r master --uusername service-account-terraform --rolename admin` (the service account's user is named `service-account-<client id>`; not run).
4. **Keycloak 26.8.2:** assign the built-in client scope **`kc-admin-api`** to the client as a **default** scope (client, **Client scopes** tab, add scope). The Admin REST API of 26.8.2 requires that audience and scope ([01, F](01-install.md#f-upgrade)); without it, Terraform fails with `401 Unauthorized`. I did not find this in the provider's docs: it comes from the Keycloak 26.8.2 migration notes.
5. Copy the client secret (**Credentials** tab) into your secret store, not into Git.

### 8.2 The provider and the realm in HCL

**Folder: `~/myapp-keycloak-tf`.** **File: `versions.tf`**

```hcl
terraform {
  required_providers {
    keycloak = {
      source  = "keycloak/keycloak"
      version = ">= 5.11.0"
    }
  }
}

provider "keycloak" {
  # Reads KEYCLOAK_URL, KEYCLOAK_CLIENT_ID and KEYCLOAK_CLIENT_SECRET from the environment.
}
```

The provider arguments `url`, `client_id` and `client_secret` default to the environment variables `KEYCLOAK_URL`, `KEYCLOAK_CLIENT_ID` and `KEYCLOAK_CLIENT_SECRET` (provider docs), so no secret appears in a file. If the admin console lives on its own host name ([02](02-https-and-proxy.md)), set `KEYCLOAK_URL` to **that** address: the token request goes to `/realms/master/...`, which the public host blocks in the stack of 01 (there is an `admin_url` argument, `KEYCLOAK_ADMIN_URL`, for the case that the admin API address differs from the token address).

**File: `main.tf`**

```hcl
resource "keycloak_realm" "myapp" {
  realm                         = "myapp"
  enabled                       = true
  display_name                  = "My App"
  ssl_required                  = "external"
  registration_allowed          = false
  login_with_email_allowed      = true
  duplicate_emails_allowed      = false
  access_token_lifespan         = "5m"
  sso_session_idle_timeout      = "30m"
  sso_session_max_lifespan      = "10h"
  revoke_refresh_token          = true
  refresh_token_max_reuse       = 0
  terraform_deletion_protection = true
}

resource "keycloak_role" "app_admin" {
  realm_id    = keycloak_realm.myapp.id
  name        = "app-admin"
  description = "Administers the application"
}

resource "keycloak_role" "app_user" {
  realm_id    = keycloak_realm.myapp.id
  name        = "app-user"
  description = "Uses the application"
}

resource "keycloak_group" "staff" {
  realm_id = keycloak_realm.myapp.id
  name     = "staff"
}

resource "keycloak_group_roles" "staff" {
  realm_id = keycloak_realm.myapp.id
  group_id = keycloak_group.staff.id
  role_ids = [keycloak_role.app_user.id]
}

resource "keycloak_openid_client" "api" {
  realm_id    = keycloak_realm.myapp.id
  client_id   = "myapp-api"
  name        = "My App API (resource server)"
  enabled     = true
  access_type = "CONFIDENTIAL"
}

resource "keycloak_openid_client" "web" {
  realm_id                     = keycloak_realm.myapp.id
  client_id                    = "myapp-web"
  name                         = "My App web client (single-page app)"
  enabled                      = true
  access_type                  = "PUBLIC"
  standard_flow_enabled        = true
  direct_access_grants_enabled = false
  pkce_code_challenge_method   = "S256"
  valid_redirect_uris          = ["https://app.example.com/*", "http://localhost:4200/*"]
  web_origins                  = ["https://app.example.com", "http://localhost:4200"]
}

resource "keycloak_openid_audience_protocol_mapper" "web_api_audience" {
  realm_id                 = keycloak_realm.myapp.id
  client_id                = keycloak_openid_client.web.id
  name                     = "myapp-api-audience"
  included_client_audience = keycloak_openid_client.api.client_id
  add_to_id_token          = false
  add_to_access_token      = true
}

resource "keycloak_openid_client" "worker" {
  realm_id                 = keycloak_realm.myapp.id
  client_id                = "myapp-worker"
  name                     = "My App background worker (client credentials)"
  enabled                  = true
  access_type              = "CONFIDENTIAL"
  service_accounts_enabled = true
}

output "worker_client_secret" {
  value     = keycloak_openid_client.worker.client_secret
  sensitive = true
}
```

| Part | Meaning |
|---|---|
| `terraform { required_providers ... }` | The provider and a version floor (the README's snippet). Pin an exact range for your team and commit the generated `.terraform.lock.hcl`. |
| `provider "keycloak" {}` | Empty on purpose: environment variables supply the connection. |
| `keycloak_realm` | The same realm settings as the JSON in section 3; durations are Go duration strings (`5m`, `30m`, `10h`). `terraform_deletion_protection = true` makes Terraform refuse to destroy the realm (provider docs). The realm name is also the internal id and "changing it renames the realm in place" (docs): the issuer changes with it, so every client and API must change too. |
| `keycloak_role`, `keycloak_group`, `keycloak_group_roles` | Realm roles, the group `staff`, and the roles it carries. `keycloak_group_roles` is **exhaustive** by default: roles someone adds by hand are removed at the next apply (the docs; set `exhaustive = false` to allow manual additions). |
| `keycloak_openid_client "api"` | An audience-only client: confidential and with no flow enabled (all flags default to `false`). |
| `keycloak_openid_client "web"` | The public PKCE client. `access_type = "PUBLIC"` means no secret; `pkce_code_challenge_method = "S256"` requires PKCE. |
| `keycloak_openid_audience_protocol_mapper` | The audience mapper that puts `myapp-api` into `aud` of access tokens issued to the web client (`included_client_audience` takes the client ID of the API). |
| `keycloak_openid_client "worker"` | A confidential client with the service account for client-credentials. No `client_secret` is set, so Keycloak generates one. |
| `output ... sensitive = true` | Makes the generated secret readable with `terraform output -raw worker_client_secret` without printing it in plans. |

**Secrets and state.** The Terraform state **contains** client secrets in clear text unless you avoid it: the `keycloak_openid_client` resource supports the write-only arguments `client_secret_wo` and `client_secret_wo_version` (secret not stored in state or plan; the docs show it with an ephemeral `random_password`), and `client_secret_regenerate_when_changed` for rotation. Otherwise keep the state in an encrypted remote backend with restricted access.

**Run it** (Terraform installed; the three variables set in the environment; use the admin address as `KEYCLOAK_URL`):

```powershell
$env:KEYCLOAK_URL = "https://admin.sso.example.com"
$env:KEYCLOAK_CLIENT_ID = "terraform"
$env:KEYCLOAK_CLIENT_SECRET = Read-Host "terraform client secret"
terraform init
terraform plan
terraform apply
```

```bash
export KEYCLOAK_URL="https://admin.sso.example.com"
export KEYCLOAK_CLIENT_ID="terraform"
read -rs KEYCLOAK_CLIENT_SECRET && export KEYCLOAK_CLIENT_SECRET
terraform init
terraform plan
terraform apply
```

`init` downloads the provider, `plan` shows what would change (read it), `apply` does it after you confirm. Not run. Expected at the end of the first `apply`: a summary of the added resources (`Apply complete! Resources: ... added`, typical wording). Running `plan` again must show no changes; if it keeps showing one, that is drift and the plan names the attribute. To bring an object that exists already under control, each resource page has an **Import** section (for example `terraform import keycloak_group.staff myapp/<group id>`; ids appear in the admin console URL).

## 9. The Operator's KeycloakRealmImport

On Kubernetes the Operator has a custom resource for the same job. Facts (Operator realm-import guide): the realm field takes a full [RealmRepresentation](https://www.keycloak.org/docs-api/26.8.2/rest-api//index.html#RealmRepresentation); "If a Realm with the same name already exists in Keycloak, it will not be overwritten"; the resource "only supports creation of new realms and does not update or delete those"; "once the realm is imported you should delete the Realm Import CR" so the Kubernetes Job and Pod are cleaned up. The recommended way to get the body is a CLI export to **one file**, converted from JSON to YAML and pasted under `realm:`.

**File: `myapp-realm-import.yaml`**

```yaml
apiVersion: k8s.keycloak.org/v2beta1
kind: KeycloakRealmImport
metadata:
  name: myapp-realm
spec:
  keycloakCRName: example-kc
  placeholders:
    MYAPP_WORKER_SECRET:
      secret:
        name: myapp-secrets
        key: worker-secret
  realm:
    realm: myapp
    enabled: true
    displayName: My App
    clients:
      - clientId: myapp-worker
        enabled: true
        publicClient: false
        serviceAccountsEnabled: true
        standardFlowEnabled: false
        secret: ${MYAPP_WORKER_SECRET}
```

| Line | Meaning |
|---|---|
| `keycloakCRName: example-kc` | The `Keycloak` resource (from [01, D3](01-install.md#d3-the-keycloak-custom-resource)) to import into. The import resource must be in the same namespace. |
| `placeholders` | The Operator's way to feed `${NAME}` placeholders: an environment variable `MYAPP_WORKER_SECRET` is created from the key `worker-secret` of the Secret `myapp-secrets`. Only Secrets are supported, in the Keycloak CR's namespace. The docs warn that placeholder replacement "gives access to all environment variables even sensitive ones", and that anyone who can create these resources should be a namespace-level admin. |
| `realm` | The realm representation; here a tiny one. A full export goes here. |

Apply and check (the status command is the docs'):

```text
kubectl -n keycloak create secret generic myapp-secrets --from-literal=worker-secret=<generated value>
kubectl -n keycloak apply -f myapp-realm-import.yaml
kubectl -n keycloak get keycloakrealmimports/myapp-realm -o go-template='{{range .status.conditions}}CONDITION: {{.type}}{{"\n"}}  STATUS: {{.status}}{{"\n"}}  MESSAGE: {{.message}}{{"\n"}}{{end}}'
```

When done, the docs show `CONDITION: Done` with `STATUS: true`, `Started` false and `HasErrors` false. Then `kubectl -n keycloak delete keycloakrealmimport myapp-realm`. Not run. The Operator's client resources (`KeycloakOIDCClient`, `KeycloakSAMLClient`, named on its install page) are another route that I did not read; check the Operator guides before you rely on them.

## 10. GitOps notes

- **One owner per setting.** Decide what each tool owns: for example Terraform owns roles, groups, clients and realm settings; people own users (self-registration, federation); the JSON file only seeds dev. Mixed ownership means silent overwrites (Terraform) or silent no-ops (import at start).
- **Layout.** One folder per environment (`dev`, `staging`, `prod`) with the same module, and values (host names, redirect URIs) as variables, as a blueprint instance supplies its own context. Never copy a prod realm export into dev: it contains your real clients' addresses and secrets structure.
- **Secrets** live in a secret manager and arrive as environment variables (`KC_*`, `KEYCLOAK_CLIENT_SECRET`, `MYAPP_*` placeholders) or Kubernetes Secrets. Never commit `.env`, the Terraform state, a CLI export with users, or a realm file with real secrets.
- **Review changes** like code: a pull request shows the plan (`terraform plan`) or the JSON diff. A change to redirect URIs, scopes or role mappings is a security change.
- **Test on a throwaway Keycloak of the same version.** Start the image from [01, A1](01-install.md#a1-the-dev-lab-one-container-development-mode) in CI, apply the configuration, and run the checks of [04](04-connect-your-project.md) (a token with the right `iss`, `aud` and roles). The version in the pipeline should be the one in production: pin it and upgrade both together ([01, F](01-install.md#f-upgrade)).
- **Break-glass.** Keep the bootstrap or recovery path ([01, E](01-install.md#e-the-bootstrap-admin-make-it-permanent-and-remove-the-temporary-one)): if the Terraform client's secret is lost or the admin API check rejects it, you need a human admin to get back in.
- **Drift.** Run `terraform plan` on a schedule: a non-empty plan means someone changed the realm by hand.

## 11. Pitfalls

| Pitfall | Why and what to do |
|---|---|
| **The import is skipped and nothing says so loudly** | `--import-realm` ignores a realm that exists. Editing the file and restarting changes nothing. Delete the realm or the volume, or use `kc.sh import`. |
| **File name does not match the realm** | The import expects `<realm>-realm.json`. A different name can give errors or a skipped file; keep `myapp-realm.json` for realm `myapp`. |
| **Wrong folder or subfolder** | Only regular `.json` files directly in `data/import` are read; sub-directories are ignored. In a container the folder is `/opt/keycloak/data/import`. |
| **Secrets masked in an admin-console export** | The export has `**********` instead of client secrets and passwords. Importing it gives clients with a useless secret. Use a CLI export or placeholders. |
| **`kc.sh import` overwrites by default** | `--override true` is the default and needs all nodes stopped. Use `--override false` unless you mean it. |
| **Running `export` or `import` next to a live server** | Port conflicts and inconsistent data. Stop the server first. |
| **Unresolved or surprising placeholders** | `${...}` in any value is treated as a placeholder; a missing variable is an error source I did not test. A password containing `${` must be avoided or escaped as the docs describe for configuration values. |
| **Realm file with default scopes you did not mean to drop** | Adding a `clientScopes` array without the built-in scopes can leave clients without `roles` or `profile`. Check the first import ([section 3](#3-a-complete-realm-file)). |
| **Terraform or `kcadm.sh` get `401 Unauthorized` after an upgrade to 26.8.x** | The Admin REST API now checks the audience: assign the `kc-admin-api` scope to your own client ([01, F](01-install.md#f-upgrade)). |
| **A script that fails halfway leaves a half-built realm** | I found nothing in the docs about atomic imports (blueprints are atomic; these tools are not documented as such). Make scripts idempotent, as in section 7. |
| **Users in the seed** | Test users with known passwords must not exist in production. Keep them out of the production file. |
| **The export used as the only backup** | The docs say it has limitations "to be used as a backup and restore mechanism". The database dump is the backup. |

Next: [04 Connect your project](04-connect-your-project.md).
