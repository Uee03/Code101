---
track: react
level: 201
phase: 2
phase_name: http-and-auth
lesson: 04
title: "A typed API client: openapi-typescript and openapi-fetch"
time: 75 min
prerequisites: [react.201.1.03]
versions: { node: "26.13.1", npm: "11.20.0", react: "19.3.1", vite: "8.3.8", typescript: "5.9.3", openapi-typescript: "7.13.0", openapi-fetch: "0.17.0", tanstack-query: "5.108.3" }
verified: 2026-12-06 on Windows 11, Node 26.13.1 (run by the maintainer)
source: source/react/201-hero-to-super-hero/phase-2-http-and-auth/04-typed-api-client/
assets: []
---

# 04. A typed API client: openapi-typescript and openapi-fetch


## What you will be able to do
- explain what an **OpenAPI contract** is and why the client is generated from it;
- generate `schema.d.ts` with `openapi-typescript` and call the API through `openapi-fetch`;
- read the `{ data, error, response }` result and say what the type checker now catches;
- name three limits of generated types.

## Recap
1. In lesson 02, why did the key factory matter? <details><summary>Answer</summary>Every file spells the key the same way, so invalidation always matches.</details>
2. What does `fetch` do for a 404? <details><summary>Answer</summary>It resolves with `ok === false`; only network failures reject.</details>

## Why it matters
A hand-written `fetch('/v1/teams?limt=5')` compiles, runs, and quietly returns the wrong thing. If the API describes itself in a machine-readable contract, tools can turn that description into types, and the compiler becomes the first tester of every call: the path, the method, the query parameters, the body and the response are checked before you run anything. The platform of this course publishes exactly one such contract, `openapi.yaml`, that all four backends implement and both web clients consume.

## What you will build
A project `typed-client` that generates `src/api/schema.d.ts` from the platform contract, creates one typed client, shows the API health through a Query hook and makes one typed call to `listTeams` that needs sign-in (it will answer 401 until lesson 06).

## Before you start
- Time: 75 minutes. Prerequisite: [lesson 03](../phase-1-hooks-and-state/03-state-management-options.md). Tools: Node 26.13.1 and npm 11.20.0 (`node --version` prints `v26.13.1`, `npm --version` prints `11.20.0`; install steps in the table of [lesson 01](../phase-1-hooks-and-state/01-hooks-in-depth.md)), VS Code and a browser.
- Folder: `code101/typed-client` (you make it in Step 2).
- A backend is optional. A backend on `http://localhost:8000` makes the health call succeed; without it you see the "not reachable" message, which is also a result worth seeing. Step 7 installs Docker Desktop and starts the backend (about 7 minutes the first time); do it when Steps 1 to 6 are typed in. The contract chapter is `capstones/platform` chapter 1; here you only need to know the contract is one YAML file.
- Unchanged from lesson 01: `vite.config.ts`, `tsconfig.json`, `tsconfig.app.json`, `tsconfig.node.json`, `.gitignore` (full text in [lesson 01, Step 1](../phase-1-hooks-and-state/01-hooks-in-depth.md#step-1-the-project-files)); Step 2 copies them. `src/main.tsx` and `src/styles.css` are shown below.
- Source pack (optional): `source/react/201-hero-to-super-hero/phase-2-http-and-auth/04-typed-api-client/` in https://github.com/Uee03/Code101 holds the finished code, the starter and the solution (**Code > Download ZIP**, or `git clone https://github.com/Uee03/Code101.git`). You can follow without it: every file is shown in full except the generated `src/api/schema.d.ts` and the copied `contract/openapi.yaml`, which Step 3 creates with commands.

## Steps

### Step 1. Why TypeScript 5.9.3 here
Web 101 used TypeScript 7.0.2. This project pins **5.9.3** because `openapi-typescript` 7.13.0 declares the peer range `typescript ^5.x`; the newest compiler is outside what the generator supports. The language you learned is the same; only the version in `package.json` differs.

### Step 2. The folder, package.json and index.html
1. **Make the folder and copy the five unchanged files from `hooks-lab`.** In any terminal:

   **Windows PowerShell**
   ```powershell
   Set-Location "$HOME\code101"
   New-Item -ItemType Directory -Force "typed-client\src\api", "typed-client\src\components", "typed-client\src\hooks", "typed-client\contract" | Out-Null
   foreach ($name in 'vite.config.ts', 'tsconfig.json', 'tsconfig.app.json', 'tsconfig.node.json', '.gitignore') { Copy-Item "hooks-lab\$name" "typed-client\$name" }
   Set-Location typed-client
   ```
   **macOS and Linux**
   ```bash
   cd "$HOME/code101"
   mkdir -p typed-client/src/api typed-client/src/components typed-client/src/hooks typed-client/contract
   for name in vite.config.ts tsconfig.json tsconfig.app.json tsconfig.node.json .gitignore; do cp "hooks-lab/$name" "typed-client/$name"; done
   cd typed-client
   ```
   Check: `Get-ChildItem -Force` (macOS and Linux: `ls -a`) lists the five files, `contract` and `src`. If you did not build `hooks-lab`, create the five files from lesson 01, Step 1 instead.
2. **Open `typed-client` in VS Code** (**File > Open Folder**, then **Terminal > New Terminal**; the prompt ends in `typed-client`) and create the two files below.

The new pieces: `openapi-fetch` (6 kB runtime client), `openapi-typescript` (a development tool that writes types) and three scripts. npm runs `predev` before `dev` and `prebuild` before `build` automatically, so the types are always fresh.

**File: `package.json`**
```json
{
  "name": "typed-client",
  "private": true,
  "version": "1.0.0",
  "type": "module",
  "scripts": {
    "api:gen": "openapi-typescript contract/openapi.yaml -o src/api/schema.d.ts",
    "predev": "npm run api:gen",
    "dev": "vite",
    "prebuild": "npm run api:gen",
    "build": "tsc -b && vite build",
    "preview": "vite preview"
  },
  "dependencies": {
    "@tanstack/react-query": "5.108.3",
    "openapi-fetch": "0.17.0",
    "react": "19.3.1",
    "react-dom": "19.3.1"
  },
  "devDependencies": {
    "@types/node": "26.6.6",
    "@types/react": "19.3.0",
    "@types/react-dom": "19.3.0",
    "@vitejs/plugin-react": "6.3.0",
    "openapi-typescript": "7.13.0",
    "typescript": "5.9.3",
    "vite": "8.3.8"
  }
}
```

**File: `index.html`**
```html
<!doctype html>
<html lang="en">
  <head>
    <meta charset="UTF-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
    <title>Typed client</title>
  </head>
  <body>
    <div id="root"></div>
    <script type="module" src="/src/main.tsx"></script>
  </body>
</html>
```

### Step 3. Copy the contract (never edit it)
The platform's contract is one file of about 1,200 lines, so it is not repeated here. It is a **verbatim copy**: the contract belongs to the platform and clients never change it. Download it into `contract/openapi.yaml`:

**Folder: `typed-client`, Windows PowerShell**
```powershell
Invoke-WebRequest -Uri "https://raw.githubusercontent.com/Uee03/Code101/main/capstones/platform/source/phase-1-contract/01-openapi-contract/code/openapi.yaml" -OutFile "contract\openapi.yaml"
Get-Content contract\openapi.yaml -TotalCount 1
```
**Folder: `typed-client`, macOS and Linux**
```bash
curl -fsSL -o contract/openapi.yaml "https://raw.githubusercontent.com/Uee03/Code101/main/capstones/platform/source/phase-1-contract/01-openapi-contract/code/openapi.yaml"
head -n 1 contract/openapi.yaml
```
Expected result: the last command prints `openapi: 3.1.1`. (If you cloned the repository, copy `capstones/platform/source/phase-1-contract/01-openapi-contract/code/openapi.yaml` to `contract/openapi.yaml` instead.)

Then, in the terminal (prompt ends in `typed-client`), install and generate:

**Folder: `typed-client`**
```powershell
npm install
npm run api:gen
```
Typical result: `api:gen` prints a line naming the input and the output file with a time in milliseconds (the exact text varies), and a new file `src/api/schema.d.ts` appears. The file is **generated**: do not edit it and do not commit it (`.gitignore` already lists it). Its shape is, abbreviated and typical:
```typescript
export interface paths {
    "/health": {
        get: operations["getHealth"];
        // ... put, post, delete, patch set to never
    };
    "/v1/teams": {
        get: operations["listTeams"];
        post: operations["createTeam"];
    };
    // ... every other path of the contract
}
export interface components { schemas: { Team: { /* ... */ }; /* ... */ } }
export interface operations { getHealth: { /* ... */ }; listTeams: { /* ... */ }; /* ... */ }
```
So `paths` maps each address and method to its operation, and `components['schemas']` holds the models.

### Step 4. Configuration and the client
Only `src/config.ts` reads `import.meta.env` (Vite's way to expose `VITE_` variables). Variables with the `VITE_` prefix are copied into the browser bundle, so they are **public**: never put a secret in one.

**File: `src/config.ts`**
```typescript
const env = import.meta.env ?? {};

export const config = {
  apiBaseUrl: env.VITE_API_BASE_URL ?? 'http://localhost:8000',
};
```

**File: `src/api/client.ts`**
```typescript
import createClient from 'openapi-fetch';
import type { paths } from './schema';
import { config } from '../config';

export const makeClient = (baseUrl: string, transport: typeof fetch = fetch) =>
  createClient<paths>({ baseUrl, fetch: transport });

export const api = makeClient(config.apiBaseUrl);
```
`createClient<paths>` ties the client to the generated types. The `transport` parameter lets later lessons give the client a different `fetch` (lesson 05: canned responses; lesson 06: one that adds the bearer token) without changing any caller.

**File: `src/api/types.ts`**
```typescript
import type { components } from './schema';

export type Schemas = components['schemas'];
export type Health = Schemas['Health'];
export type Team = Schemas['Team'];
export type Task = Schemas['Task'];
```
Entity types come from the schema; there are no hand-written copies that could drift from the contract.

### Step 5. A health hook and two components
For a non-2xx answer `openapi-fetch` puts the body in `error`, typed as the union of the documented error bodies. `/health` documents a `503` body of the same `Health` type, so `data ?? error` is a `Health` either way.

**File: `src/hooks/health.ts`**
```typescript
import { useQuery } from '@tanstack/react-query';
import { api } from '../api/client';
import type { Health } from '../api/types';

export function useHealth() {
  return useQuery({
    queryKey: ['health'],
    queryFn: async ({ signal }): Promise<Health> => {
      const { data, error, response } = await api.GET('/health', { signal });
      const body = data ?? error;
      if (!body) {
        throw new Error(`The health check failed (${response.status})`);
      }
      return body;
    },
    retry: false,
  });
}
```

**File: `src/components/ApiStatus.tsx`**
```tsx
import { useHealth } from '../hooks/health';

export default function ApiStatus() {
  const health = useHealth();
  if (health.isPending) {
    return <p role="status">Checking the API...</p>;
  }
  if (health.isError) {
    return (
      <p role="alert">
        The API is not reachable. Is a backend running on port 8000? ({health.error.message})
      </p>
    );
  }
  return (
    <p role="status">
      API status: {health.data.status}
      {health.data.version ? `, version ${health.data.version}` : ''}
      {health.data.database ? `, database ${health.data.database}` : ''}
    </p>
  );
}
```

**File: `src/components/TeamsProbe.tsx`**
```tsx
import { useState } from 'react';
import { api } from '../api/client';

export default function TeamsProbe() {
  const [message, setMessage] = useState('Not called yet.');

  async function load() {
    setMessage('Calling...');
    try {
      const { data, error, response } = await api.GET('/v1/teams', {
        params: { query: { limit: 5, sort: '-createdAt' } },
      });
      if (data) {
        setMessage(`The API returned ${data.items.length} teams.`);
      } else {
        setMessage(`The API answered ${response.status}: ${error?.title ?? 'no details'}`);
      }
    } catch {
      setMessage('The API is not reachable. Is a backend running on port 8000?');
    }
  }

  return (
    <section>
      <h2>Typed call to listTeams</h2>
      <p>This call needs a signed-in user. Without a token the API answers 401; signing in comes in lesson 06.</p>
      <button type="button" onClick={() => void load()}>
        Call GET /v1/teams
      </button>
      <p role="status">{message}</p>
    </section>
  );
}
```

### Step 6. Assemble the app
**File: `src/App.tsx`**
```tsx
import ApiStatus from './components/ApiStatus';
import TeamsProbe from './components/TeamsProbe';

export default function App() {
  return (
    <main>
      <h1>Typed client</h1>
      <ApiStatus />
      <TeamsProbe />
    </main>
  );
}
```

**File: `src/main.tsx`**
```tsx
import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import App from './App';
import './styles.css';

const queryClient = new QueryClient();

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <QueryClientProvider client={queryClient}>
      <App />
    </QueryClientProvider>
  </StrictMode>,
);
```

**File: `src/styles.css`**
```css
:root {
  color-scheme: light dark;
  font-family: system-ui, sans-serif;
}

main {
  max-width: 44rem;
  margin: 0 auto;
  padding: 1rem;
}

button {
  font: inherit;
  padding: 0.4rem 0.8rem;
}

:focus-visible {
  outline: 3px solid #0759aa;
  outline-offset: 2px;
}
```

### Step 7. Start a backend (optional)
Skip this step to see the "not reachable" result of Run it. With it, the health check and the 401 answer come from a real server. The backend is the Python API of the web-react capstone, started with Docker: it runs a PostgreSQL database, a Keycloak identity server (used from lesson 06 on) and the API, all temporary.

1. **Install Docker Desktop** (Linux containers, Compose included). Windows PowerShell: `winget install --id Docker.DockerDesktop --exact`; macOS: `brew install --cask docker`; Linux: Docker Engine and the Compose plugin, see https://docs.docker.com/engine/install/. Close and reopen the terminal, start Docker Desktop and wait until it shows "Engine running" (on Windows it may ask you to run `wsl --install` in an administrator PowerShell and restart; give it at least 4 GB of memory). Check:
   ```powershell
   docker info --format "{{.ServerVersion}}"
   docker compose version
   ```
   Expected: a version number such as `29.9.3` (any current release works) and `Docker Compose version v` followed by a release number. `failed to connect to the docker API` means Docker Desktop is not running yet.
2. **Get the course repository** (the backend files live in it). Install Git if `git --version` fails (Windows `winget install --id Git.Git --exact`; macOS `brew install git`; Linux `sudo apt install git`), then:

   **Windows PowerShell**
   ```powershell
   Set-Location $HOME
   git clone https://github.com/Uee03/Code101.git
   Set-Location "$HOME\Code101\capstones\web-react\source\phase-1-setup\01-create-app\code"
   ```
   **macOS and Linux**
   ```bash
   cd "$HOME"
   git clone https://github.com/Uee03/Code101.git
   cd "$HOME/Code101/capstones/web-react/source/phase-1-setup/01-create-app/code"
   ```
   Check: `Get-ChildItem backend` (macOS and Linux: `ls backend`) lists `docker-compose.yml`, `docker-compose.override.yml` and `.env.example`. Use this folder, not `typed-client`, for the next two commands.
3. **Free the ports** 8000 (API), 8180 (Keycloak) and 5432 (PostgreSQL). If a later command says `port is already allocated`, find the holder: Windows `Get-NetTCPConnection -LocalPort 8000 -State Listen | Select-Object LocalPort, OwningProcess` then `Get-Process -Id <OwningProcess>`; macOS and Linux `lsof -nP -iTCP:8000 -sTCP:LISTEN`; a container: `docker ps --format "table {{.Names}}\t{{.Ports}}"` then `docker stop <name>`.
4. **Start the backend** (the first run downloads images and can take up to 7 minutes):
   ```powershell
   docker compose --env-file backend/.env.example -f backend/docker-compose.yml -f backend/docker-compose.override.yml -p web-react-lab up -d --build --wait --wait-timeout 420
   docker compose --env-file backend/.env.example -f backend/docker-compose.yml -f backend/docker-compose.override.yml -p web-react-lab ps
   ```
   The same commands work in macOS and Linux shells. `backend/.env.example` holds fake local values only (every password is fake); no `.env` file is created. Expected from `ps`: three rows, `web-react-lab-api-1`, `web-react-lab-db-1` and `web-react-lab-keycloak-1`, each with `Up ... (healthy)` and the ports `127.0.0.1:8000->8000/tcp`, `127.0.0.1:5432->5432/tcp` and `127.0.0.1:8180->8080/tcp`.
5. **Check the API.** Windows PowerShell: `(Invoke-WebRequest http://localhost:8000/health -UseBasicParsing).StatusCode`; macOS and Linux: `curl -s -o /dev/null -w "%{http_code}\n" http://localhost:8000/health`. Expected: `200`.
6. **When you finish lessons 04, 06 and 10, remove everything** (run in the same folder as item 4):
   ```powershell
   docker compose --env-file backend/.env.example -f backend/docker-compose.yml -f backend/docker-compose.override.yml -p web-react-lab down -v --remove-orphans
   docker image rm web-react-lab-api
   docker ps -a
   ```
   Expected: the three `web-react-lab` containers and the `web-react-lab_pg_data` volume are gone from the listings. Keep the stack running between lessons 04, 06 and 10 if you want to save the start-up time.

Open a terminal in `typed-client` again for the rest of the lesson.

## Run it
**Folder: `typed-client`** (the VS Code terminal)
```powershell
npm run dev
```
`predev` regenerates the types first. Expected: a Vite banner with `Local:   http://localhost:5173/`. If it prints `Error: Port 5173 is already in use`, stop the older lab with **Ctrl+C** in its terminal. Open `http://localhost:5173/` (the backend allows only this origin; use `localhost`, never `127.0.0.1`).
1. With a backend running. Expected: "API status: ok" (typical; the version and database parts appear if the backend sends them). Click **Call GET /v1/teams**. Expected (typical): `The API answered 401: Unauthorized`.
2. With no backend. Expected: the text "The API is not reachable. Is a backend running on port 8000? (...)" and, after the click, the same sentence from the probe.
3. **Break it on purpose (compile time).** In `TeamsProbe.tsx` change the path to `'/v1/team'`, then `limit: 5` to `limit: 'five'`, then `sort: '-createdAt'` to `sort: 'name'`. Each change makes your editor underline the line and `npm run build` (run it in a second terminal) fail with a TypeScript error (typical messages: the path is not assignable to the union of paths; `string` is not assignable to `number`; `"name"` is not assignable to `"-createdAt" | "createdAt" | undefined`). Undo each change.
4. Stop the dev server with **Ctrl+C**.

## How it works
```mermaid
flowchart LR
    Y["contract/openapi.yaml<br/>(owned by the platform)"] -->|"openapi-typescript at predev and prebuild"| T["src/api/schema.d.ts<br/>(generated, git-ignored)"]
    T -->|"type parameter"| C["createClient&lt;paths&gt; (openapi-fetch)"]
    C -->|"api.GET('/v1/teams', ...)"| H["fetch to the backend"]
    H --> R["{ data, error, response }"]
```
- `openapi-typescript` produces **types only**, no runtime code. The compiled bundle contains just `openapi-fetch`.
- `api.GET('/v1/teams', { params: { query, path, header }, body, signal })`: the first argument must be a real path for that method; `params` must contain exactly the documented parameters (a missing required one is an error); the response is typed by status.
- The result is one object, `{ data, error, response }`. A 2xx answer fills `data`; any other status fills `error` (typed from the contract's error responses) and `data` is `undefined`. `response` is the standard `Response`, so headers (`ETag`, `Retry-After`) and `status` are available. **It does not throw on a 4xx or 5xx**; it throws only on a network failure (the `catch` in `TeamsProbe`).
- Parameters like `limit` and `sort` come from the contract's `Limit` and `SortCreated` definitions, so the allowed values (1 to 100, two sort orders) are in the types.
- **Limits you must remember:** (1) types exist only at compile time; if a backend sends something the contract does not allow, the program still believes the types. Validate untrusted data (a schema validator) where the cost of a wrong shape is high; the platform's conformance script checks the backends instead. (2) Generated types describe the contract version you copied; when the contract changes, copy it again and fix the compile errors, which is the point. (3) `openapi-fetch` is still before version 1.0, so its API can change; the project pins `0.17.0` and keeps all calls behind `client.ts` and (lesson 05) `unwrap.ts`.
- Dates are plain strings (`createdAt: string`); format them with `Intl.DateTimeFormat`.

### Why this, not that
| Option | Strength | Cost |
|---|---|---|
| openapi-typescript + openapi-fetch | Types only, tiny runtime, path and parameter checking | Pre-1.0 client; types are not runtime validation |
| OpenAPI Generator (`typescript-fetch`) | Generates a full client with classes | Needs Java for the CLI, a lot of generated code |
| orval | Generates React Query hooks | More generated code to own |
| Hand-written `fetch` | No tool | Typos and drift go unnoticed until runtime |

**Common misconception:** "if it compiles, the server will answer that way." The compiler checks your side of the contract only.

## Try it
Starter: the `src/components/TeamsProbe.tsx` you wrote in Step 5 is the starter (the pack's `exercise/starter/` holds the same file with two TODO comments).
1. **Guided.** Add the query parameter `q: 'a'` and reduce `limit` to 3 inside `params: { query: { ... } }`. Let the editor's autocomplete (Ctrl+Space inside the braces) show the names you may use. Expected: the call compiles; in the browser the answer is still 401 without sign-in.
2. **Change.** Show the problem's `traceId` when it exists: replace the `setMessage` line of the `else` branch by the two lines of the solution below (hover over `error` to see which fields the contract gives it). Expected message shape: `The API answered 401: Unauthorized (trace ...)`.
3. **Stretch (optional).** Write `useTeams()` in `src/hooks/teams.ts` with `useQuery` (key `['teams']`) whose `queryFn` calls `api.GET('/v1/teams', { signal })` and, when `data` is missing, throws `new Error(`The API answered ${response.status}`)`, like `useHealth`. It stays unused until lesson 06 signs you in; lesson 05 replaces the thrown `Error` by a typed `ApiProblem`.

<details><summary>Solution</summary>

**File: `exercise/solution/src/components/TeamsProbe.tsx`**
```tsx
import { useState } from 'react';
import { api } from '../api/client';

export default function TeamsProbe() {
  const [message, setMessage] = useState('Not called yet.');

  async function load() {
    setMessage('Calling...');
    try {
      const { data, error, response } = await api.GET('/v1/teams', {
        params: { query: { q: 'a', limit: 3, sort: '-createdAt' } },
      });
      if (data) {
        setMessage(`The API returned ${data.items.length} teams.`);
      } else {
        const trace = error?.traceId ? ` (trace ${error.traceId})` : '';
        setMessage(`The API answered ${response.status}: ${error?.title ?? 'no details'}${trace}`);
      }
    } catch {
      setMessage('The API is not reachable. Is a backend running on port 8000?');
    }
  }

  return (
    <section>
      <h2>Typed call to listTeams</h2>
      <p>This call needs a signed-in user. Without a token the API answers 401; signing in comes in lesson 06.</p>
      <button type="button" onClick={() => void load()}>
        Call GET /v1/teams
      </button>
      <p role="status">{message}</p>
    </section>
  );
}
```

</details>

## Check yourself
1. Which file is generated, and who must never edit it? <details><summary>Answer</summary><code>src/api/schema.d.ts</code>; nobody edits it, it is rewritten by <code>npm run api:gen</code>.</details>
2. A call returns 404. Is `data` set? Does the call throw? <details><summary>Answer</summary>No, <code>data</code> is <code>undefined</code> and <code>error</code> holds the body; it does not throw.</details>
3. Predict: the backend sends `limit` as a string in a page object. Does TypeScript notice? <details><summary>Answer</summary>No; types are not runtime checks.</details>
4. Why is `VITE_API_BASE_URL` not a place for a secret? <details><summary>Answer</summary>`VITE_` variables are copied into the public browser bundle.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| `Cannot find module './schema'` (typical message) | `api:gen` has not run | Run `npm run api:gen` (or `npm run dev`, which runs it) |
| `Argument of type '"/v1/team"' is not assignable to parameter of type ...` (typical message) | Wrong path | Use a path from the contract |
| `Failed to parse` or a YAML error from `api:gen` (typical message) | `contract/openapi.yaml` missing or damaged | Copy the file again, unchanged |
| Browser console: CORS error (typical message) | Page opened as `127.0.0.1`, or another port | Use `http://localhost:5173` |
| `ERR_CONNECTION_REFUSED` (typical message) | No backend on 8000 | Start one (Step 7); the lesson still shows the "not reachable" text |
| `Invoke-WebRequest` or `curl` cannot download the contract (typical) | No network, or a proxy | Clone the repository (Step 7, item 2) and copy the file from `capstones/platform/source/phase-1-contract/01-openapi-contract/code/openapi.yaml` |
| `tsc` error about `peer typescript` in npm (typical message) | TypeScript 7 installed | Keep `typescript` at `5.9.3` |

## Best practice
Generate client types from the contract in a script that runs before dev and build, keep the contract read-only in the client, and wrap the generated client once. Source: openapi-typescript documentation https://openapi-ts.dev/introduction and openapi-fetch https://openapi-ts.dev/openapi-fetch/

## Going further
- Chapter 1 of the capstone does exactly this with a smoke script: [web-react chapter 1](../../../../capstones/web-react/tutorials/phase-1-setup/01-create-app.md).

## Summary
- You generated types from the platform contract and never edited the contract.
- You made one typed client and read the `{ data, error, response }` result.
- You saw the compiler reject a bad path, type and enum value, and listed the limits of generated types.

## Next lesson
05. Error handling: parse `application/problem+json`, show the right message per status, and catch rendering errors with an error boundary.
