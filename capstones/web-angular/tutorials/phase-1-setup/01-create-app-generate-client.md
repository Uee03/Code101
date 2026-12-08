---
track: capstone
level: 201
phase: 1
phase_name: setup
lesson: 01
title: "Create the app, generate the client"
time: 3 h
prerequisites: [web-101, capstone-platform-01, capstone-platform-03]
versions: { angular: "22.3.0", cli: "22.3.0", node: "26.13.1", npm: "11.20.0", typescript: "6.0.3", rxjs: "7.8.2", ng-openapi-gen: "1.1.0", angular-oauth2-oidc: "22.0.2", tsx: "4.23.15" }
verified: not yet run
source: capstones/web-angular/source/phase-1-setup/01-create-app-generate-client/
assets: []
---

# 01. Create the app, generate the client

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

## Why it matters
A generated client is like a translator printed from the same dictionary the server uses. You learn the boundary before adding screens: the platform owns the contract, while this application owns presentation. Changing backends must not require rewriting HTTP calls.

## What you will build
Phase 1: **Setup and generated client**, requirements **W-01 to W-05**. At the end you have an Angular 22 workspace in `work/web-angular` that builds, a typed API client generated from `contract/openapi.yaml`, a page that says "Tasks and Teams" on `http://localhost:4200`, and a Node script (`npm run smoke`) that calls the API through the generated client. This is the whole application of this phase, not a patch. There is no sign-in yet (chapter 02).

## Before you start
1. **Tools.** Install them from the table in the [capstone README](../../README.md#what-to-install) and run the check commands: `node --version` (expect `v26.`), `npm --version` (expect `11.`), `python --version` (expect `Python 3.12` or higher; macOS and Linux: `python3 --version`), `docker compose version` (expect `Docker Compose version v2.`) and `docker info` (expect a `Server:` section; if it prints an error, start Docker Desktop). Do not install the Angular CLI globally: `npm` runs the pinned copy from `node_modules`.
2. **Prerequisite chapters.** Web 101 lessons 03, 06, 07, 10 and 11, and platform chapters 01 and 03.
3. **Folder.** Open a terminal in the **Code101 folder** (the folder that contains `capstones`, `packs`, `scripts` and `tutorials`). Windows: PowerShell. macOS and Linux: any shell. Create the work folder and keep this terminal for the next steps:
   ```powershell
   New-Item -ItemType Directory -Force work/web-angular | Out-Null
   Set-Location work/web-angular
   ```
   macOS and Linux: `mkdir -p work/web-angular && cd work/web-angular`. From now on **the work folder** means `Code101/work/web-angular`; every relative path in this chapter starts there. (The command labels below say **code folder** for the same place: it is called `code` in the finished pack.) If you get lost, `Set-Location` to the Code101 folder and `cd work/web-angular` again.
4. **Ports.** 4200, 8000, 8180 and 5432 must be free (the README shows how to find what uses a port). Run one Tasks and Teams stack at a time.
5. **Always `localhost`.** Open the app at `http://localhost:4200/`, never `127.0.0.1`: the token issuer is `http://localhost:8180/realms/tasksteams` and must match exactly.
6. **Saving files.** Type or paste each file into your editor and save it as UTF-8 **without BOM**. A dot or circle on an editor tab means unsaved changes. Windows PowerShell 5.1 `Set-Content -Encoding utf8` writes a BOM; use your editor instead.
7. **Shortcut.** The finished result of this chapter is in `capstones/web-angular/source/phase-1-setup/01-create-app-generate-client/code` (also in `packs/web-angular.zip`, folder `web-angular/phase-1-setup/01-create-app-generate-client/code`). Use it to compare your files, or copy it into the work folder and go straight to Step 7.

## Steps
### Step 1. Create the workspace folders
You do not run `ng new`. You write every workspace file yourself in the next steps, so each setting is visible. Check you are in the work folder:

**Command: work folder, any OS**
```powershell
Get-Location
```
macOS and Linux: `pwd`. The path ends in `work/web-angular` (Windows: `work\web-angular`). Angular 22 requires TypeScript 6.0.x even though Web 101 used 7.0.2: the `package.json` in Step 3 pins 6.0.3, do not copy the Web 101 compiler version.

### Step 2. Copy the contract and the smoke backend from the repository
The contract and the backend used for the checks are copies, never edits. Run these from the work folder. The first block sets `$repo` to the Code101 folder (two levels up) and copies; if `Test-Path` prints `False`, you are not in the work folder.

**Command: work folder, Windows PowerShell**
```powershell
$repo = (Resolve-Path '../..').Path
Test-Path (Join-Path $repo 'capstones/platform')
$backend = Join-Path $repo 'capstones/backend-python/source/phase-5-hardening/05-hardening/code'
New-Item -ItemType Directory -Force contract,smoke-backend | Out-Null
Copy-Item (Join-Path $repo 'capstones/platform/source/phase-4-conformance/04-conformance-script/code/openapi.yaml') contract/openapi.yaml
'app','db','keycloak','Dockerfile','.dockerignore','.env.example','requirements.txt','docker-compose.yml','docker-compose.override.yml' | ForEach-Object { Copy-Item (Join-Path $backend $_) smoke-backend -Recurse -Force }
```
The first command that prints anything prints `True`.

**Command: work folder, macOS/Linux**
```bash
repo=$(cd ../.. && pwd)
backend="$repo/capstones/backend-python/source/phase-5-hardening/05-hardening/code"
test -d "$repo/capstones/platform" && echo True
mkdir -p contract smoke-backend
cp "$repo/capstones/platform/source/phase-4-conformance/04-conformance-script/code/openapi.yaml" contract/openapi.yaml
for name in app db keycloak Dockerfile .dockerignore .env.example requirements.txt docker-compose.yml docker-compose.override.yml; do cp -R "$backend/$name" smoke-backend/; done
```
Never fix a generator warning by editing the contract. Check the copy has the expected hash (SHA-256 of `contract/openapi.yaml`):

**Command: work folder, all OS shells**
```powershell
python -c "from pathlib import Path; import hashlib; print(hashlib.sha256(Path('contract/openapi.yaml').read_bytes()).hexdigest())"
```
(macOS and Linux: `python3`.) The hash depends on the file's line endings: Git for Windows normally checks files out with Windows line endings (CRLF), macOS and Linux use LF. The output must equal **one** of these two lines:

**Expected SHA-256**
```text
f3a19841f551f01ef358582a1f5eba64b722d30f775201c1f5c6271d054f6ee4   (Windows line endings, CRLF)
09813b31ebc92a1147045c5112fb45f40a41506ad394844a0232f8d2da50eb3d   (LF)
```
If it matches neither, the platform contract changed after this lesson was written: use the contract you copied and read the generator output of Step 7 for the real operation count. Later, `package-lock.json` is created by `npm install --package-lock-only --no-audit --no-fund` (Step 7), and `src/app/api` is generated by `npm run api:gen`: do not type either by hand. Only the contract, the lockfile and the generated client are not shown in this lesson; the Python files copied into `smoke-backend/app`, `smoke-backend/db` and `smoke-backend/keycloak` are the unchanged backend of the Python capstone.

Reading guide for the configuration files you create next (every file is shown in full below):

| Setting | Meaning; effect of changing it |
|---|---|
| package name/version/private | Local identity; private prevents accidental publication. Exact dependencies and lockfile pin the toolchain. |
| api:gen/prebuild/prestart/build/start/smoke | Generation before compile/serve; local ng builds/serves and tsx runs the Node scenario. Removing hooks risks a stale client. |
| angular $schema/version/cli | CLI schema format, workspace version, npm selection, analytics disabled. |
| newProjectRoot/projectType/root/sourceRoot/prefix | Additional projects folder, application kind, workspace/source roots and selector prefix. Move paths only with their files. |
| schematics skipTests | Do not generate .spec.ts boilerplate; no test target/suite/linter is used. |
| builder/browser/tsConfig/assets/styles | Application builder, main entry, compiler options, public-folder glob and global CSS. **/* copies icon subdirectories. |
| production budgets/outputHashing | Raw-size warning/error thresholds and hashed output names. Raw-size budgets are NOT gzip measurements; read the Estimated transfer size column of the build output. |
| development optimization/extractLicenses/sourceMap/fileReplacements | Debug output and development environment replacement. Production remains optimized. |
| serve builder/buildTarget/defaultConfiguration | Dev-server builder and matching configuration; npm start explicitly binds localhost:4200. |
| compileOnSave/compilerOptions | Builds run through CLI, not an editor save. noImplicitOverride demands override; noPropertyAccessFromIndexSignature demands bracket access; noImplicitReturns/noFallthroughCasesInSwitch catch missing control-flow branches. |
| skipLibCheck/isolatedModules/experimentalDecorators/importHelpers | Skip library declaration checking, independently transpile modules, enable Angular decorators, share helpers via tslib. |
| target/module | ES2022 language target and preserved modules for the bundler. Do not change these to hide a peer-version mismatch. |
| angularCompilerOptions/files/references | No legacy i18n IDs; validate injectable parameters and input access. Root files [] references the app compiler project. |
| tsconfig.app extends/types/include/exclude | Inherit root flags; no ambient Node browser globals; include src TypeScript; exclude spec files. Scripts run separately in tsx. |
| generator input/output/apiService/promises/services | Immutable contract -> src/app/api; Api service; Promises; no per-tag wrappers. $schema enables editor validation. |
| environment apiBaseUrl/issuer/clientId/scopes | Public compile-time API origin, exact issuer, public tasks-web id and base scopes, not credentials. The dev replacement starts with identical defaults. |
| .gitignore | Omit dependencies, build/cache, generated api, local .env and logs; keep package-lock.json. |

### Borrowed smoke backend configuration
These files are copies of the final phase of the Python backend capstone, not another API implementation. Their configuration is shown in full in Step 6 so you can read every setting; the Python, database and realm files inside `smoke-backend/app`, `smoke-backend/db` and `smoke-backend/keycloak` are not shown here because the Python capstone teaches them. Do not edit any of them.

| Directive group | Meaning; effect of changing it |
|---|---|
| .env POSTGRES_*, KEYCLOAK_ADMIN*, KEYCLOAK_PORT, TASKS_NETWORK | Fake local DB/admin credentials, bootstrap admin and public port/issuer, shared network name. Never use these in production. |
| TASKS_APP_PASSWORD/DATABASE_URL | Limited database-role password and host development URL; Compose overrides the host with db. |
| TOKEN_ISSUER/TOKEN_AUDIENCE/JWKS_URL/TOKEN_LEEWAY_SECONDS | Exact iss, allowed aud, signing keys, clock skew. Container JWKS uses keycloak:8080, not localhost. |
| LOG_LEVEL/PUBLIC_BASE_URL/ENABLE_DOCS | Log verbosity, public API URL and docs toggle; container docs are disabled by the override. |
| RATE_LIMIT_*/MAX_BODY_BYTES/CORS_ORIGINS/ENABLE_HSTS | Request budgets/window, 1 MiB cap, exact 4200/5173 origins, local HTTP HSTS off. Broader CORS cannot fix a wrong issuer. |
| db image/environment/ports/volumes | Pinned Postgres, .env variables, loopback-only publish; pg_data stores data and schema/seed/scripts are read-only bind mounts. |
| db healthcheck | pg_isready uses container variables ($$ escapes Compose substitution), 3s interval/timeout, 30 retries, 5s grace. |
| keycloak image/command/environment | Pinned Keycloak, start-dev and first-import realm, public hostname/dynamic backchannel/management health. start-dev is not production. |
| keycloak ports/volumes/healthcheck | Loopback 8180 -> 8080, read-only realm, bash TCP management probe on 9000. 5s interval/timeout, 60 retries, 30s grace accommodate first boot. |
| networks/pg_data | Both services join the explicitly named network tasksteams-net; the Compose project owns its volume. Only one stack can use this network name at a time. |
| override api build/environment/depends_on/ports/networks/restart | Build copied Dockerfile, limited DB/internal JWKS settings, wait for db, loopback 8000, shared network, restart until removed. All settings are visible in full below. |
| read_only/tmpfs/cap_drop/security_opt/pids_limit/mem_limit/cpus | Read-only filesystem, writable /tmp, no Linux capabilities, no privilege escalation, 200-process/256 MiB/1 CPU limits. Removing them weakens isolation. |
| Python Dockerfile syntax/FROM/ENV/RUN/COPY | BuildKit syntax; pinned builder/runtime; no pip cache/version check; wheel-only virtualenv; copy only it and app code to runtime. |
| runtime user/WORKDIR/EXPOSE/HEALTHCHECK/CMD | UID/GID 10001, /srv, documented 8000, HTTP probe and uvicorn bound inside the container. Host exposure belongs to Compose. |
| copied .dockerignore/requirements.txt | Exclude local env, database/realm/scripts/build metadata from the API build context. Exact Python pins belong to the fixture, not this web lesson. |

### Step 3. Workspace and public environment
Create the folder (the command prints nothing), then create each file below in your editor: paste the exact content and save. Do not type the lines with three backticks. Every file is complete, not a patch; the reading guide above explains the settings.

**Command: code folder, parent directories**
```powershell
New-Item -ItemType Directory -Force 'src/environments' | Out-Null
```

**Command: code folder, macOS/Linux**
```bash
mkdir -p src/environments
```

**File: `.gitignore`**
```text
node_modules/
dist/
.angular/
src/app/api/
.env
*.log
```

**File: `angular.json`**
```jsonc
{
  "$schema": "./node_modules/@angular/cli/lib/config/schema.json",
  "version": 1,
  "cli": {
    "packageManager": "npm",
    "analytics": false
  },
  "newProjectRoot": "projects",
  "projects": {
    "web-angular": {
      "projectType": "application",
      "schematics": {
        "@schematics/angular:class": {
          "skipTests": true
        },
        "@schematics/angular:component": {
          "skipTests": true
        },
        "@schematics/angular:directive": {
          "skipTests": true
        },
        "@schematics/angular:guard": {
          "skipTests": true
        },
        "@schematics/angular:interceptor": {
          "skipTests": true
        },
        "@schematics/angular:pipe": {
          "skipTests": true
        },
        "@schematics/angular:resolver": {
          "skipTests": true
        },
        "@schematics/angular:service": {
          "skipTests": true
        }
      },
      "root": "",
      "sourceRoot": "src",
      "prefix": "app",
      "architect": {
        "build": {
          "builder": "@angular/build:application",
          "options": {
            "browser": "src/main.ts",
            "tsConfig": "tsconfig.app.json",
            "assets": [
              {
                "glob": "**/*",
                "input": "public"
              }
            ],
            "styles": [
              "src/styles.css"
            ]
          },
          "configurations": {
            "production": {
              "budgets": [
                {
                  "type": "initial",
                  "maximumWarning": "500kB",
                  "maximumError": "1MB"
                },
                {
                  "type": "anyComponentStyle",
                  "maximumWarning": "4kB",
                  "maximumError": "8kB"
                }
              ],
              "outputHashing": "all"
            },
            "development": {
              "optimization": false,
              "extractLicenses": false,
              "sourceMap": true,
              "fileReplacements": [
                {
                  "replace": "src/environments/environment.ts",
                  "with": "src/environments/environment.development.ts"
                }
              ]
            }
          },
          "defaultConfiguration": "production"
        },
        "serve": {
          "builder": "@angular/build:dev-server",
          "configurations": {
            "production": {
              "buildTarget": "web-angular:build:production"
            },
            "development": {
              "buildTarget": "web-angular:build:development"
            }
          },
          "defaultConfiguration": "development"
        }
      }
    }
  }
}
```

**File: `ng-openapi-gen.json`**
```jsonc
{
  "$schema": "./node_modules/ng-openapi-gen/ng-openapi-gen-schema.json",
  "input": "contract/openapi.yaml",
  "output": "src/app/api",
  "apiService": "Api",
  "promises": true,
  "services": false
}
```

**File: `package.json`**
```jsonc
{
  "name": "web-angular",
  "version": "1.0.0",
  "private": true,
  "scripts": {
    "api:gen": "ng-openapi-gen && node scripts/generated-summary.mjs",
    "prebuild": "npm run api:gen",
    "build": "ng build",
    "prestart": "npm run api:gen",
    "start": "ng serve --host localhost --port 4200",
    "smoke": "tsx scripts/smoke.ts"
  },
  "dependencies": {
    "@angular/common": "22.3.0",
    "@angular/compiler": "22.3.0",
    "@angular/core": "22.3.0",
    "@angular/forms": "22.3.0",
    "@angular/platform-browser": "22.3.0",
    "@angular/router": "22.3.0",
    "angular-oauth2-oidc": "22.0.2",
    "rxjs": "7.8.2",
    "tslib": "2.8.1"
  },
  "devDependencies": {
    "@angular/build": "22.3.0",
    "@angular/cli": "22.3.0",
    "@angular/compiler-cli": "22.3.0",
    "ng-openapi-gen": "1.1.0",
    "tsx": "4.23.15",
    "typescript": "6.0.3"
  }
}
```

**File: `src/environments/environment.development.ts`**
```typescript
export const environment = {
  apiBaseUrl: 'http://localhost:8000',
  issuer: 'http://localhost:8180/realms/tasksteams',
  clientId: 'tasks-web',
  scopes: 'openid profile email tasks:read tasks:write',
};
```

**File: `src/environments/environment.ts`**
```typescript
export const environment = {
  apiBaseUrl: 'http://localhost:8000',
  issuer: 'http://localhost:8180/realms/tasksteams',
  clientId: 'tasks-web',
  scopes: 'openid profile email tasks:read tasks:write',
};
```

**File: `tsconfig.app.json`**
```jsonc
/* To learn more about Typescript configuration file: https://www.typescriptlang.org/docs/handbook/tsconfig-json.html. */
/* To learn more about Angular compiler options: https://angular.dev/reference/configs/angular-compiler-options. */
{
  "extends": "./tsconfig.json",
  "compilerOptions": {
    "types": []
  },
  "include": [
    "src/**/*.ts"
  ],
  "exclude": [
    "src/**/*.spec.ts"
  ]
}
```

**File: `tsconfig.json`**
```jsonc
/* To learn more about Typescript configuration file: https://www.typescriptlang.org/docs/handbook/tsconfig-json.html. */
/* To learn more about Angular compiler options: https://angular.dev/reference/configs/angular-compiler-options. */
{
  "compileOnSave": false,
  "compilerOptions": {
    "noImplicitOverride": true,
    "noPropertyAccessFromIndexSignature": true,
    "noImplicitReturns": true,
    "noFallthroughCasesInSwitch": true,
    "skipLibCheck": true,
    "isolatedModules": true,
    "experimentalDecorators": true,
    "importHelpers": true,
    "target": "ES2022",
    "module": "preserve"
  },
  "angularCompilerOptions": {
    "enableI18nLegacyMessageIdFormat": false,
    "strictInjectionParameters": true,
    "strictInputAccessModifiers": true
  },
  "files": [],
  "references": [
    {
      "path": "./tsconfig.app.json"
    }
  ]
}
```
Expected result: the named files exist under code, saved with the exact contents shown. No program must be running while you create them.

### Step 4. Bootstrap and application wiring
Create the folders, then create each file below as in Step 3.

**Command: code folder, parent directories**
```powershell
New-Item -ItemType Directory -Force 'src','src/app' | Out-Null
```

**Command: code folder, macOS/Linux**
```bash
mkdir -p src src/app
```

**File: `src/app/app.config.ts`**
```typescript
import { ApplicationConfig } from '@angular/core';
import { provideHttpClient, withFetch } from '@angular/common/http';
import { provideRouter } from '@angular/router';
import { ApiConfiguration } from './api/api-configuration';
import { environment } from '../environments/environment';
import { routes } from './app.routes';
export const appConfig: ApplicationConfig = {
  providers: [provideHttpClient(withFetch()), provideRouter(routes),
    { provide: ApiConfiguration, useValue: { rootUrl: environment.apiBaseUrl } }],
};
```

**File: `src/app/app.routes.ts`**
```typescript
import { Routes } from '@angular/router';

export const routes: Routes = [];
```

**File: `src/app/app.ts`**
```typescript
import { ChangeDetectionStrategy, Component } from '@angular/core';
@Component({
  selector: 'app-root',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: '<main><h1>Tasks and Teams</h1><p>Generated client ready. Chapter 02 adds sign-in.</p></main>',
})
export class App {}
```

**File: `src/index.html`**
```html
<!doctype html>
<html lang="en">
<head>
  <meta charset="utf-8">
  <title>Tasks and Teams</title>
  <base href="/">
  <meta name="viewport" content="width=device-width, initial-scale=1">
</head>
<body><app-root></app-root></body>
</html>
```

**File: `src/main.ts`**
```typescript
import { bootstrapApplication } from '@angular/platform-browser';
import { appConfig } from './app/app.config';
import { App } from './app/app';

bootstrapApplication(App, appConfig)
  .catch((err) => console.error(err));
```

**File: `src/styles.css`**
```css
body { font: 1rem/1.6 system-ui, sans-serif; margin: 2rem; }
```
Expected result: the named files exist under code, saved with the exact contents shown. No program must be running while you create them.

### Step 5. Executable smoke/build helpers
Create the folder, then create each file below as in Step 3. These scripts live outside the browser code in `src`: `npm run api:gen` and `npm run smoke` run them.

**Command: code folder, parent directories**
```powershell
New-Item -ItemType Directory -Force 'scripts' | Out-Null
```

**Command: code folder, macOS/Linux**
```bash
mkdir -p scripts
```

**File: `scripts/generated-summary.mjs`**
```javascript
import { readFileSync } from 'node:fs';
const contract = readFileSync('contract/openapi.yaml', 'utf8');
console.log(`Generated ${[...contract.matchAll(/operationId:/g)].length} operations: getHealth, getMe, listTasks`);
```

**File: `scripts/node-client.ts`**
```typescript
import '@angular/compiler';
import { createEnvironmentInjector, EnvironmentInjector, Injector, provideZonelessChangeDetection, ɵINJECTOR_SCOPE } from '@angular/core';
import { HttpClient, provideHttpClient, withFetch, withInterceptors } from '@angular/common/http';
import { Api } from '../src/app/api/api';
import { environment } from '../src/environments/environment';
export function nodeClient(token = '') {
  const injector = createEnvironmentInjector([
    { provide: ɵINJECTOR_SCOPE, useValue: 'root' },
    provideZonelessChangeDetection(),
    provideHttpClient(withFetch(), withInterceptors([(request, next) => {
      const target = new URL(request.url);
      const base = new URL(environment.apiBaseUrl);
      const allowed = target.origin === base.origin &&
        (target.pathname === base.pathname || target.pathname.startsWith(base.pathname.replace(/\/$/, '') + '/'));
      return next(allowed && token ? request.clone({ setHeaders: { Authorization: `Bearer ${token}` } }) : request);
    }])),
  ], Injector.NULL as EnvironmentInjector);
  const api = new Api({ rootUrl: environment.apiBaseUrl }, injector.get(HttpClient));
  return { api, close: () => injector.destroy() };
}
```

**File: `scripts/node-spike.ts`**
```typescript
import { nodeClient } from './node-client';
const client = nodeClient();
console.log('Node HttpClient injector: ready');
client.close();
```

**File: `scripts/smoke.ts`**
```typescript
import '@angular/compiler';
import { HttpErrorResponse } from '@angular/common/http';
import { nodeClient } from './node-client';
import { environment } from '../src/environments/environment';
import { getHealth } from '../src/app/api/fn/platform/get-health';
import { getMe } from '../src/app/api/fn/platform/get-me';
async function main() {
  const anonymous = nodeClient();
  try { await anonymous.api.invoke(getMe); throw new Error('Expected anonymous 401'); }
  catch (error) {
    if (!(error instanceof HttpErrorResponse) || error.status !== 401) throw error;
    console.log(`Anonymous request: ${error.status} ${error.error.title}`);
    console.log(`Anonymous detail: ${error.error.detail}`);
  } finally { anonymous.close(); }
  const discovery = await fetch(environment.issuer + '/.well-known/openid-configuration').then(r => r.json());
  const response = await fetch(discovery.token_endpoint, {
    method: 'POST', body: new URLSearchParams({ client_id: 'tasks-smoke', grant_type: 'password',
      username: 'alice', password: process.env['SMOKE_ALICE_PASSWORD'] ?? 'alice-local-fake',
      scope: 'openid profile email tasks:read tasks:write tasks:admin' }),
  });
  if (!response.ok) throw new Error(`Smoke token request: ${response.status}`);
  const { access_token } = await response.json();
  const client = nodeClient(access_token);
  try {
    const health = await client.api.invoke(getHealth);
    const me = await client.api.invoke(getMe);
    console.log(`health: ${health.status}`);
    console.log(`me: ${me.username} (${me.roles.join(', ')})`);
  } finally { client.close(); }
}
main().catch(error => { console.error(error.message); process.exitCode = 1; });
```
Expected result: the named files exist under code, saved with the exact contents shown. No program must be running while you create them.

### Step 6. Copied fixture configuration and licence
Step 2 already copied every file of this step into `smoke-backend`. Do not retype them: open each file below next to your copy and compare (they are unchanged copies of the Python capstone's, keep them byte for byte). Only if `smoke-backend` is missing or a file is missing, run the folder command, then create that file as in Step 3. Step 2's second table says what each setting does.

**Command: code folder, parent directories**
```powershell
New-Item -ItemType Directory -Force 'smoke-backend' | Out-Null
```

**Command: code folder, macOS/Linux**
```bash
mkdir -p smoke-backend
```

**File: `smoke-backend/.dockerignore`**
```text
.git
.gitignore
.venv
**/__pycache__
**/*.pyc
.env
.env.example
Dockerfile
.dockerignore
docker-compose.yml
docker-compose.override.yml
db
keycloak
scripts
requests
pyproject.toml
```

**File: `smoke-backend/.env.example`**
```dotenv
# Disposable local practice only. Copy to .env (Git ignores it). Never put real secrets in this file.

# Platform infrastructure (read by docker-compose.yml)
POSTGRES_DB=tasksteams
POSTGRES_USER=tasks_admin
POSTGRES_PASSWORD=tasks_admin_local_only
POSTGRES_PORT=5432
KEYCLOAK_ADMIN=kcadmin
KEYCLOAK_ADMIN_PASSWORD=kcadmin_local_only
KEYCLOAK_PORT=8180
TASKS_NETWORK=tasksteams-net

# Read by docker-compose.override.yml when the API runs in a container (the database role is created by db/schema.sql)
TASKS_APP_PASSWORD=tasks_app_local_only

# The API, when it runs on your computer with uvicorn (read by app/config.py; the container gets its own values from the override file)
DATABASE_URL=postgresql+psycopg://tasks_app:tasks_app_local_only@127.0.0.1:5432/tasksteams
LOG_LEVEL=INFO
PUBLIC_BASE_URL=http://localhost:8000
ENABLE_DOCS=true

# Token validation. TOKEN_ISSUER must equal the `iss` claim character for character; JWKS_URL is where the keys are fetched.
TOKEN_ISSUER=http://localhost:8180/realms/tasksteams
TOKEN_AUDIENCE=tasks-api
JWKS_URL=http://127.0.0.1:8180/realms/tasksteams/protocol/openid-connect/certs
TOKEN_LEEWAY_SECONDS=30

# Limits and browser rules (phase 5). Requests per window and user, per window and unknown caller, window length, largest body in bytes.
RATE_LIMIT_USER=100
RATE_LIMIT_ANONYMOUS=30
RATE_LIMIT_WINDOW_SECONDS=60
MAX_BODY_BYTES=1048576
CORS_ORIGINS=http://localhost:4200,http://localhost:5173
ENABLE_HSTS=false
```

**File: `smoke-backend/Dockerfile`**
```dockerfile
# syntax=docker/dockerfile:1

# Stage 1 (builder): create a virtual environment with every dependency. Only wheels are allowed, so no compiler is needed.
FROM python:3.14.10-slim-trixie AS builder
ENV PIP_DISABLE_PIP_VERSION_CHECK=1 \
    PIP_NO_CACHE_DIR=1
RUN python -m venv /opt/venv
COPY requirements.txt /tmp/requirements.txt
RUN /opt/venv/bin/pip install --only-binary=:all: -r /tmp/requirements.txt

# Stage 2 (runtime): the same Python, the finished virtual environment and our code. No pip, no build tools, no cache.
FROM python:3.14.10-slim-trixie AS runtime
ENV PYTHONDONTWRITEBYTECODE=1 \
    PYTHONUNBUFFERED=1 \
    PATH="/opt/venv/bin:$PATH"
RUN groupadd --system --gid 10001 app \
 && useradd --uid 10001 --gid app --no-create-home --home-dir /nonexistent --shell /usr/sbin/nologin app
COPY --from=builder /opt/venv /opt/venv
WORKDIR /srv
COPY app ./app
USER 10001:10001
EXPOSE 8000
HEALTHCHECK --interval=10s --timeout=3s --start-period=10s --retries=5 \
    CMD ["python", "-c", "import urllib.request; urllib.request.urlopen('http://127.0.0.1:8000/health', timeout=2)"]
CMD ["uvicorn", "app.main:app", "--host", "0.0.0.0", "--port", "8000", "--no-server-header"]
```

**File: `smoke-backend/docker-compose.override.yml`**
```yaml
# Adds the API to the platform stack. Compose merges this file into docker-compose.yml automatically,
# so one command starts Postgres, Keycloak and the API on the same network (tasksteams-net).
services:
  api:
    build:
      context: .
    environment:
      DATABASE_URL: postgresql+psycopg://tasks_app:${TASKS_APP_PASSWORD:-tasks_app_local_only}@db:5432/${POSTGRES_DB:-tasksteams}
      TOKEN_ISSUER: http://localhost:${KEYCLOAK_PORT:-8180}/realms/tasksteams
      TOKEN_AUDIENCE: tasks-api
      JWKS_URL: http://keycloak:8080/realms/tasksteams/protocol/openid-connect/certs
      PUBLIC_BASE_URL: http://localhost:8000
      LOG_LEVEL: INFO
      ENABLE_DOCS: "false"
      RATE_LIMIT_USER: "100"
      RATE_LIMIT_ANONYMOUS: "30"
      RATE_LIMIT_WINDOW_SECONDS: "60"
      MAX_BODY_BYTES: "1048576"
      CORS_ORIGINS: http://localhost:4200,http://localhost:5173
    depends_on:
      db:
        condition: service_healthy
    ports:
      - "127.0.0.1:8000:8000"
    networks:
      - tasksteams
    restart: unless-stopped
    read_only: true
    tmpfs:
      - /tmp
    cap_drop:
      - ALL
    security_opt:
      - no-new-privileges:true
    pids_limit: 200
    mem_limit: 256m
    cpus: 1.0
```

**File: `smoke-backend/docker-compose.yml`**
```yaml
services:
  db:
    image: postgres:17-alpine
    environment:
      POSTGRES_DB: ${POSTGRES_DB}
      POSTGRES_USER: ${POSTGRES_USER}
      POSTGRES_PASSWORD: ${POSTGRES_PASSWORD}
    ports:
      - "127.0.0.1:${POSTGRES_PORT:-5432}:5432"
    volumes:
      - pg_data:/var/lib/postgresql/data
      - ./db/schema.sql:/docker-entrypoint-initdb.d/01-schema.sql:ro
      - ./db/seed.sql:/docker-entrypoint-initdb.d/02-seed.sql:ro
      - ./db:/scripts:ro
    healthcheck:
      test: ["CMD-SHELL", "pg_isready -h 127.0.0.1 -U $$POSTGRES_USER -d $$POSTGRES_DB"]
      interval: 3s
      timeout: 3s
      retries: 30
      start_period: 5s
    networks:
      - tasksteams
  keycloak:
    image: quay.io/keycloak/keycloak:26.8.2
    command: ["start-dev", "--import-realm"]
    environment:
      KC_BOOTSTRAP_ADMIN_USERNAME: ${KEYCLOAK_ADMIN}
      KC_BOOTSTRAP_ADMIN_PASSWORD: ${KEYCLOAK_ADMIN_PASSWORD}
      KC_HOSTNAME: http://localhost:${KEYCLOAK_PORT:-8180}
      KC_HOSTNAME_BACKCHANNEL_DYNAMIC: "true"
      KC_HEALTH_ENABLED: "true"
    ports:
      - "127.0.0.1:${KEYCLOAK_PORT:-8180}:8080"
    volumes:
      - ./keycloak/realm-tasksteams.json:/opt/keycloak/data/import/realm-tasksteams.json:ro
    healthcheck:
      test: ["CMD", "bash", "-c", "exec 3<>/dev/tcp/127.0.0.1/9000 && printf 'GET /health/ready HTTP/1.1\\r\\nHost: localhost\\r\\nConnection: close\\r\\n\\r\\n' >&3 && grep -q UP <&3"]
      interval: 5s
      timeout: 5s
      retries: 60
      start_period: 30s
    networks:
      - tasksteams
networks:
  tasksteams:
    name: ${TASKS_NETWORK:-tasksteams-net}
volumes:
  pg_data:
```

**File: `smoke-backend/requirements.txt`**
```text
fastapi==0.165.0
uvicorn==0.54.0
pydantic==2.14.4
pydantic-settings==2.16.3
SQLAlchemy==2.1.9
psycopg[binary]==3.3.9
PyJWT[crypto]==2.15.1
```
Expected result: the named files exist under code, saved with the exact contents shown. No program must be running while you create them.

### Step 7. Install, generate and build once
Run these in the work folder. The first command (only when you typed the files yourself and have no `package-lock.json` yet) creates the lockfile; it prints `up to date` or `added ... packages`. Skip it when you copied the shortcut folder, which already has the lockfile.

**Command: work folder, only without a package-lock.json**
```powershell
npm install --package-lock-only --no-audit --no-fund
```
Then install exactly what the lockfile says, generate the client, build, and start the Node spike. This is the same in PowerShell, bash and zsh. Expect the install to take under a minute and the build a few seconds:

**Command: work folder, same on macOS/Linux**
```powershell
npm ci --no-audit --no-fund
npm run api:gen
npm run build
npx tsx scripts/node-spike.ts
```
Timings, absolute paths and the content-hash file names in the build output vary.

**Expected output of `npm ci`**
```text

added 267 packages in 14s
```

**Expected output of `npm run build`** (it runs `api:gen` first, so you see the generator lines too)
```text

> web-angular@1.0.0 prebuild
> npm run api:gen


> web-angular@1.0.0 api:gen
> ng-openapi-gen && node scripts/generated-summary.mjs

Using OpenAPI specification version: 3.1.1
Generation from contract/openapi.yaml finished with 33 models and 7 services.
Generated 27 operations: getHealth, getMe, listTasks

> web-angular@1.0.0 build
> ng build

> Building...
√ Building...
Initial chunk files | Names         |  Raw size | Estimated transfer size
main-HMF3OFRP.js    | main          | 210.94 kB |                57.28 kB
styles-HTGUKBVR.css | styles        |  53 bytes |                53 bytes

                    | Initial total | 211.00 kB |                57.34 kB

Application bundle generation complete. [2.025 seconds] - 2026-11-23T10:34:14.747Z

Output location: <your work folder>/dist/web-angular
```

**Expected output of `npx tsx scripts/node-spike.ts`**
```text
Node HttpClient injector: ready
```
npm 11 can print warnings that some packages have install scripts that are not yet approved (`@parcel/watcher`, `esbuild`, `lmdb`, `msgpackr-extract`). The build works without approving them; do not approve scripts you have not inspected. The generator also warns that two JSON media types overlap: that comes from the contract, which supports both, so leave the contract alone.

## Run it
You need two terminals, both opened in the work folder (`Code101/work/web-angular`). **Terminal 1** starts the backend stack and then keeps the Angular dev server running. **Terminal 2** runs the checks. Docker Desktop must be running (`docker info` prints a `Server:` section).

### Step A. Start the backend stack and the dev server (terminal 1)
This copies the fake backend settings, starts PostgreSQL, Keycloak and the Python API as the Compose project `angular-manual`, shows their state and their last log lines, and then starts the Angular dev server. The first start downloads images and builds the API image, and Keycloak needs one to three minutes, so the wait limit is 400 seconds.

**Command: work folder, Windows PowerShell, terminal 1**
```powershell
Copy-Item smoke-backend/.env.example smoke-backend/.env
Push-Location smoke-backend
docker compose -p angular-manual up -d --build --wait --wait-timeout 400
docker compose -p angular-manual ps
docker compose -p angular-manual logs --tail 20 keycloak api
Pop-Location
npm start
```
macOS and Linux, terminal 1:
```bash
cp smoke-backend/.env.example smoke-backend/.env
(cd smoke-backend && docker compose -p angular-manual up -d --build --wait --wait-timeout 400 && docker compose -p angular-manual ps && docker compose -p angular-manual logs --tail 20 keycloak api)
npm start
```
What you see: Compose prints one line per container and state. Your containers are named `angular-manual-db-1`, `angular-manual-keycloak-1` and `angular-manual-api-1`; the capture below was taken under another project name, so only the endings (`Created`, `Started`, `Healthy`) must match. `docker compose ps` lists `db`, `keycloak` and `api` with a `STATUS` that ends in `(healthy)`. `npm start` then runs the generator, builds, and prints a line with `http://localhost:4200/`; it keeps running, so this terminal is now busy.

**Typical Compose output (tail)**
```text
 Container code101-verify-01-create-app-generate-client-keycloak-1 Created 
 Container code101-verify-01-create-app-generate-client-db-1 Created 
 Container code101-verify-01-create-app-generate-client-api-1 Creating 
 Container code101-verify-01-create-app-generate-client-api-1 Created 
 Container code101-verify-01-create-app-generate-client-keycloak-1 Starting 
 Container code101-verify-01-create-app-generate-client-db-1 Starting 
 Container code101-verify-01-create-app-generate-client-keycloak-1 Started 
 Container code101-verify-01-create-app-generate-client-db-1 Started 
 Container code101-verify-01-create-app-generate-client-db-1 Waiting 
 Container code101-verify-01-create-app-generate-client-db-1 Healthy 
 Container code101-verify-01-create-app-generate-client-api-1 Starting 
 Container code101-verify-01-create-app-generate-client-api-1 Started 
 Container code101-verify-01-create-app-generate-client-api-1 Waiting 
 Container code101-verify-01-create-app-generate-client-keycloak-1 Waiting 
 Container code101-verify-01-create-app-generate-client-db-1 Waiting 
 Container code101-verify-01-create-app-generate-client-db-1 Healthy 
 Container code101-verify-01-create-app-generate-client-api-1 Healthy 
 Container code101-verify-01-create-app-generate-client-keycloak-1 Healthy
```
### Step B. Check the stack and the app (terminal 2)
Open a second terminal in the work folder. Leave terminal 1 running. While `npm start` runs, do not start another stack.

**Command: work folder, terminal 2** (Windows PowerShell uses `curl.exe`; macOS and Linux use `curl`)
```powershell
curl.exe -i http://localhost:8000/health
node -e "fetch('http://localhost:4200/').then(r=>{if(r.status!==200)process.exit(1);console.log('Dev server: 200')}).catch(()=>process.exit(1))"
npm run smoke
```
What you see: the `curl` call answers `HTTP/1.1 200 OK` (the backend), the `node` one-liner prints `Dev server: 200` (the dev server; if `npm start` is still building it prints nothing and exits with an error: wait a few seconds and repeat). The smoke script asks Keycloak for a token for the fake client `tasks-smoke`, then calls the API through the generated client:

**Expected output of `npm run smoke`**
```text

> web-angular@1.0.0 smoke
> tsx scripts/smoke.ts

Anonymous request: 401 Unauthorized
Anonymous detail: A bearer access token is required.
health: ok
me: alice (admin)
```
Browser check: open `http://localhost:4200/`. You see the heading "Tasks and Teams" and the text "Generated client ready. Chapter 02 adds sign-in." There is no login form yet.

### Step C. Stop and clean up
In terminal 1 press `Ctrl+C` to stop the dev server. Then remove the stack, its volume, its network and the API image, and check nothing is left. Run this in the work folder:

**Command: work folder, Windows PowerShell**
```powershell
Push-Location smoke-backend
docker compose -p angular-manual down -v --remove-orphans
Pop-Location
docker image rm angular-manual-api
docker ps -a
docker volume ls
docker network ls
```
macOS and Linux: `(cd smoke-backend && docker compose -p angular-manual down -v --remove-orphans)`, then the same `docker` commands. Remove only your own project. You see `Removed` lines for the three containers, the volume `angular-manual_pg_data` and the network `tasksteams-net`; `docker ps -a` and `docker volume ls` list nothing of this lab, and `docker network ls` shows only `bridge`, `host` and `none`. The capture below was taken under another project name, so only the endings matter:

**Typical Compose output of the clean-up**
```text
 Container code101-verify-01-create-app-generate-client-keycloak-1 Stopping 
 Container code101-verify-01-create-app-generate-client-api-1 Stopping 
 Container code101-verify-01-create-app-generate-client-api-1 Stopped 
 Container code101-verify-01-create-app-generate-client-api-1 Removing 
 Container code101-verify-01-create-app-generate-client-api-1 Removed 
 Container code101-verify-01-create-app-generate-client-db-1 Stopping 
 Container code101-verify-01-create-app-generate-client-db-1 Stopped 
 Container code101-verify-01-create-app-generate-client-db-1 Removing 
 Container code101-verify-01-create-app-generate-client-db-1 Removed 
 Container code101-verify-01-create-app-generate-client-keycloak-1 Stopped 
 Container code101-verify-01-create-app-generate-client-keycloak-1 Removing 
 Container code101-verify-01-create-app-generate-client-keycloak-1 Removed 
 Volume code101-verify-01-create-app-generate-client_pg_data Removing 
 Network tasksteams-net Removing 
 Volume code101-verify-01-create-app-generate-client_pg_data Removed 
 Network tasksteams-net Removed
```

## How it works
main.ts bootstraps the standalone App using app.config.ts. Dependency injection supplies HttpClient and generated Api from environment.ts. api:gen translates immutable OpenAPI into typed functions/models; invoke returns a Promise, while invoke$Response retains headers. A Promise is one future result or failure. The smoke's root injector uses a private Angular marker (`ɵINJECTOR_SCOPE`) only outside the browser. If a future Angular upgrade breaks `npx tsx scripts/node-spike.ts`, use the generated models with `fetch` against the same contract and record W-05 as a deviation (TDD section 12.1, item 4).
New terms are defined in [GLOSSARY.md](../../GLOSSARY.md). A type is generated for each domain entity; do not maintain a second handwritten Task/Team/Comment model.

## Try it
Work in a new folder outside the app so you do not mix it with your project. Start in the work folder (`Code101/work/web-angular`). These commands do not start a server or use a port.

**Command: work folder -> personal exercise copy (PowerShell)**
```powershell
Copy-Item ../../capstones/web-angular/source/phase-1-setup/01-create-app-generate-client/exercise/starter (Join-Path $HOME 'angular-exercise-01') -Recurse
Set-Location (Join-Path $HOME 'angular-exercise-01')
node main.mjs
```

**Command: work folder -> personal exercise copy (macOS/Linux)**
```bash
cp -R ../../capstones/web-angular/source/phase-1-setup/01-create-app-generate-client/exercise/starter ~/angular-exercise-01
cd ~/angular-exercise-01
node main.mjs
```
Edit `main.mjs` in your personal copy, not in the repository. The starter prints `TODO: finish the exercise`; your task is stated in its first comment line. The complete starter is shown below.

**File: exercise/starter/main.mjs**
```javascript
// Print the contract operation count instead of TODO.
console.log("TODO: finish the exercise");
```

**Expected output of the starter**
```text
TODO: finish the exercise
```
<details><summary>Solution</summary>

Replace the exercise file with the complete answer; run node main.mjs again.

**File: exercise/solution/main.mjs**
```javascript
const operations = 27;
console.log(`Generated operations: ${operations}`);
```

**Expected output of the solution**
```text
Generated operations: 27
```

One small runnable example, not a unit suite.
</details>

## Check yourself
1. Why TypeScript 6.0.3 here instead of Web 101's compiler? <details><summary>Answer</summary>Angular 22 accepts >=6.0.0 <6.1.0; this project has its own pinned compiler.</details>
2. Who owns the contract and how is the client restored? <details><summary>Answer</summary>The platform owns openapi.yaml. Copy it verbatim; npm run api:gen regenerates src/app/api; prebuild/prestart do this automatically.</details>
3. When use invoke$Response rather than invoke? <details><summary>Answer</summary>When headers such as ETag or Location are needed; invoke returns only the typed body.</details>
4. Why ship the lockfile but not node_modules? <details><summary>Answer</summary>npm ci reproduces the locked dependency graph for the current machine; installed binaries/build artifacts are not portable source.</details>

## Common mistakes
| Symptom or message | Cause | Fix |
|---|---|---|
| `Anonymous request: 401 Unauthorized` and `A bearer access token is required.` | The anonymous call in the smoke script has no bearer token. This is the **expected** result of that first check, not a failure | Nothing to fix. In the browser you sign in with `tasks-web` (chapter 02); only the Node smoke uses the fake `tasks-smoke` password grant. Never put that grant in the SPA |
| `Smoke token request: 400` or `401` | Keycloak is not ready, or the realm was not imported | Run `docker compose -p angular-manual ps` in `smoke-backend`: all three services must be `(healthy)`. If not, clean up (Step C) and start again |
| `fetch failed` or `ECONNREFUSED` from `npm run smoke` | The stack is not running or ports 8180 or 8000 are not published | Start the stack (Step A) and repeat `curl.exe -i http://localhost:8000/health` |
| `Port 4200 is already in use` | An older `npm start` is still running | Stop it with `Ctrl+C` in its terminal, then run `npm start` again |
| `npm error code EBADENGINE` | Node is not version 26 | Install Node 26 (README, "What to install"), open a new terminal, check `node --version` |
| `Bind for 127.0.0.1:8000 failed: port is already allocated` | Another stack owns 8000 (or 8180, 5432) | Find it (README, "Ports"), stop it, then repeat Step A |
| Build is green but an edit is absent | Unsaved editor tab or the wrong folder | Save all files and check `Get-Location` (`pwd`) ends in `work/web-angular` |
| Realm edit seems ignored | Keycloak imports the realm only into an empty database | Do not edit the realm file. Remove your own stack with `down -v` (Step C) and start again |

## Best practice
Keep related code in feature directories, match filenames to concepts, prefer inject and keep components focused on presentation. Stores own requests; pages own forms/labels. Source: Angular coding style guide (Tier 1) https://angular.dev/style-guide.

Use npm ci with the shipped lockfile; it refuses dependency/lock mismatches instead of silently updating. Source: npm ci (Tier 1) https://docs.npmjs.com/cli/v11/commands/npm-ci.

Use code flow/PKCE and keep bearer tokens out of persistent storage. A BFF with HttpOnly cookies is stronger when server support is available, but outside this pure SPA. Source: OAuth 2.0 Security Best Current Practice (Tier 1) https://www.rfc-editor.org/rfc/rfc9700.html and the pinned library https://github.com/manfredsteyer/angular-oauth2-oidc/tree/22.0.2.

## Next lesson
02. Sign in with Keycloak: Auth (PKCE) and token handling.
