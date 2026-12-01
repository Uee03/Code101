---
track: supabase
level: 201
phase: 1
phase_name: local-development-and-migrations
lesson: 01
title: "Local development with the CLI"
time: 60 min
prerequisites: [supabase.101.3.08]
versions: { supabase_cli: "3.5.0", supabase_js: "2.120.0", node: ">=22", docker: "Docker Desktop or a Docker-compatible runtime" }
verified: not yet run
source: source/supabase/201-hero-to-super-hero/phase-1-local-development-and-migrations/01-local-development-with-the-cli/
assets: []
---

# 01. Local development with the CLI

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

## What you will be able to do
- Describe what `supabase start` runs, and which port serves which service.
- Read `config.toml` and say what each key you touch does.
- Start, inspect, stop and reset the local stack, and know what each command keeps or deletes.
- Decide when to use the local stack, a hosted dev project or neither.

## Recap
1. Which key may ship in browser code, and which never? <details><summary>Answer</summary>The publishable key may; the secret key never.</details>
2. What is the difference between `stop` and `stop --no-backup`? <details><summary>Answer</summary>`stop` keeps the data volumes; `--no-backup` deletes them.</details>
3. Where do the rules that keep users' rows apart live? <details><summary>Answer</summary>In the database: grants and Row Level Security policies.</details>

## Why it matters
A chef tests a new recipe in a test kitchen, not in the restaurant during dinner service. The local stack is your test kitchen: the same appliances (Postgres, Auth, Storage, Realtime, Edge Functions) on your own counter, free, fast to wipe and impossible to break for real customers. Level 201 builds one project, a multi-tenant task board, and every step is reproducible from files in Git. This lesson sets up the project and explains what is running, so that a stuck stack never feels like magic.

## What you will build
A fresh project folder `supabase-201` with a running stack, a `.env` file with both keys, a small health script that shows what the gateway does with and without a key, and an understanding of the ports and containers behind it.

## Before you start
- Time: about 60 minutes. Supabase 101 finished (or equivalent). Docker running, Node.js 22 or newer.
- Stop the 101 stack first (`npx supabase stop` in `supabase-101`), because two projects cannot use the same ports at the same time.
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/supabase/201-hero-to-super-hero/phase-1-local-development-and-migrations/01-local-development-with-the-cli/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).
- Recommended, not required: [Databases 201](../../../databases/README.md) (schemas, roles, RLS in depth).

## Steps

### Step 1. Create the project folder and install the tools
**Windows PowerShell**
```powershell
mkdir $HOME\code101\supabase-201
cd $HOME\code101\supabase-201
```

**macOS / Linux**
```bash
mkdir -p ~/code101/supabase-201
cd ~/code101/supabase-201
```
Create these files.

**File: `package.json`**
```json
{
  "name": "supabase-201",
  "private": true,
  "version": "1.0.0",
  "type": "module",
  "dependencies": {
    "@supabase/supabase-js": "2.120.0"
  },
  "devDependencies": {
    "supabase": "3.5.0"
  }
}
```

**File: `.gitignore`**
```text
node_modules
.env
supabase/.temp
supabase/functions/.env
*.log
```
`supabase/functions/.env` is already listed: lesson 07 stores function secrets there. Ignore secret files **before** they exist, so one careless `git add .` cannot commit them.

```powershell
npm install --no-audit --no-fund
npx supabase init
npx supabase config convert --to toml
```
Skip the last command if `supabase/config.toml` already exists (older CLIs write TOML directly). Expected result: `node_modules`, `package-lock.json` and a `supabase` folder with `config.toml`.

### Step 2. Read and edit config.toml
`supabase/config.toml` is the whole configuration of your local stack. The generated file is long and commented. Change `project_id` and make sure analytics are off. The other keys below are defaults; read them, because later lessons change a few.

**File: `supabase/config.toml` (excerpt: the keys this lesson reads; keep your generated file and change only `project_id` and `analytics`)**
```toml
# Excerpt: the keys this lesson reads. Keep your generated file; change only project_id and analytics.
project_id = "supabase-201"

[api]
enabled = true
port = 54321
schemas = ["public", "storage", "graphql_public"]
extra_search_path = ["public", "extensions"]
max_rows = 1000

[db]
port = 54322

[db.seed]
enabled = true
sql_paths = ["./seed.sql"]

[studio]
enabled = true
port = 54323

[analytics]
enabled = false
```
- `project_id`: names the stack. It appears in every container and volume name, which lets two projects coexist on disk (not at the same time on the same ports).
- `[api] port`: the one address your apps use (`http://127.0.0.1:54321`). Behind it a gateway routes to the services.
- `[api] schemas`: the Postgres schemas the Data API exposes. **Whatever is in these schemas is reachable from the internet** (once granted). Lesson 09 trims this list.
- `[api] extra_search_path`: schemas added to every request's `search_path`.
- `[api] max_rows`: the most rows one request may return, a cheap guard against "select everything" abuse.
- `[db] port`: Postgres itself, for tools such as `psql` (`postgresql://postgres:postgres@127.0.0.1:54322/postgres`; local-only credentials).
- `[db.seed]`: after `db reset`, the files listed in `sql_paths` run. Lesson 02 uses `seed.sql`.
- `[studio] port`: the dashboard. `[analytics] enabled = false`: no log services, which saves memory and avoids exposing the Docker daemon on Windows.

### Step 3. Add the environment file
**File: `.env.example`**
```text
# Local development only. Copy this file to .env and fill in the values printed by: npx supabase status
SUPABASE_URL=http://127.0.0.1:54321
SUPABASE_PUBLISHABLE_KEY=paste-the-publishable-key-here
# The secret key skips every policy. Use it only in scripts on your own machine, never in a browser app, never in Git.
SUPABASE_SECRET_KEY=paste-the-secret-key-here
```
Copy it to `.env` (`Copy-Item .env.example .env` on Windows, `cp .env.example .env` elsewhere) and paste the **Publishable** and **Secret** values after you start the stack in the next step.

### Step 4. Start the stack and read what it printed
```powershell
npx supabase start
npx supabase status
```
Expected output: the same boxes as in 101 lesson 01 (Development Tools, APIs, Database, Authentication Keys). The first run downloads the images again only if they are not on disk. Paste the keys into `.env`.

### Step 5. See the containers
```powershell
docker ps --filter name=supabase-201 --format "{{.Names}}"
```
Expected result (typical shape; names vary by CLI version, and some containers only exist when their service is on): one container per service, each name ending in `supabase-201`, for example:
```text
supabase_studio_supabase-201
supabase_edge_runtime_supabase-201
supabase_storage_supabase-201
supabase_rest_supabase-201
supabase_auth_supabase-201
supabase_kong_supabase-201
supabase_db_supabase-201
```
and more (Realtime, pg_meta, mail, image proxy). This is the complete list of moving parts. When something breaks, `docker logs supabase_auth_supabase-201` (use the name from your list) shows that service's own messages.

```mermaid
flowchart LR
  client["Browser, script or Edge Function"] -->|":54321 apikey + JWT"| kong["Gateway (Kong)"]
  kong --> auth["Auth (GoTrue)"]
  kong --> rest["Data API (PostgREST)"]
  kong --> rt["Realtime"]
  kong --> st["Storage"]
  kong --> fn["Edge Runtime"]
  auth --> db[("Postgres :54322")]
  rest --> db
  rt --> db
  st --> db
  studio["Studio :54323"] --> pgmeta["pg_meta"] --> db
```

### Step 6. Write the health script
**File: `scripts/check-stack.mjs`**
```javascript
const url = process.env.SUPABASE_URL;
const key = process.env.SUPABASE_PUBLISHABLE_KEY;

if (!url || !key) {
  console.error('Missing SUPABASE_URL or SUPABASE_PUBLISHABLE_KEY. Did you create .env?');
  process.exit(1);
}

async function check(name, path, headers) {
  const response = await fetch(`${url}${path}`, { headers });
  console.log(`${name}: HTTP ${response.status}`);
  return response;
}

await check('Auth health with a key', '/auth/v1/health', { apikey: key });
await check('Auth health without a key', '/auth/v1/health', {});
const settings = await check('Auth settings', '/auth/v1/settings', { apikey: key });
const body = await settings.json();
console.log('Email sign-in enabled:', body.external.email);
```

## Run it
**Predict first:** two requests go to the same address; one carries the key and one does not. Which numbers do you expect?

```powershell
node --env-file=.env scripts/check-stack.mjs
```
Expected output (the second line is the typical gateway answer for a request without a key):
```text
Auth health with a key: HTTP 200
Auth health without a key: HTTP 401
Auth settings: HTTP 200
Email sign-in enabled: true
```

## How it works
- **One gateway, many services.** Everything your app calls goes to `:54321`. The gateway checks the `apikey` header, then forwards by path prefix: `/auth/v1`, `/rest/v1`, `/realtime/v1`, `/storage/v1`, `/functions/v1`. The 401 without a key comes from the gateway, before any service runs.
- **State lives in Docker volumes**, named after `project_id`. `supabase stop` stops containers and leaves the volumes: tables, users and files are still there tomorrow. `supabase stop --no-backup` deletes the volumes: the next `start` is a brand new database. `supabase db reset` keeps the stack running but rebuilds the database from migrations and `seed.sql` (lesson 02).
- **Configuration changes need a restart** of the stack (`stop`, then `start`) for most keys. Data is not lost by that.
- **Keys are generated by the CLI** for local use only. They are not secrets in the production sense (anybody on your machine can read them), but treat the habit as real: the publishable key may go to a browser, the secret key stays in scripts that run on your machine, and `.env` never goes into Git.
- **`-x` skips services.** `npx supabase start -x imgproxy,mailpit` leaves out containers you do not need to save memory (the valid names are in `npx supabase start --help`).
- **`db query`** runs SQL from the command line: `npx supabase db query "select now()"`; add `-f file.sql` to run a file. It runs against the local database by default. Remember CLI 3 changed the targeting flags: add `--remote` to act on a linked hosted project instead.

> **Why this, not that.**
> *Local stack vs a hosted dev project.* Local is free, offline, and resettable in seconds, and mistakes cannot reach real data; but it needs Docker and RAM, and a few features (for example branching, some dashboard settings and log analysis) only exist on the platform. Hosted dev projects are closest to production, but each costs setup and shared state makes tests flaky. Use local for daily work and a hosted staging project for the final check.
> *Project-local CLI (`npx supabase`) vs global install.* A pinned project-local version means everyone and the CI use the same CLI; a global install is shorter to type but drifts.
> *`config.toml` vs `config.jsonc`.* CLI 3.4 and later write JSONC by default; both hold the same keys and TOML is what most guides show. A JSON file takes precedence over TOML, so never keep both.

**Common misconception:** "the local stack is a different product from the hosted one." It is the same open source services in containers, so what works locally almost always works hosted; the differences are in scale, backups and platform features.

## Try it
Starter: `exercise/starter/scripts/exercise.mjs` (copy it into `scripts`).
1. **Guided.** Do the two TODOs so the script prints the container names sorted, one per line, then `Containers: N`. Run it.
2. **Change.** Run `npx supabase stop`, then `npx supabase start -x imgproxy,mailpit`, and run the script again. By how much did the count change, and which feature of your stack is now missing?
3. **Stretch (optional).** A teammate says "just use one shared hosted project for everyone's development". Write down three problems you expect and one situation where you would agree with them.

<details><summary>Solution</summary>

**File: `exercise/solution/scripts/exercise.mjs`**
```javascript
import { execFileSync } from 'node:child_process';

const output = execFileSync(
  'docker',
  ['ps', '--filter', 'name=supabase-201', '--format', '{{.Names}}'],
  { encoding: 'utf8' },
);

const names = output.split('\n').filter((line) => line.trim() !== '');

for (const name of names.sort()) {
  console.log(name);
}
console.log('Containers:', names.length);
```
Expected output: your container names in alphabetical order and `Containers: N` (about ten, depending on the version). Rung 2: two fewer containers; without Mailpit, sign-up e-mails are not caught, and without the image proxy, Storage image transformations are unavailable. Rung 3: shared state (one person's reset or migration breaks everyone), cost and quota use, secrets and data shared across people, and no way to test a destructive migration; agree when you need a realistic copy for a demo or a platform-only feature.

</details>

## Check yourself
1. Which port do apps use, and which does `psql` use? <details><summary>Answer</summary>`54321` for apps (the gateway); `54322` for Postgres.</details>
2. Why did the request without a key return 401 and not the health JSON? <details><summary>Answer</summary>The gateway checks the `apikey` header before routing.</details>
3. After `supabase stop --no-backup` then `supabase start`, are your tables there? <details><summary>Answer</summary>No. The volumes were deleted, so the database starts empty (migrations and seed apply only after `db reset` or on a fresh start with migrations present).</details>
4. A config change does not take effect. What do you try first? <details><summary>Answer</summary>Restart the stack: `npx supabase stop`, then `npx supabase start`.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| `port is already allocated` (typical message) | Another Supabase project (for example `supabase-101`) still runs | `npx supabase stop` in that folder, or `npx supabase stop --all` |
| The stack is slow or containers restart | Not enough RAM given to Docker | Give Docker more memory; start with `-x` to skip services you do not need |
| `supabase config convert` says a `config.toml` already exists (typical message) | You have both a JSON file and a TOML file | Keep one; the JSON file wins while it exists |
| `Auth health with a key: HTTP 401` | A wrong or empty key in `.env` | Copy the Publishable key again from `npx supabase status` |
| `Missing SUPABASE_URL or SUPABASE_PUBLISHABLE_KEY. Did you create .env?` | No `.env`, or the command lacks `--env-file=.env` | Create `.env` and run the command exactly as shown |
| `docker: command not found` or the Docker daemon is unreachable (typical message) | Docker is not installed or not running | Start Docker Desktop |

## Best practice
Pin the CLI version in `package.json`, keep `config.toml` and the migrations in Git, keep every `.env` out of Git, and give new teammates one command sequence (`npm install`, `npx supabase start`) to a working stack. Source: Supabase, "Supabase CLI" https://supabase.com/docs/guides/local-development/cli/getting-started

## Going further
- CLI configuration reference: https://supabase.com/docs/guides/local-development/cli/config
- The Tasks and Teams platform ([capstones/platform](../../../../capstones/platform/README.md)) is the target of this level; a Supabase-backed capstone is planned at [capstones/backend-supabase](../../../../capstones/backend-supabase/README.md).
- Docker concepts (containers, volumes, ports): [Docker 101](../../../docker/README.md).

## Summary
- You described the services behind `supabase start` and the ports they use.
- You read the `config.toml` keys the next lessons rely on.
- You started, inspected, stopped and reset the stack, and know which commands delete data.
- You compared the local stack with a hosted dev project.

## Next lesson
02. Migrations and environments: turn schema changes into versioned files, reset the database from them, and see how they reach staging and production.
