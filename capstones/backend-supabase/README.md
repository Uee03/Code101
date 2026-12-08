# Backend Supabase: the Tasks and Teams API on Supabase

You will build the [platform contract](../platform/README.md) on **Supabase**: the platform's Postgres schema and stored functions as migrations, **row level security** on every table, **Supabase Auth** (or Keycloak and Authentik tokens), and **one Edge Function** (Hono on Deno) that serves all 27 operations with RFC 9457 problem details, `ETag` and `If-Match`, keyset pagination and idempotency keys. A small Caddy proxy gives the contract's base URL `http://localhost:8000`, so every web, mobile and desktop client capstone works with it by configuration. At the end the platform's conformance script prints `18 passed, 0 failed` against your local stack, and you know how to ship it to a hosted Supabase project.

Status: written, not yet run end to end. Where a command prints something different from what is shown here, trust your tool's output.

<!-- requirements-link -->
**What to install:** every tool, SDK, package and Docker image this capstone needs is listed in [REQUIREMENTS.md](REQUIREMENTS.md).

<!-- verify-status:start -->
> **Verification (generated from the verify record):** 0 of 6 labs pass, 6 not run yet. A lab counts as verified when its code ran in a clean folder and printed what the lesson shows. Live state: [VERIFY-STATUS](../../docs/VERIFY-STATUS.md).
<!-- verify-status:end -->

| Part | Where | Chapter | Time |
|------|-------|---------|------|
| Design | [TDD.md](TDD.md): requirements `S-01` to `S-26`, ADRs, threat table, verification plan | all | 20 min reading |
| Project and schema | `supabase init`, `config.toml`, the platform schema as migration 0100, the seed, pgTAP | [01](tutorials/phase-1-project-and-schema/01-project-and-schema.md) | 90 min |
| Auth and RLS | signing key, token hook, fixture users, RLS and exposure rules | [02](tutorials/phase-2-auth-and-rls/02-auth-and-rls.md) | 120 min |
| API core | Edge Function with Hono, token verification, problem details, teams, proxy on 8000 | [03](tutorials/phase-3-api/03-api-core.md) | 120 min |
| API resources | projects, tasks, comments, audit log, `complete` and `reassign` | [04](tutorials/phase-3-api/04-api-resources.md) | 120 min |
| Conformance and clients | 18 checks in two token modes, client presets | [05](tutorials/phase-4-conformance-and-clients/05-conformance-and-clients.md) | 90 min |
| Production | hardening migration, hosting checklist, limits, backups | [06](tutorials/phase-5-production/06-production-hardening.md) | 90 min |
| Terms, versions, notes | [GLOSSARY.md](GLOSSARY.md), [VERSIONS.md](VERSIONS.md), [CONTRACT-NOTES.md](CONTRACT-NOTES.md) | | |

Where to start: to learn it, read [chapter 01](tutorials/phase-1-project-and-schema/01-project-and-schema.md) first and go in order. To only run the finished project, do the sections below, then read [chapter 05](tutorials/phase-4-conformance-and-clients/05-conformance-and-clients.md). The Supabase tutorial track of this repository was removed: the official docs are [getting started](https://supabase.com/docs/guides/getting-started) and [local development](https://supabase.com/docs/guides/local-development/cli/getting-started), and this capstone repeats the parts it needs.

## What to install

Do these once, in this order. Windows commands are PowerShell, macOS commands use [Homebrew](https://brew.sh), Linux commands are for Debian and Ubuntu. After each install close the terminal and open a new one, so the new `PATH` is read.

| Tool | Version | Why you need it | Windows 11 (PowerShell) | macOS | Linux | Check it (expected output) | Download |
|------|---------|-----------------|-------------------------|-------|-------|----------------------------|----------|
| **Docker Desktop** (Linux containers, Compose v2) | any current | the Supabase stack and the proxy run as containers | `winget install -e --id Docker.DockerDesktop` | `brew install --cask docker` | install Docker Engine and the Compose plugin from the Docker docs | `docker compose version` prints `Docker Compose version v2...`; `docker info` prints a `Server:` section | https://www.docker.com/products/docker-desktop/ |
| **Git** | any current | get this repository | `winget install -e --id Git.Git` | `brew install git` | `sudo apt install git` | `git --version` prints `git version 2...` | https://git-scm.com/downloads |
| **Python** | 3.10 or newer (written with 3.12) | the helper scripts (standard library only) and the conformance check | `winget install -e --id Python.Python.3.12` | `brew install python@3.12` | `sudo apt install python3` | `python --version` prints `Python 3.1x.x` (Windows: `py --version`, if `python` opens the Microsoft Store) | https://www.python.org/downloads/ |
| **Supabase CLI** | **3.5.0** | starts the local stack, runs migrations and tests | Scoop, see below | `brew install supabase/tap/supabase` | download the `.deb`, see below | `supabase --version` prints `3.5.0` | https://github.com/supabase/cli/releases/tag/v3.5.0 |
| **curl** | any | call the API by hand | included in Windows 11 as `curl.exe` (always type `curl.exe`, because `curl` in Windows PowerShell 5.1 is an alias of another command) | included | `sudo apt install curl` | `curl.exe --version` (macOS and Linux: `curl --version`) prints `curl 8...` | https://curl.se/download.html |
| **Deno** (optional) | any 2.x | only the small TypeScript exercises of chapters 03 and 04; the function itself runs inside the Supabase Edge Runtime | `winget install -e --id DenoLand.Deno` | `brew install deno` | `curl -fsSL https://deno.land/install.sh \| sh` | `deno --version` prints `deno 2...` | https://docs.deno.com/runtime/getting_started/installation/ |

Not needed: Node.js, a Supabase account (only for the hosting checklist in chapter 06), an editor extension. Keycloak is optional (token mode `oidc`): you start it from the platform capstone in [chapter 05](tutorials/phase-4-conformance-and-clients/05-conformance-and-clients.md).

**Docker Desktop settings (Windows).** In Docker Desktop open **Settings, General** and keep **Use the WSL 2 based engine** ticked; if Docker asks to install WSL, run `wsl --install` in an administrator PowerShell and restart. The Supabase stack starts several containers: give Docker at least 4 GB of memory (a recommendation; the real need was not measured). With the WSL 2 engine the memory limit lives in the file `%UserProfile%\.wslconfig`:
```ini
[wsl2]
memory=4GB
```
Save it, run `wsl --shutdown` and start Docker Desktop again. On macOS use **Settings, Resources, Memory**. Start Docker Desktop and wait until it says it is running before every session. After the first install, start it once from the Start menu, accept the license and, if it asks, restart Windows.

**Install the Supabase CLI 3.5.0**

Windows, with [Scoop](https://scoop.sh) (run in a normal, non-administrator PowerShell):
```powershell
Set-ExecutionPolicy -ExecutionPolicy RemoteSigned -Scope CurrentUser
Invoke-RestMethod -Uri https://get.scoop.sh | Invoke-Expression
scoop bucket add supabase https://github.com/supabase/scoop-bucket.git
scoop install supabase
supabase --version
```
Expected last line: `3.5.0`. If you see a different version, the Scoop bucket moved on: use an exact release instead, which works on any machine without a package manager.

Exact release, Windows (PowerShell; downloads `supabase.exe` to `%UserProfile%\tools\supabase` and adds the folder to your user `PATH`):
```powershell
New-Item -ItemType Directory -Force "$HOME\tools\supabase" | Out-Null
Invoke-WebRequest -Uri https://github.com/supabase/cli/releases/download/v3.5.0/supabase_3.5.0_windows_amd64.zip -OutFile "$HOME\tools\supabase\supabase.zip"
Expand-Archive -Path "$HOME\tools\supabase\supabase.zip" -DestinationPath "$HOME\tools\supabase" -Force
[Environment]::SetEnvironmentVariable('Path', [Environment]::GetEnvironmentVariable('Path', 'User') + ";$HOME\tools\supabase", 'User')
```
Open a new terminal and run `supabase --version`. (On an ARM Windows PC use `supabase_3.5.0_windows_arm64.zip`.)

Exact release, Linux (Debian or Ubuntu, amd64; for arm64 use `supabase_3.5.0_linux_arm64.deb`):
```bash
curl -L -o supabase.deb https://github.com/supabase/cli/releases/download/v3.5.0/supabase_3.5.0_linux_amd64.deb
sudo dpkg -i supabase.deb
supabase --version
```
Exact release, macOS (Apple silicon; Intel: `darwin_amd64`):
```bash
curl -L https://github.com/supabase/cli/releases/download/v3.5.0/supabase_3.5.0_darwin_arm64.tar.gz | tar -xz supabase
sudo mv supabase /usr/local/bin/supabase
supabase --version
```
Why 3.5.0: the CLI 3 line changed what `supabase init` creates and some configuration defaults, and every key in this capstone's `config.toml` was checked against this release. A newer 3.x release will probably work; if `supabase config validate` (chapter 01) complains about a key, install 3.5.0.

## Get the code

1. Clone the repository once (Windows PowerShell; the lessons write `C:\code101`, macOS and Linux write `~/code101`). The option `-c core.autocrlf=input` keeps LF line endings on Windows: with the default setting Git rewrites every file with CRLF, and the copies of `Caddyfile` and the `.env` templates can then carry a carriage return that breaks them (see Troubleshooting):
   ```powershell
   git clone -c core.autocrlf=input https://github.com/Uee03/Code101.git C:\code101
   ```
   ```bash
   git clone https://github.com/Uee03/Code101.git ~/code101
   ```
   Expected: the last line is `Resolving deltas: 100% ...` or `done.` and the folder `capstones` exists inside it.
2. Choose one way to work:
   - **Build it yourself (recommended for learning).** Follow [chapter 01](tutorials/phase-1-project-and-schema/01-project-and-schema.md): you create the folder `tasksteams-supabase` and every file is shown in full. Chapter 01 copies two files from the platform capstone in your clone.
   - **Open a finished phase.** The whole capstone is one zip in the clone, `packs\backend-supabase.zip`. Unzip it into a work folder (Windows: `Expand-Archive -Path C:\code101\packs\backend-supabase.zip -DestinationPath C:\work`; macOS and Linux: `mkdir -p ~/work && unzip ~/code101/packs/backend-supabase.zip -d ~/work`). Inside, `backend-supabase\phase-N-slug\<chapter folder>\code` is the whole project as it is at the end of that chapter (for example `backend-supabase\phase-3-api\04-api-resources\code`).
   - **Open the finished project straight from the clone:** `C:\code101\capstones\backend-supabase\source\phase-5-production\06-production-hardening\code`.

| Phase | Pack folder (in the zip) | Chapters | Expected result of that phase |
|-------|--------------------------|----------|-------------------------------|
| 1 Project and schema | `backend-supabase/phase-1-project-and-schema/` | 01 | `supabase test db` passes (database only) |
| 2 Auth and RLS | `backend-supabase/phase-2-auth-and-rls/` | 02 | tokens carry `roles` and `scope`; RLS tests pass |
| 3 API | `backend-supabase/phase-3-api/` | 03, 04 | after 03 health, 401 and the team routes exist; after 04 all 27 operations exist |
| 4 Conformance and clients | `backend-supabase/phase-4-conformance-and-clients/` | 05 | `18 passed, 0 failed` |
| 5 Production | `backend-supabase/phase-5-production/` | 06 | `18 passed, 0 failed` again, hardening migration |

## Architecture

**Diagram 1: containers and ports.** Open [diagrams/01-containers-and-ports.drawio](diagrams/01-containers-and-ports.drawio) (VS Code extension "Draw.io Integration", id `hediet.vscode-drawio`, or drag the file onto https://app.diagrams.net).

How to read it:
- Left: the clients (dashed box). Every client talks to the **Caddy proxy** on `127.0.0.1:8000`, the contract's base URL.
- The big grey box is the Supabase local stack that `supabase start` creates. The proxy forwards to the **API gateway** on 54321, which routes `/functions/v1/...` to the **Edge Runtime** (your function `api`), `/auth/v1` to **Auth** and `/rest/v1` to **PostgREST** (the Data API).
- Blue boxes are the request path, yellow boxes are the identity and Data API services, the green cylinder is **Postgres 17** on 54322.
- Two doors lead to the database: the function (the contract, connects as the limited role `tasks_app`) and PostgREST (read only, filtered by row level security). Both end in the same tables.
- Dashed arrows are key sources: in mode `oidc` the function fetches the public keys from Keycloak; in mode `supabase` it uses the key set Supabase injects locally as `SUPABASE_JWKS` (hosted it fetches them from Supabase Auth through `JWKS_URL`).

More diagrams (function components, data model, token modes, hosted deployment) are in the [TDD](TDD.md).

## Configure

Nothing needs editing to run it locally: every value below is a fake, local-only default. You create the files in this order while you follow the chapters (the pack already contains them).

| File (relative to the project folder) | Created by | What it controls | Change it? |
|-------------------------------------|-----------|------------------|------------|
| `supabase/config.toml` | chapter 01, extended in 02 and 03 | ports, Auth, the function, what is switched off (all keys below) | no, not for the lessons |
| `supabase/signing_keys.json` | `python scripts/make_signing_key.py` (chapter 02) | the private ES256 key Auth signs tokens with | never commit it; never edit it |
| `supabase/functions/.env` | `python scripts/use_mode.py supabase` (or `oidc`) copies `.env.supabase.example` (or `.env.oidc.example`) | the function's settings (table below) | only in chapter 06 (rate-limit test) |
| `.env` (optional) | `Copy-Item .env.example .env` (macOS, Linux: `cp .env.example .env`) | overrides for the scripts; the keys stay empty because the CLI supplies them | no |
| `docker-compose.yml`, `proxy/Caddyfile` | chapter 03 | the proxy container on `127.0.0.1:8000` and its CORS allow-list | only to add a browser origin |
| `.env.production.example` | chapter 06 | template for the hosted project | copy to `.env.production` and fill it for hosting only |

**`supabase/config.toml`, every key of the finished file.** The CLI's own template is the reference for the defaults; the full reference is [Supabase CLI configuration](https://supabase.com/docs/guides/local-development/cli/config).

| Key | Value here | CLI template default | Meaning |
|-----|------------|----------------------|---------|
| `project_id` | `"tasksteams-supabase"` | the folder name | names the containers (`supabase_db_tasksteams-supabase`) and volumes |
| `[api] enabled`, `port` | `true`, `54321` | same | the API gateway: Auth, Data API, functions |
| `[api] schemas` | `["public"]` | `["public", "graphql_public"]` | schemas the Data API exposes; nothing in `public` is reachable until a grant and a policy allow it |
| `[api] extra_search_path` | `["public", "extensions"]` | same | added to every request's `search_path` |
| `[api] max_rows` | `1000` | same | row cap of one Data API answer |
| `[db] port`, `shadow_port` | `54322`, `54320` | same | the database on your machine; the scratch database of `supabase db diff` |
| `[db] major_version` | `17` | `17` | must equal the hosted database's major version |
| `[db.migrations] enabled` | `true` | same | run `supabase/migrations/*.sql` on start and reset |
| `[db.seed] enabled`, `sql_paths` | `true`, `["./seed.sql"]` | same | load the demo data after the migrations |
| `[studio] enabled`, `port`, `api_url` | `true`, `54323`, `"http://127.0.0.1"` | same | the dashboard |
| `[local_smtp]`, `[realtime]`, `[storage]`, `[analytics]` `enabled` | `false` | `true` | switched off: the contract uses none of them (ADR-13) |
| `[auth] enabled` | `true` | same | Supabase Auth |
| `[auth] site_url` | `"http://localhost:4200"` | `"http://127.0.0.1:3000"` | the Angular client's address (redirect allow-list) |
| `[auth] additional_redirect_urls` | `[]` | `["https://127.0.0.1:3000"]` | extra exact redirect URLs: none |
| `[auth] jwt_expiry` | `300` | `3600` | access tokens live 5 minutes, like the Keycloak realm |
| `[auth] jwt_issuer` | `"http://127.0.0.1:54321/auth/v1"` | unset | pins the token's `iss` so the function can compare it exactly |
| `[auth] signing_keys_path` | `"./signing_keys.json"` | unset (commented out) | Auth signs with the ES256 key in this file; the CLI refuses to start if the file is missing |
| `[auth] enable_signup`, `enable_anonymous_sign_ins` | `false`, `false` | `true`, `false` | nobody registers; fixture users come from the admin API |
| `[auth] enable_refresh_token_rotation`, `refresh_token_reuse_interval` | `true`, `10` | same | each refresh gives a new refresh token; a double request within 10 s is tolerated |
| `[auth] minimum_password_length` | `8` | `6` | the fixture passwords are longer |
| `[auth.hook.custom_access_token] enabled`, `uri` | `true`, `"pg-functions://postgres/public/custom_access_token_hook"` | commented out | the Postgres function that adds `roles` and `scope` to every token |
| `[edge_runtime] enabled`, `policy`, `deno_version` | `true`, `"per_worker"`, `2` | same | the container that runs functions. The CLI template writes `per_worker`; the config reference names `oneshot` as its own default and recommends it for development with hot reload (`per_worker` for load tests). So after you change a function file, restart with `supabase stop` and `supabase start` |
| `[functions.api] verify_jwt` | `false` | default `true` | the function verifies tokens itself and answers 401 as problem details |

**What `supabase status` shows.** After `supabase start` (and any time later) run `supabase status` for a table of URLs and keys, or `supabase status -o env` for `NAME="value"` lines. Rows of services that are switched off are not shown.

| Name in `-o env` | Pretty table row | Typical local value | Who may use it |
|------------------|------------------|---------------------|----------------|
| `API_URL` | Project URL | `http://127.0.0.1:54321` | everyone |
| `REST_URL`, `FUNCTIONS_URL` | REST, Edge Functions | `.../rest/v1`, `.../functions/v1` | everyone |
| `DB_URL` | Database URL | `postgresql://postgres:postgres@127.0.0.1:54322/postgres` | you, for `psql` and clients; local only, the `postgres` role owns everything |
| `STUDIO_URL` | Studio | `http://127.0.0.1:54323` | you |
| `PUBLISHABLE_KEY` | Publishable | `sb_publishable_...` | public by design; scripts send it as `apikey`; row level security protects the data |
| `SECRET_KEY`, `SERVICE_ROLE_KEY` | Secret | `sb_secret_...`, a long JWT | **secret**: they bypass row level security. One script (`create_fixture_users.py`) reads them; never a client, never the function, never Git |
| `ANON_KEY`, `JWT_SECRET` | not shown | legacy values | legacy; this capstone does not use them |

The scripts read these names through `scripts/supabase_env.py`; you never paste a key into a file.

**Variables of the function** (`supabase/functions/.env`, copied from `.env.supabase.example` or `.env.oidc.example`; names must not start with `SUPABASE_`, which is reserved):

| Variable | Local default | Change it? | Meaning |
|----------|---------------|------------|---------|
| `AUTH_MODE` | `supabase` | `oidc` to use Keycloak tokens (`use_mode.py oidc`) | which tokens the function accepts |
| `TOKEN_ISSUER` | `http://127.0.0.1:54321/auth/v1` (oidc: `http://localhost:8180/realms/tasksteams`) | no | exact `iss` of accepted tokens |
| `TOKEN_AUDIENCE` | `authenticated` (oidc: `tasks-api`) | no | exact `aud` of accepted tokens |
| `JWKS_URL` | injected keys (supabase), `http://host.docker.internal:8180/realms/tasksteams/protocol/openid-connect/certs` (oidc) | no | where the public keys come from |
| `TASKS_APP_PASSWORD` | `tasks_app_local_only` (fake) | production: yes, chapter 06 | password of the limited database role |
| `TASKS_APP_DATABASE_URL` | unset | hosted only | full database URL for the hosted pooler |
| `PUBLIC_BASE_URL` | `http://localhost:8000` | hosted: yes | address used in `Location` headers |
| `CORS_ORIGINS` | `http://localhost:4200,http://localhost:5173` | only to add an origin | allowed browser origins |
| `RATE_LIMIT_PER_MINUTE`, `RATE_LIMIT_ANONYMOUS_PER_MINUTE` | `100`, `30` | no | request budgets per minute |

**Ports.** Free them before you start; run one backend at a time.

| Port | Service | If it is taken |
|------|---------|----------------|
| 8000 | Caddy proxy, `127.0.0.1` only (the contract's base URL) | another backend or tool uses it: stop it |
| 54321 | Supabase API gateway | another Supabase project is running: `supabase stop` in its folder (with the default ports only one local project runs at a time) |
| 54322 | Postgres (`postgresql://postgres:postgres@127.0.0.1:54322/postgres`) | another Postgres: stop it or change `[db] port` and every `54322` in the scripts |
| 54323 | Studio | stop what uses it |
| 54320 | shadow database (only `db diff`) | stop what uses it |
| 8180, 9000, 5432 | Keycloak, Authentik, platform Postgres | unchanged, may run beside |

Find what holds a port. Windows: `netstat -ano | findstr :54321` prints a line ending in a process id; then `Get-Process -Id <that id>` names it and `Stop-Process -Id <that id>` ends it. Windows sometimes reserves port ranges: `netsh interface ipv4 show excludedportrange protocol=tcp` lists them; a port inside a range cannot be bound. macOS and Linux: `lsof -i :54321`.

## Run it

These steps use the finished project. If you built it yourself, you already did most of them in chapters 02, 03 and 05.

1. **Start Docker Desktop** and wait until it is running. Check (any terminal):
   ```powershell
   docker info
   ```
   Expected: many lines including `Server:`. `error during connect` or `Cannot connect to the Docker daemon` means Docker is not running yet.
2. **Open a terminal in the project folder**, for example (Windows):
   ```powershell
   cd C:\code101\capstones\backend-supabase\source\phase-5-production\06-production-hardening\code
   ```
   macOS and Linux: `cd ~/code101/capstones/backend-supabase/source/phase-5-production/06-production-hardening/code`.
3. **Create the signing key** (once):
   ```powershell
   python scripts/make_signing_key.py
   ```
   (Windows: `py` instead of `python` if needed.) Expected: `wrote supabase\signing_keys.json with 1 ES256 key (git-ignored, never commit it)`; on a second run `kept supabase\signing_keys.json (it already exists)`.
4. **Choose the token mode** (`supabase` is self-contained):
   ```powershell
   python scripts/use_mode.py supabase
   ```
   Expected: `mode supabase: copied .env.supabase.example to .env; restart the stack (supabase stop, supabase start)`.
5. **Start the Supabase stack.** The first run downloads images and takes several minutes:
   ```powershell
   supabase start
   ```
   Expected: it ends with `Started supabase local development setup.` and tables with the Studio URL `http://127.0.0.1:54323`, the Project URL `http://127.0.0.1:54321` and the Database URL `postgresql://postgres:postgres@127.0.0.1:54322/postgres`. Migrations and the seed ran during start.
6. **Look at the keys:**
   ```powershell
   supabase status
   ```
   Expected: the tables of the section above; the **Authentication Keys** table shows `Publishable` and `Secret`.
7. **Create the fixture users** (alice, bob, carol; needed after every `supabase db reset`, which empties Auth):
   ```powershell
   python scripts/create_fixture_users.py
   ```
   Expected: `created alice (a11ce000-0000-4000-8000-000000000001)`, `created bob (...)`, `created carol (...)`, then `fixture users ready: 3`. A second run prints `exists  alice (...)` lines.
8. **Start the proxy:**
   ```powershell
   docker compose -p tasksteams-supabase up -d --wait
   ```
   Expected: the proxy container `tasksteams-supabase-proxy-1` ends as `Healthy` (typical wording).
9. **Call the API:**
   ```powershell
   curl.exe -s http://127.0.0.1:8000/health
   ```
   Expected: `{"status":"ok","version":"1.0.0","database":"up"}`. Then `curl.exe -s -i http://127.0.0.1:8000/v1/me` answers `HTTP/1.1 401` with `Content-Type: application/problem+json`: that is correct, there is no token.

## Check it works

1. All 18 platform checks with Supabase Auth tokens (folder: the project folder, stack and proxy running, fixture users created):
   ```powershell
   python scripts/conformance_supabase.py
   ```
   Expected: 18 lines starting with `PASS` (the first is `PASS  supabase auth keys (1 public key(s): ES256)`) and the last line `18 passed, 0 failed`. The exit code is 0. Running it twice within a minute can show `429`: wait a minute.
2. The database tests:
   ```powershell
   supabase test db
   ```
   Expected (typical `pg_prove` output): three files `ok`, `All tests successful.`, `Tests=41` and `Result: PASS`.
3. Optional, with Keycloak tokens (the clients' mode): chapter 05 Step 4 starts Keycloak from the platform capstone, runs `python scripts/use_mode.py oidc`, restarts the stack and runs the platform script with `POSTGRES_PORT=54322`; it also ends with `18 passed, 0 failed`.

## Get a token and call the API by hand

Chapters 02 to 06 call the API with a bearer token. Run this block once in each terminal where you need it (the stack must be running and the fixture users created). `curl.exe` is the Windows spelling; on macOS and Linux write `curl`.

**PowerShell (any folder)**
```powershell
$status = supabase status -o env | Out-String
$KEY = [regex]::Match($status, 'PUBLISHABLE_KEY="?([^"\r\n]+)').Groups[1].Value
function Get-Token($user, $password) {
    $body = @{ email = "$user@tasksteams.test"; password = $password } | ConvertTo-Json
    (Invoke-RestMethod -Method Post -Uri 'http://127.0.0.1:54321/auth/v1/token?grant_type=password' -Headers @{ apikey = $KEY } -ContentType 'application/json' -Body $body).access_token
}
$BOB = Get-Token 'bob' 'bob-local-fake'
$ALICE = Get-Token 'alice' 'alice-local-fake'
$TOKEN = $BOB
```
**bash (macOS, Linux, Git Bash; needs `python3`)**
```bash
KEY=$(supabase status -o env | grep '^PUBLISHABLE_KEY=' | cut -d= -f2- | tr -d '"')
get_token() { curl -s "http://127.0.0.1:54321/auth/v1/token?grant_type=password" -H "apikey: $KEY" -H "Content-Type: application/json" -d "{\"email\":\"$1@tasksteams.test\",\"password\":\"$2\"}" | python3 -c "import sys,json;print(json.load(sys.stdin)['access_token'])"; }
BOB=$(get_token bob bob-local-fake)
ALICE=$(get_token alice alice-local-fake)
TOKEN=$BOB
```
Expected: no output. Check: `$TOKEN.Length` (bash: `echo ${#TOKEN}`) prints a number of several hundred. `$KEY` (bash: `echo $KEY`) prints `sb_publishable_...`. `$BOB` (also `$TOKEN`) is bob's access token and `$ALICE` alice's; each is valid 5 minutes: run the block again when a call answers 401. If `Invoke-RestMethod` says `invalid_credentials` the fixture users do not exist: `python scripts/create_fixture_users.py`.

Using a token (the same pattern everywhere): PowerShell `curl.exe -s http://127.0.0.1:8000/v1/me -H "Authorization: Bearer $TOKEN"`; bash `curl -s http://127.0.0.1:8000/v1/me -H "Authorization: Bearer $TOKEN"`. For a request with a JSON body, PowerShell pipes the body into `curl.exe` (this avoids quoting problems): `'{"name":"x"}' | curl.exe -s -i -X POST <url> -H "Content-Type: application/json" --data-binary "@-"`; bash uses `-d '{"name":"x"}'`.

## Which client works with it

The existing clients sign in with PKCE against Keycloak, so the function must run in token mode `oidc` for them (mode `supabase` issues tokens that none of them can obtain). Their API base URL is already `http://localhost:8000`.

| Client | Works | What you set |
|--------|-------|--------------|
| [web-angular](../web-angular/README.md) | yes, mode `oidc` | nothing (`apiBaseUrl` is already `http://localhost:8000`) |
| [web-react](../web-react/README.md) | yes, mode `oidc` | nothing (`VITE_API_BASE_URL`) |
| [mobile-flutter](../mobile-flutter/README.md) | yes, mode `oidc`; the mobile capstone teaches other backends, so this pairing follows from the contract and is not part of its lessons | emulator: `API_BASE_URL` `http://10.0.2.2:8000` and `adb reverse tcp:8180 tcp:8180` |
| [desktop-c](../desktop-c/README.md), [desktop-cpp](../desktop-cpp/README.md) | yes, mode `oidc` | nothing (`TASKS_API_BASE`, `API_BASE_URL`) |
| curl, scripts, your own `supabase-js` client | yes, mode `supabase` | sign in with Supabase Auth and send the access token as a bearer token |

## Stop and clean up

Run these in the project folder. `--no-backup` deletes the local database volume: use it when you are done for good; `supabase stop` alone keeps the data.
```powershell
docker compose -p tasksteams-supabase down -v --remove-orphans
supabase stop --no-backup
```
Expected: the proxy container is `Removed`; the CLI prints `Stopped supabase local development setup.` (typical). If you started Keycloak (chapter 05): `docker compose -p platform down -v --remove-orphans` in the platform folder you started it from. `supabase db reset` (stack running) rebuilds the database from the migrations and the seed and empties Auth: run `create_fixture_users.py` again afterwards.

## Troubleshooting

| Symptom (typical message) | Cause | Fix |
|---------------------------|-------|-----|
| `error during connect`, `Cannot connect to the Docker daemon` | Docker Desktop is not running | start it, wait until it reports running, retry |
| `supabase : The term 'supabase' is not recognized` (Windows), `command not found: supabase` | the CLI is not on `PATH` or the terminal is older than the install | open a new terminal; `scoop list` must show `supabase`; otherwise repeat the install |
| `python` opens the Microsoft Store (Windows) | the Store alias shadows Python | use `py`, or turn off the alias in **Settings, Apps, Advanced app settings, App execution aliases** |
| `supabase start` fails naming `signing_keys.json` | `signing_keys_path` is set but the file does not exist | `python scripts/make_signing_key.py` |
| `Bind for ...:54322 failed: port is already allocated`, `address already in use` | another stack or Postgres uses the port | see the ports table; `supabase stop` in the other project |
| `502 Bad Gateway` from port 8000 | the Supabase stack is stopped, or the proxy cannot reach `host.docker.internal:54321` | `supabase status`; Linux: keep the `extra_hosts` line of `docker-compose.yml` |
| function log: `missing environment variable ...` | `supabase/functions/.env` is missing or the stack was not restarted | `python scripts/use_mode.py supabase`, `supabase stop`, `supabase start`; read the log with `docker logs supabase_edge_runtime_tasksteams-supabase` |
| `401` with `The access token is invalid or expired.` | tokens last 5 minutes, or the mode and the token issuer differ | sign in again; check `AUTH_MODE` against the token source (`inspect_token.py`) |
| `sign-in answered HTTP 400 ... invalid_credentials` | the fixture users do not exist (a reset empties Auth) | `python scripts/create_fixture_users.py` |
| `429` with `Retry-After` | the per-minute request budget was used | wait one minute |
| Keycloak is slow or `token endpoint answered 400` (mode `oidc`) | Keycloak needs time at the first start | `docker compose -p platform up -d --wait keycloak` returns when it is `Healthy`; wait for it |
| browser: `blocked by CORS policy` | the page is not at `http://localhost:4200` or `http://localhost:5173` (`127.0.0.1` is not allowed) | open the app at `localhost` |
| a parse error in the proxy log, or values ending in `\r` in `supabase/functions/.env` (typical symptom of Windows line endings) | files saved with CRLF endings | save `proxy/Caddyfile` and the `.env` files with LF endings (VS Code: click `CRLF` in the status bar, choose `LF`); clone with `git config --global core.autocrlf input` |
| `.\set-env.ps1 cannot be loaded because running scripts is disabled` | PowerShell execution policy | `Set-ExecutionPolicy -Scope CurrentUser RemoteSigned`, then dot-source it again |
