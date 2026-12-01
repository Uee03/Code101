---
title: "Guide 03: Configure Authentik as code with blueprints"
verified: not yet run
updated: 2026-12-01
---

# Guide 03: Blueprints, configuration as code

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

Back to the [guide](../GUIDE.md). Previous: [02 HTTPS and proxy](02-https-and-proxy.md). Sources: the authentik *Blueprints* pages (overview, file structure, tags, working with blueprints, export), the published blueprint schema, the bundled blueprints `blueprints/system/providers-oauth2.yaml` and `blueprints/default/` (read 2026-12-01), the *Machine-to-machine* and *Property mappings* pages, and the *Hardening* page.

The guided lesson creates the same kind of objects by clicking. This page writes them as a file you can keep in Git, review, and apply to a fresh instance in seconds. The example is a made-up project `myapp`; rename it.

## 1. What a blueprint is (facts)

- A blueprint is a **YAML file** that describes authentik objects. authentik's own default flows are created from blueprints.
- When a blueprint is applied, **all entries run in one atomic database transaction**: if any entry fails validation, the whole blueprint is rolled back. Nothing is half-applied.
- **Where blueprints live:** a local file under `/blueprints` in the container (any extra `.yaml` there is discovered and instantiated automatically; the worker reads it), an OCI registry (`oci://ghcr.io/<user>/<package>:<ref>`), or inside the database (paste the content in the admin interface; this suits tools such as Terraform).
- **When they are applied:** authentik watches the directory for new or changed files; it also rescans on an interval (default **60 minutes**, schedule `authentik.blueprints.v1.tasks.blueprints_discovery` under System Tasks > Schedules). A modified file is applied again if an instance for it exists.
- **Order is not guaranteed** between blueprint files. If one depends on another, use the `authentik_blueprints.metaapplyblueprint` meta model (docs) or keep them in one file, as here.
- A blueprint may carry `metadata.labels` such as `blueprints.goauthentik.io/instantiate: "false"` (list it, but do not apply it automatically) and `blueprints.goauthentik.io/description`.

### Entry fields

| Field | Meaning (docs) |
|---|---|
| `model` | `app.model` name, for example `authentik_core.group`. The list is in the schema. |
| `identifiers` | Key/value pairs that **find** the object, and are used to create it. They must be real fields of the model. Several non-primary-key identifiers are matched together (for example `target` and `order` of a binding). |
| `attrs` | Fields to set. On update only `attrs` are written; other fields (for example an auto-generated client ID) are left alone. Do not put the same field in both places. |
| `state` | `present` (default): create, or update the fields in `attrs`, overwriting manual changes to them. `created`: create once, never update afterwards (manual changes are kept). `must_created`: fail if the object already exists. `absent`: delete it (may cascade, for example a flow takes its bindings with it). |
| `id` | A name other entries use with `!KeyOf`. |
| `conditions` | A list of booleans; if not all are true the entry is skipped. |
| `permissions` | Optional object-level permissions. |

**Idempotence** (apply twice, same result) comes from `identifiers` plus `state: present`: the second run finds the object and rewrites only the listed attributes. Consequence: a setting listed in `attrs` is **owned by the file**; edits in the interface to that setting are overwritten at the next apply. Use `state: created` for objects you want to seed once and then manage by hand.

### Tags (docs)

| Tag | Use | Example |
|---|---|---|
| `!KeyOf` | Primary key of an entry defined earlier in the same file by its `id`. Raises an error if none exists. | `provider: !KeyOf provider-web` |
| `!Find` | Primary key of any existing object: model, then `[field, value]` pairs. | `!Find [authentik_flows.flow, [slug, default-password-change]]` |
| `!FindObject` (2025.8.0+) | The serialised data of a found object (use with `!AtIndex`). | |
| `!Context` | A value from the blueprint context; optional default `!Context [name, default]`. | `!Context web_origin` |
| `!Env` | A value from an environment variable of the process that applies the blueprint (the worker). A default needs the **list** form `!Env [MYAPP_X, default]`. If the variable is missing **or empty** the value is `None` (no error). | `!Env MYAPP_WORKER_SECRET` |
| `!File` | The content of a file, for example a Docker or Kubernetes secret mounted into the worker. | `!File /run/secrets/worker_secret` |
| `!Format` | Python `%` formatting. | `!Format ["%s/auth/callback", !Context web_origin]` |
| `!If`, `!Condition` | Conditional YAML, boolean logic (`AND`, `OR`, `EQ` and others). | |
| `!Enumerate`, `!Index`, `!Value`, `!AtIndex` | Loops and indexing. | |

Context: `context:` at the top is the default; a blueprint **instance** (created in the interface) can supply its own context that is merged over it. This lets one file serve a development and a production instance with different addresses. Two built-in context values exist: `goauthentik.io/enterprise/licensed` and `goauthentik.io/rbac/models`.

## 2. Mount a blueprint folder in Compose

Create the folder and add a worker volume to `compose.override.yml` (the file from [02](02-https-and-proxy.md); if you do not have it yet, create it with only this content). Compose merges the two files, and the `volumes` lists add up.

**Folder: `authentik-guide`**

```powershell
New-Item -ItemType Directory -Force blueprints | Out-Null
```

```bash
mkdir -p blueprints
```

**File: `compose.override.yml`** (add the worker block; keep a Caddy block if you made one)

```yaml
services:
  worker:
    volumes:
      - ./blueprints:/blueprints/custom:ro
```

| Line | Meaning |
|---|---|
| `worker:` | Blueprints are applied by the worker (the docs: the file is mounted into the worker container). Mounting into the server as well is harmless but not needed. |
| `./blueprints:/blueprints/custom:ro` | Your folder appears as `/blueprints/custom` inside the container, **read-only**. authentik looks for blueprints in `/blueprints`; `custom` is our own subfolder name. Read-only matters: the hardening page warns that blueprints carry the same powers as expressions, and the file system is then the only place to edit them. |

Secrets for the blueprint go into `.env` (Compose passes the whole file to the worker through `env_file`, so `!Env` can read them). Generate one value for the service client (define `New-HexSecret` from [01 A3](01-install.md) first on Windows):

```powershell
Add-Content -Path .env -Value "MYAPP_WORKER_SECRET=$(New-HexSecret 32)" -Encoding ascii
```

```bash
echo "MYAPP_WORKER_SECRET=$(openssl rand -hex 32)" >> .env
```

Then `docker compose up -d` recreates the worker with the new volume and variable.

## 3. The complete blueprint

It creates: two groups; a scope mapping `roles` that turns a group attribute into a `roles` claim; a scope mapping `myapp:jobs` for the service client; a **public OAuth2/OIDC provider with PKCE** and its **application**; bindings so only the two groups may use the application; and a **confidential provider with the client credentials grant** (the service-account style client) with its own application.

**File: `blueprints/myapp.yaml`**

```yaml
# yaml-language-server: $schema=https://goauthentik.io/blueprints/schema.json
version: 1
metadata:
  name: myapp
  labels:
    blueprints.goauthentik.io/description: "myapp: groups, roles claim, public PKCE client, service client"
context:
  web_origin: http://localhost:4200
entries:
  # ---- groups; the role lives in a group attribute, not in code ----
  - model: authentik_core.group
    id: group-admins
    identifiers:
      name: myapp-admins
    attrs:
      attributes:
        myapp_role: admin
  - model: authentik_core.group
    id: group-users
    identifiers:
      name: myapp-users
    attrs:
      attributes:
        myapp_role: user

  # ---- scope mappings ----
  - model: authentik_providers_oauth2.scopemapping
    id: scope-roles
    identifiers:
      name: "myapp scope: roles"
    attrs:
      scope_name: roles
      description: "Your roles in myapp"
      expression: |
        roles = sorted({
            group.attributes.get("myapp_role")
            for group in request.user.groups.all()
            if group.attributes.get("myapp_role")
        })
        return {"roles": roles}
  - model: authentik_providers_oauth2.scopemapping
    id: scope-jobs
    identifiers:
      name: "myapp scope: jobs"
    attrs:
      scope_name: "myapp:jobs"
      description: "Run myapp background jobs"
      expression: |
        return {}

  # ---- public client with PKCE for the web, mobile and desktop apps ----
  - model: authentik_providers_oauth2.oauth2provider
    id: provider-web
    identifiers:
      name: myapp-web
    attrs:
      authorization_flow: !Find [authentik_flows.flow, [slug, default-provider-authorization-implicit-consent]]
      invalidation_flow: !Find [authentik_flows.flow, [slug, default-provider-invalidation-flow]]
      client_type: public
      client_id: myapp-web
      grant_types:
        - authorization_code
        - refresh_token
      signing_key: !Find [authentik_crypto.certificatekeypair, [name, "authentik Self-signed Certificate"]]
      sub_mode: user_uuid
      issuer_mode: per_provider
      include_claims_in_id_token: true
      access_token_validity: minutes=5
      refresh_token_validity: hours=8
      redirect_uris:
        - matching_mode: strict
          url: !Format ["%s/auth/callback", !Context web_origin]
          redirect_uri_type: authorization
        - matching_mode: strict
          url: "com.example.myapp:/oauth2redirect"
          redirect_uri_type: authorization
        - matching_mode: regex
          url: 'http://127\.0\.0\.1:\d+/callback'
          redirect_uri_type: authorization
        - matching_mode: strict
          url: !Format ["%s/", !Context web_origin]
          redirect_uri_type: logout
      property_mappings:
        - !Find [authentik_providers_oauth2.scopemapping, [managed, goauthentik.io/providers/oauth2/scope-openid]]
        - !Find [authentik_providers_oauth2.scopemapping, [managed, goauthentik.io/providers/oauth2/scope-profile]]
        - !Find [authentik_providers_oauth2.scopemapping, [managed, goauthentik.io/providers/oauth2/scope-email]]
        - !Find [authentik_providers_oauth2.scopemapping, [managed, goauthentik.io/providers/oauth2/scope-offline_access]]
        - !KeyOf scope-roles
  - model: authentik_core.application
    id: app-web
    identifiers:
      slug: myapp
    attrs:
      name: myapp
      provider: !KeyOf provider-web
      policy_engine_mode: any
      meta_launch_url: !Context web_origin
  - model: authentik_policies.policybinding
    identifiers:
      target: !KeyOf app-web
      order: 0
    attrs:
      group: !KeyOf group-admins
  - model: authentik_policies.policybinding
    identifiers:
      target: !KeyOf app-web
      order: 10
    attrs:
      group: !KeyOf group-users

  # ---- service-account style client: client credentials grant ----
  - model: authentik_providers_oauth2.oauth2provider
    id: provider-worker
    identifiers:
      name: myapp-worker
    attrs:
      authorization_flow: !Find [authentik_flows.flow, [slug, default-provider-authorization-implicit-consent]]
      invalidation_flow: !Find [authentik_flows.flow, [slug, default-provider-invalidation-flow]]
      client_type: confidential
      client_id: myapp-worker
      client_secret: !Env MYAPP_WORKER_SECRET
      grant_types:
        - client_credentials
      signing_key: !Find [authentik_crypto.certificatekeypair, [name, "authentik Self-signed Certificate"]]
      access_token_validity: minutes=5
      include_claims_in_id_token: true
      redirect_uris: []
      property_mappings:
        - !Find [authentik_providers_oauth2.scopemapping, [managed, goauthentik.io/providers/oauth2/scope-openid]]
        - !KeyOf scope-jobs
  - model: authentik_core.application
    id: app-worker
    identifiers:
      slug: myapp-worker
    attrs:
      name: myapp worker
      provider: !KeyOf provider-worker
      meta_hide: true
```

### Line by line

| Lines | Explanation |
|---|---|
| `# yaml-language-server: $schema=...` | Lets VS Code with the YAML extension validate the file against the official schema (docs). |
| `version: 1`, `metadata.name`, `metadata.labels` | Blueprint format version (currently 1); `name` is required when `metadata` exists; the description label shows in the interface. |
| `context: web_origin` | A default for the origin of your web app. A second blueprint instance can override it, for example with `https://app.example.com`. |
| Groups `myapp-admins`, `myapp-users` | `identifiers.name` finds the group; `attributes.myapp_role` stores the role name as data. Adding a role is a data change, not a code change. |
| Scope mapping `roles` | `scope_name: roles` is what clients request. The expression runs when the scope is requested: it collects `myapp_role` of every group of the user and returns `{"roles": [...]}`. `request.user.groups.all()` is the same call the bundled `profile` mapping uses for its `groups` claim. |
| Scope mapping `myapp:jobs` | A scope with no claims (`return {}`), only a name the service client requests and your API checks. |
| Provider `myapp-web`: `client_type: public` | No client secret; the app must use PKCE. |
| `authorization_flow`, `invalidation_flow` | Looked up by slug. The implicit-consent flow shows no "allow this app?" page; use the explicit-consent flow (`default-provider-authorization-explicit-consent`) for third-party apps. The provider invalidation flow ends only the app's session. |
| `client_id: myapp-web` | You choose it. It becomes the `aud` claim of tokens ([04](04-connect-your-project.md)). |
| `grant_types` | Only authorization code and refresh token. Other grants (implicit, hybrid, password, device code, token exchange) stay off. |
| `signing_key` | The built-in certificate, named `authentik Self-signed Certificate` and valid for one year (certificates page). With a key the tokens are signed asymmetrically and published in the JWKS; **without a signing key authentik signs with HS256 and the client secret and publishes no public key** (OAuth page), so an API could not verify anything. Plan to replace this certificate before it expires ([06](06-operate-and-harden.md)). |
| `sub_mode: user_uuid` | The token's `sub` is the user's UUID. The default is a hashed user ID. Choose once: it identifies users in your database. |
| `issuer_mode: per_provider` | The default: `iss` is `.../application/o/<slug>/`. |
| `include_claims_in_id_token: true` | The docs: claims of scope mappings reach the ID token **and the access token** only when this is on. APIs read the access token. |
| `access_token_validity`, `refresh_token_validity` | Format `minutes=5`, `hours=8`. Short access tokens limit damage: a token cannot be revoked at the API before it expires. |
| `redirect_uris` | One strict web callback (from the context), a private-use scheme for a mobile app, a **regex** for desktop loopback on any port (`\.` is a real dot, `\d+` the port) and a logout URI. Strict means identical character by character; regex means a full match; the docs warn that an unescaped dot matches any character. |
| `property_mappings` | The scopes the provider offers: the four default OIDC mappings found by their `managed` identifier (from the bundled system blueprint) plus our `roles` mapping. A scope that is not listed here is not granted. |
| Application `myapp` | `slug: myapp` is part of the issuer and of the endpoint addresses. `provider: !KeyOf provider-web` pairs them. `meta_launch_url` is where the dashboard tile points. |
| Two `policybinding` entries | `target` and `order` identify a binding (the docs' own example of a multi-field identifier); `group` is the attribute. Without bindings every user could use the application; with them only the two groups can. `policy_engine_mode: any` means one matching binding is enough. |
| Provider `myapp-worker` | `client_type: confidential` with `client_secret` read from the environment, grant `client_credentials` only. Per the machine-to-machine docs, a request with the client ID and client secret makes authentik **create a service account automatically** named `ak-<provider name>-client_credentials` and issue a JWT for it. The service account's tokens carry **this provider's** issuer and audience. |
| Application `myapp-worker` | A provider needs an application. `meta_hide: true` hides the tile from the dashboard. |

If your authentik version rejects one of the field names, the interface error names the field. Every model, field, enum value and tag of this file was checked on 2026-12-01 against the schema of the tag 2026.8.7 (https://raw.githubusercontent.com/goauthentik/authentik/version/2026.8.7/blueprints/schema.json: for example `grant_types`, `redirect_uris` with `matching_mode`, `url` and `redirect_uri_type`, `sub_mode`, `issuer_mode`, `invalidation_flow`, `include_claims_in_id_token`, and for the `managed` scope mappings `blueprints/system/providers-oauth2.yaml`) and `authentik/blueprints/v1/common.py`; the file itself was not run.

**A second way to make a service account** (docs, also not run here): in the Admin interface, **Directory > Users > New User > Service Account**, then call the token endpoint with the client ID, the username and the generated **app password** instead of the client secret (`grant_type=client_credentials&client_id=...&username=...&password=<app password>`). The app password expires after 360 days by default. Use this form when you want to put the account into groups.

## 4. Apply it, inspect it, and test it

1. Save the file as `blueprints/myapp.yaml`. The worker notices new files. To apply at once, open **Customization > Blueprints**, select the instance and use **Apply** (Actions column); the first discovery can also take up to the scan interval.
2. **Inspect:** the Blueprints list shows each instance's status and last run. Read the worker log for errors:

```text
docker compose logs --tail 80 worker
```

3. **Expected result (derived from the file):** under **Directory > Groups** the groups `myapp-admins` and `myapp-users`; under **Applications > Applications** the applications `myapp` and `myapp worker` (the second is hidden from users' dashboards but listed in the Admin interface); under **Customization > Property Mappings** the two new scope mappings. The discovery document answers at:

```text
http://localhost:9000/application/o/myapp/.well-known/openid-configuration
```

with `"issuer": "http://localhost:9000/application/o/myapp/"` (trailing slash) and a `jwks_uri` ending in `/application/o/myapp/jwks/`.

4. **Test the service client** (endpoints and parameters from the docs; the response is a JSON object with an `access_token`, typical):

```powershell
$secret = ((Get-Content .env | Where-Object { $_ -like 'MYAPP_WORKER_SECRET=*' }) -split '=', 2)[1]
$resp = Invoke-RestMethod -Method Post -Uri http://localhost:9000/application/o/token/ -Body @{
    grant_type = "client_credentials"; client_id = "myapp-worker"; client_secret = $secret; scope = "openid myapp:jobs" }
$resp.token_type; $resp.expires_in
```

```bash
SECRET="$(grep '^MYAPP_WORKER_SECRET=' .env | cut -d= -f2)"
curl -s -X POST http://localhost:9000/application/o/token/ \
  -d grant_type=client_credentials -d client_id=myapp-worker \
  -d client_secret="$SECRET" -d "scope=openid myapp:jobs"
```

Do not paste the output into chats: the access token is a working credential. The payload of a token is base64url text, not encryption; the lesson's step 14 shows how to decode one.

5. **Test idempotence:** apply the blueprint again. Nothing is duplicated (identifiers find the existing objects). Change the `redirect_uris` in the file and apply: the provider changes, because `attrs` are owned by the file.

## 5. Export what you built by hand

The docs: run `ak export_blueprint` in the worker container for a blueprint of most existing objects; some objects are skipped because of dependencies, write-only fields (such as a provider's client secret) are not exported, defaults are left out, and the output has **hard-coded primary keys and no tags**, so clean it up before reuse. A single flow can be exported from the flow list (download icon). To avoid PowerShell writing a redirected file in the wrong encoding, write the file inside the container and copy it out:

```text
docker compose exec worker sh -c 'ak export_blueprint > /tmp/export.yaml'
docker compose cp worker:/tmp/export.yaml ./export.yaml
```

Open `export.yaml` and delete anything that is not YAML (a log line at the top, if any). Exports are for **learning the field names and values** of an object you configured in the interface: copy what you need into your own file and replace primary keys with `!Find` and `!KeyOf`.

## 6. Handling secrets and staying safe

- Never write a secret into the YAML. Use `!Env` (read from `.env` through the worker's environment) or `!File` (a mounted secret file). In Kubernetes mount a Secret and use `!File`, or use the chart's `blueprints.secrets` for whole files.
- **What `!Env` returns when the variable is missing** (read in `authentik/blueprints/v1/common.py` at the tag 2026.8.7, `class Env`: `return getenv(self.key) or self.default`): `None`, not an error, and an **empty** variable gives `None` too; a value such as `false` is a non-empty string and counts as true in `conditions` and `!If`. The docs describe a default as the scalar `!Env name, default`, but in the source a scalar is the whole variable name, so use the list form `!Env [name, default]`. What `None` does depends on the field: a field that may not be null is rejected, so the entry fails and the **whole blueprint rolls back** (that is what happens to `client_secret: !Env MYAPP_WORKER_SECRET` when the variable is missing: no confidential provider with an empty secret is created; this follows from the field being non-nullable, not run); a user `password` of `None` creates the user with an unusable password; in `conditions` it means "skip the entry".
- `client_secret` is write-only: it is not exported, and with `state: present` the file's value is written at every apply (so rotating the secret means changing `.env` and re-applying).
- Blueprints can create users, groups with superuser privileges and tokens. Treat the folder like code that runs as an administrator: read-only mount, review in Git, restricted deploy access. The hardening page: to forbid creating or editing blueprints through the API for everyone, block `/api/v3/managed/blueprints*` at the reverse proxy; objects then change only through file-based blueprints.
- Flows imported from blueprints should come from sources you trust (docs).
- For a production file keep `state: present` for what the file owns and `state: created` for seed data. Use `state: absent` only deliberately: deleting a blueprint file does not delete the objects it created (docs).

## 7. Editor support

Add the custom tags to VS Code so `!Find` and the others are not flagged as errors (from the docs):

**File: `.vscode/settings.json`**

```json
{
  "yaml.customTags": [
    "!Condition sequence",
    "!Context scalar",
    "!Enumerate sequence",
    "!Env scalar",
    "!Env sequence",
    "!File scalar",
    "!File sequence",
    "!Find sequence",
    "!Format sequence",
    "!If sequence",
    "!Index scalar",
    "!KeyOf scalar",
    "!Value scalar",
    "!AtIndex scalar"
  ]
}
```

Next: [04 Connect your project](04-connect-your-project.md).
