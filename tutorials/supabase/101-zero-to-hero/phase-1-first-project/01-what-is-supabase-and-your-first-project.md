---
track: supabase
level: 101
phase: 1
phase_name: first-project
lesson: 01
title: "What is Supabase, and your first project"
time: 75 min
prerequisites: [none]
versions: { supabase_cli: "3.5.0", supabase_js: "2.120.0", node: ">=22", docker: "Docker Desktop or a Docker-compatible runtime" }
verified: not yet run
source: source/supabase/101-zero-to-hero/phase-1-first-project/01-what-is-supabase-and-your-first-project/
assets: []
---

# 01. What is Supabase, and your first project

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

## What you will be able to do
- Explain in your own words what Supabase gives you (a database, sign-in, file storage, live updates and small server functions behind one web address).
- Start a complete Supabase project on your own computer and stop it again.
- Find the project URL and the publishable key, and say why the secret key must never reach a browser.
- Run a small Node script that talks to your project.

## Recap
None, this is the start of the track.

## Why it matters
Think of opening a small shop. You could build the building yourself: wire the electricity, install the plumbing, build a safe, hire a receptionist. Or you could rent a shop that comes with all of it, and you only decide what to sell. **Supabase** is the rented shop for app builders. It gives every project a **Postgres database** (the filing cabinet), **Auth** (the receptionist who checks who you are), **Storage** (the storage room for files), **Realtime** (the intercom that tells everyone when something changes) and **Edge Functions** (a small back office where your own server code runs). All of it is reached through one web address. You still design the shop: the tables, the rules and the screens.

## What you will build
A project folder on your computer with the Supabase **command line tool** (the CLI), a complete Supabase stack running in Docker, a `.env` file with your project address and key, and a script that asks the sign-in service whether it is healthy.

## Before you start
- Time: about 75 minutes, most of it waiting for the first download of the Docker images (a few minutes to a quarter of an hour, depending on your connection).
- A computer with **Docker** running. If you have never used it, read [Docker 101, lesson 01](../../../docker/101-zero-to-hero/phase-1-containers/01-what-is-a-container.md) first (10 minutes). Docker Desktop on Windows, macOS and Linux works; other Docker-compatible tools are listed in the [Supabase local development guide](https://supabase.com/docs/guides/local-development). The full stack wants roughly 7 GB of free RAM.
- **Node.js 22 or newer** and npm (from Web 101). Check with `node --version`: it must print `v22` or higher.
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/supabase/101-zero-to-hero/phase-1-first-project/01-what-is-supabase-and-your-first-project/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).
- Recommended, not required: Web 101 (HTML, CSS, TypeScript, npm) and [Databases 101](../../../databases/101-zero-to-hero/phase-1-first-queries/01-what-a-database-is.md).

**Terms you will meet** (each is explained where it first appears): *Postgres*, *API*, *CLI*, *container*, *project URL*, *publishable key*, *secret key*, *environment variable*.

## Steps

### Step 1. Check your tools
Open a terminal. On Windows use PowerShell; on macOS or Linux use Terminal. The text before the `>` or `$` is your current folder.

```powershell
node --version
docker info
```
Expected result: `node --version` prints a version such as `v22.x.x` or higher. `docker info` prints many lines starting with `Client:` and `Server:`. If `docker info` ends with an error such as "Cannot connect to the Docker daemon" (typical message), start Docker Desktop, wait until it says it is running, and try again.

> **Windows note.** If PowerShell says `npm.ps1 cannot be loaded because running scripts is disabled on this system`, type `npm.cmd` and `npx.cmd` instead of `npm` and `npx` in every command of this track.

### Step 2. Make your project folder
Pick a place for your work, for example your home folder, and make a folder called `supabase-101`.

**Windows PowerShell**
```powershell
mkdir $HOME\code101\supabase-101
cd $HOME\code101\supabase-101
```

**macOS / Linux**
```bash
mkdir -p ~/code101/supabase-101
cd ~/code101/supabase-101
```
If you lose your place later, run the same `cd` command again. Open this folder in your editor (for example VS Code: **File, Open Folder**).

### Step 3. Describe the project with package.json
A **package.json** file tells npm which tools your project needs. Create it in the project folder.

**File: `package.json`**
```json
{
  "name": "supabase-101",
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
- `"private": true` stops you from publishing the folder to npm by accident.
- `"type": "module"` lets your scripts use `import` and top-level `await`.
- `@supabase/supabase-js` is the **client library**: JavaScript code that talks to your project. `2.120.0` was the latest version when this lesson was written (teaching version).
- `supabase` (in `devDependencies`, the tools you only need while developing) is the **CLI**: the command line program that runs the stack on your computer. `3.5.0` was the latest stable release of the CLI when this lesson was written (teaching version). Newer versions may print slightly different text.

### Step 4. Install the packages
```powershell
npm install --no-audit --no-fund
```
Expected result: npm prints a line like `added NN packages` and creates `node_modules` and `package-lock.json`. Then check the CLI:

```powershell
npx supabase --version
```
Expected output (the number is the version you pinned):
```text
3.5.0
```
`npx supabase` means "run the `supabase` program that is installed in this project". The project-local install keeps everybody on the same CLI version. If you installed the CLI globally (Scoop, Homebrew), you may leave `npx` off, but this track always writes `npx supabase`.

### Step 5. Create the Supabase project files
```powershell
npx supabase init
```
Expected result (typical text): the command finishes without errors and a new folder `supabase` appears. Since CLI 3.4 it contains `config.jsonc`; older CLIs create `config.toml`. Both files hold the **configuration**: the settings of your local stack (ports, sign-in rules and so on).

This track edits `config.toml` because TOML is what most Supabase guides show. If you have `supabase/config.jsonc`, convert it once:

```powershell
npx supabase config convert --to toml
```
Expected result: `supabase/config.toml` exists, and the old file is kept as a backup (for example `config.jsonc.bak`). If `supabase/config.toml` already existed, skip this step.

### Step 6. Edit the configuration
Open `supabase/config.toml`. It is a long file; nearly every line is a comment (starting with `#`) that documents a setting. You only need two settings now. Find them and make them look like this.

**File: `supabase/config.toml` (excerpt: only the keys this lesson uses; keep the rest of your generated file)**
```toml
# Excerpt: only the keys this lesson uses. Keep your generated file and edit these two keys in it.
project_id = "supabase-101"

[analytics]
enabled = false
```
- `project_id` names your local stack. Docker containers and volumes are named after it, so two projects do not mix. `init` fills it with the folder name; we set it explicitly.
- `[analytics] enabled = false` switches off the log-collecting services. They use more memory, and on Windows they want the Docker daemon opened on a network port, which is a security risk we do not take. Studio's *Logs* pages will be empty. Everything else works.

Do not copy the first comment line into your real file unless you like it; it is there for the pack.

### Step 7. Start the stack
```powershell
npx supabase start
```
The first run downloads many **container images**. A **container** is a small, isolated program package that Docker runs; an **image** is the recipe it starts from. This is the long wait. Later starts take under a minute.

Expected output (typical shape, abridged; yours shows your own keys):
```text
Started supabase local development setup.

╭──────────────────────────────────────╮
│ 🔧 Development Tools                 │
├─────────┬────────────────────────────┤
│ Studio  │ http://127.0.0.1:54323     │
│ Mailpit │ http://127.0.0.1:54324     │
│ MCP     │ http://127.0.0.1:54321/mcp │
╰─────────┴────────────────────────────╯

╭──────────────────────────────────────────────────────╮
│ 🌐 APIs                                              │
├────────────────┬─────────────────────────────────────┤
│ Project URL    │ http://127.0.0.1:54321              │
│ REST           │ http://127.0.0.1:54321/rest/v1      │
│ GraphQL        │ http://127.0.0.1:54321/graphql/v1   │
│ Edge Functions │ http://127.0.0.1:54321/functions/v1 │
╰────────────────┴─────────────────────────────────────╯
```
and further down a **Database** box with `postgresql://postgres:postgres@127.0.0.1:54322/postgres` and an **Authentication Keys** box with a *Publishable* key (starts with `sb_publishable_`) and a *Secret* key (starts with `sb_secret_`). The boxes are from the official guide; your CLI may order them differently. Show them again at any time with `npx supabase status`.

> **Which key is which?** The **publishable key** identifies your app to the project. It is *meant* to be public: it sits in the browser code. What a visitor may do with it is decided by the database rules you write (lessons 05 and later). The **secret key** skips those rules completely. It belongs only on servers you control. Never paste it into browser code, a chat or a Git repository. Older projects call the same two keys `anon` and `service_role`; the idea is identical.

### Step 8. Look around Studio
Open **Studio**, the control panel of your project, at `http://127.0.0.1:54323`. In the left sidebar you will find (names may vary slightly between versions) the **Table Editor** (your tables as a spreadsheet), the **SQL Editor**, **Authentication**, **Storage**, **Edge Functions** and **Realtime**. Click through each page, change nothing. You are looking at the five rooms of the shop. The Mailpit address (`http://127.0.0.1:54324`) shows e-mails your local project "sends", for example sign-up e-mails; no real mail leaves your computer.

### Step 9. Keep the address and key in a .env file
An **environment variable** is a named value that a program reads from its surroundings instead of from its code. A **.env file** is a text file that lists such values. Secrets and addresses belong there, not in code. Create the example file (it is safe to share) and a `.gitignore` that keeps the real `.env` out of Git.

**File: `.env.example`**
```text
# Copy this file to .env, then replace the key with the "Publishable" value printed by: npx supabase status
SUPABASE_URL=http://127.0.0.1:54321
SUPABASE_PUBLISHABLE_KEY=paste-the-publishable-key-here
```

**File: `.gitignore`**
```text
node_modules
.env
supabase/.temp
*.log
```
Now copy the example to a real `.env` and replace the key.

**Windows PowerShell**
```powershell
Copy-Item .env.example .env
```

**macOS / Linux**
```bash
cp .env.example .env
```
Open `.env`, delete the whole `paste-the-publishable-key-here` text and paste the **Publishable** key from `npx supabase status` after `SUPABASE_PUBLISHABLE_KEY=`. No quotes, no spaces. Never put the secret key in this file in this lesson.

### Step 10. Write the check script
**File: `scripts/01-check.mjs`**
```javascript
const url = process.env.SUPABASE_URL;
const key = process.env.SUPABASE_PUBLISHABLE_KEY;

if (!url || !key) {
  console.error('Missing SUPABASE_URL or SUPABASE_PUBLISHABLE_KEY. Did you create .env?');
  process.exit(1);
}

const response = await fetch(`${url}/auth/v1/health`, { headers: { apikey: key } });
const body = await response.json();

console.log(`Project URL: ${url}`);
console.log(`Auth service answered with HTTP ${response.status}`);
console.log(`Auth service name: ${body.name}`);
```

## Run it
**Predict first:** the script sends one request to the sign-in service. What HTTP status number do you expect when everything is fine? (Hint: `200` means "OK".)

**Folder: `supabase-101`**
```powershell
node --env-file=.env scripts/01-check.mjs
```
`--env-file=.env` makes Node load your `.env` file into `process.env` before the script starts.

Expected output (the service name is what the sign-in service calls itself; typical value shown):
```text
Project URL: http://127.0.0.1:54321
Auth service answered with HTTP 200
Auth service name: GoTrue
```

## How it works
- **Postgres** is the database underneath everything. Supabase did not invent a new database; it wraps the best-known open source one with friendly services. Your data stays portable.
- An **API** (application programming interface) is a set of web addresses a program can call. Your project exposes one address, the **project URL**, and routes requests by path: `/auth/v1/...` goes to Auth, `/rest/v1/...` to the database API (lesson 03), `/storage/v1/...` to Storage, `/realtime/v1/...` to Realtime, `/functions/v1/...` to Edge Functions. In front of them sits a **gateway** that checks the `apikey` header first.
- The script reads the two environment variables, refuses to run if one is missing, calls `GET /auth/v1/health` with the `apikey` header, and prints three facts. `fetch` is built into Node.
- `supabase start` runs about a dozen containers. `supabase stop` stops them and keeps your data in Docker volumes; the *Clean up* section below shows how to delete everything.

```mermaid
flowchart LR
  app["Your app or script"] -->|"URL + publishable key"| gw["Gateway"]
  gw --> auth["Auth"]
  gw --> rest["Database API"]
  gw --> storage["Storage"]
  gw --> rt["Realtime"]
  gw --> fn["Edge Functions"]
  auth --> db[("Postgres")]
  rest --> db
  storage --> db
  rt --> db
```

**Common misconception:** "Supabase is a database." The database is the centre, but the value is the services around it that already speak to each other: Auth knows your users, Storage and Realtime obey the same database rules.

## Clean up (do this when you finish for the day)
Stopping keeps your tables and users (they live in Docker volumes), so you can continue tomorrow:

```powershell
npx supabase stop
```
If you want to throw everything away, including the data (start fresh, or free the disk), use:

```powershell
npx supabase stop --no-backup
```
Expected result: Docker removes the containers; with `--no-backup` it also deletes the data volumes. Check with `docker ps`: it lists no `supabase_*` containers. The downloaded images stay on disk for the next start. Start again with `npx supabase start`.

## Alternative: a hosted project (this lesson only)
You can also use Supabase's own servers instead of Docker: sign up at https://supabase.com, create a project (the free plan is enough; choose the region near you; save the database password in a password manager), open **Project Settings, API Keys** (or the **Connect** dialog), and copy the **Project URL** and the **publishable key** into `.env`. The same script works. Why the rest of the track is local-first: it needs no account, is free, can be reset in seconds, and mistakes cannot touch real data. Hosted free projects have limits (for example they can be paused after a period of inactivity); check the current plan page. Lessons from 02 on assume the local stack; every SQL file works unchanged in the hosted SQL Editor.

## Try it
Starter: `exercise/starter/scripts/exercise.mjs` (copy the file into your `scripts` folder).
1. **Guided.** Finish the three TODOs so the script prints `Host: 127.0.0.1:54321` and `Healthy: true`.
2. **Change.** Put a wrong key into `.env` (change one letter), run the script again and predict the HTTP status before you look. Then put the right key back. Why did the gateway answer the way it did?
3. **Stretch (optional).** Two people share a Git repository for this project. Which of `.env`, `.env.example`, `.gitignore` and `supabase/config.toml` would you commit, and where would you tell a new teammate to find the key? There is no single answer; write down your rule in two sentences.

<details><summary>Solution</summary>

**File: `exercise/solution/scripts/exercise.mjs`**
```javascript
const url = process.env.SUPABASE_URL;
const key = process.env.SUPABASE_PUBLISHABLE_KEY;

if (!url || !key) {
  console.error('Missing SUPABASE_URL or SUPABASE_PUBLISHABLE_KEY. Did you create .env?');
  process.exit(1);
}

const parsed = new URL(url);

const response = await fetch(`${url}/auth/v1/health`, { headers: { apikey: key } });

console.log(`Host: ${parsed.host}`);
console.log(`Healthy: ${response.ok}`);
```
Expected output:
```text
Host: 127.0.0.1:54321
Healthy: true
```
`new URL(...)` splits an address into parts; `.host` is the machine name plus port. `response.ok` is `true` for any 2xx status. Rung 2: a wrong key makes the gateway answer with status `401` (not allowed), so `Healthy: false` (typical). Rung 3: commit `.env.example`, `.gitignore` and `supabase/config.toml` (no secrets in them); never commit `.env`; tell the teammate to run `npx supabase status` after `npx supabase start`, because local keys come from their own stack.

</details>

## Check yourself
1. Name three services that Supabase adds around the Postgres database. <details><summary>Answer</summary>For example Auth (sign-in), Storage (files), Realtime (live updates), Edge Functions (server code), and the database API.</details>
2. Which key may appear in browser code, and which must not? <details><summary>Answer</summary>The publishable key may. The secret key bypasses the database rules and must stay on servers you control.</details>
3. The script prints `Auth service answered with HTTP 401`. What is the most likely cause? <details><summary>Answer</summary>The `apikey` is wrong, empty or has stray quotes or spaces in `.env`.</details>
4. What is the difference between `npx supabase stop` and `npx supabase stop --no-backup`? <details><summary>Answer</summary>`stop` keeps your data volumes; `--no-backup` deletes them as well.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| `npm.ps1 cannot be loaded because running scripts is disabled on this system` (typical message) | PowerShell blocks npm's script wrapper | Use `npm.cmd` and `npx.cmd`, or ask your administrator to change the execution policy for your user |
| `Cannot connect to the Docker daemon` (typical message) | Docker is not running | Start Docker Desktop, wait until it is running, run the command again |
| The CLI says the project is not initialised, or asks whether you ran `supabase init` (typical message) | You are in the wrong folder | `cd` into `supabase-101`, the folder that contains the `supabase` folder |
| `port is already allocated` or a similar message about ports 54321 to 54324 (typical message) | Another stack or program uses the port | Run `npx supabase stop` in the other project, or close the program using the port |
| `Missing SUPABASE_URL or SUPABASE_PUBLISHABLE_KEY. Did you create .env?` | `.env` missing or you forgot `--env-file=.env` | Copy `.env.example` to `.env` and run the command exactly as shown |
| `node: .env: not found` (typical message) | The command runs in a folder without a `.env` file | `cd` into the project folder first |
| `Auth service answered with HTTP 401` | Wrong or malformed key in `.env` | Copy the Publishable key again; no quotes, no spaces |

## Best practice
Keep addresses and keys in an environment file that Git ignores, commit only a `.env.example` with fake values, and never use the secret key in code that runs in a browser. Source: Supabase, "API keys" https://supabase.com/docs/guides/getting-started/api-keys

## Going further
- The official local development guide: https://supabase.com/docs/guides/local-development
- Lesson 201.01 explains what each started container does and how to read the whole `config.toml`.
- The Tasks and Teams platform ([capstones/platform](../../../../capstones/platform/README.md)) is the kind of app a Supabase project can back; a Supabase-backed capstone is planned at [capstones/backend-supabase](../../../../capstones/backend-supabase/README.md).

## Summary
- You explained what Supabase adds around Postgres.
- You started and stopped a full Supabase stack on your computer.
- You found the project URL and publishable key and learned why the secret key stays on servers.
- You ran a script that called the project through the gateway.

## Next lesson
02. Tables and the SQL editor: make your first table, switch on its safety rules, and add rows in Studio.
