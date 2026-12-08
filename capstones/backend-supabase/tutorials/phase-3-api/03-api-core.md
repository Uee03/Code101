---
track: capstone
level: 201
phase: 3
phase_name: api
lesson: 03
title: "The API core: an Edge Function with Hono, tokens, problem details and teams"
time: 120 min
prerequisites: [capstone-backend-supabase-02]
versions: { supabase_cli: "3.5.0", deno: "2 (Edge Runtime)", hono: "4.13.23", jose: "6.2.19", postgres_js: "3.4.10", caddy: "2.11.9" }
verified: not yet run
source: capstones/backend-supabase/source/phase-3-api/03-api-core/
assets: []
---

# 03. The API core: an Edge Function with Hono, tokens, problem details and teams

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

## What you will be able to do
By the end of this lesson you will be able to:
- **explain** why the contract needs an Edge Function and a proxy, not PostgREST alone, and **serve** the contract's base URL `http://localhost:8000`;
- **verify** a JWT in a function (signature, issuer, audience, expiry, algorithm) in two token modes;
- **return** every error as RFC 9457 problem details, with CORS, a rate limit and a trace id in middleware;
- **implement** health, `me`, users, teams and members with parameterised SQL, optimistic concurrency and idempotent creates.

## Recap
1. Why can a user not call `complete_task` through the Data API? <details><summary>Answer</summary>`EXECUTE` was revoked from PUBLIC, `anon` and `authenticated` in migration 0300.</details>
2. Which claims does the token hook add? <details><summary>Answer</summary>`roles` (`admin` or `member`) and `scope` (`tasks:read tasks:write`, plus `tasks:admin` for admins).</details>
3. Why is `signing_keys.json` git-ignored? <details><summary>Answer</summary>It is the private signing key; whoever has it can forge tokens.</details>

## Why it matters
Imagine a hotel. The rooms (the database) have strict locks, but guests do not walk to the rooms: they go through the front desk, which checks the booking, speaks the hotel's language (the contract) and writes everything in the guest book (the audit trail). **PostgREST is a corridor of doors**: it shows tables as URLs and speaks its own dialect. The contract of Tasks and Teams needs a front desk: paths such as `/v1/tasks/{id}`, a version in every `ETag`, problem details for errors, `Idempotency-Key` replays. A single Edge Function with a small web framework is that front desk, and the platform's stored functions stay the single place where the rules live.

## What you will build
- A Supabase **Edge Function** `api` (Deno, Hono): 10 small TypeScript files for configuration, problems, token verification, database access, validation and paging, access checks, idempotency, middleware and errors.
- Routes: `GET /health`, `GET /v1/me`, `GET /v1/users`, teams (list, create, read, patch, delete) and members (list, put, delete). That is 12 of the 27 operations; chapter 04 adds the other 15.
- A **Caddy proxy** (`docker-compose.yml` and `proxy/Caddyfile`) that makes the contract's base URL `http://localhost:8000` work.
- `scripts/use_mode.py` and two environment templates for the two token modes.

Expected end state (expected output, not yet run): `curl http://127.0.0.1:8000/health` answers `{"status":"ok","version":"1.0.0","database":"up"}`, and `curl -i http://127.0.0.1:8000/v1/me` answers 401 with `application/problem+json`.

## Before you start
- Chapter 02 done (stack configured, migrations 0100 to 0400 applied, fixture users created, folder `tasksteams-supabase`), or unzip `packs/backend-supabase.zip` and open `backend-supabase/phase-3-api/03-api-core/code` (README, "Get the code").
- Tools, checked in a terminal: Docker Desktop running (`docker compose version` prints `Docker Compose version v2...`); `supabase --version` prints `3.5.0`; `python --version` prints `Python 3.10` or newer (Windows: `py --version`); `curl.exe --version` (macOS and Linux: `curl --version`) prints `curl 8...`. **Deno** is only needed for the exercise (`deno --version` prints `deno 2...`; install: README, "What to install"). The function itself runs inside the Supabase Edge Runtime, so you do not install Deno for it.
- Ports 8000 (proxy) and 54321 to 54323 free (README, "Ports").
- Time: 120 minutes. Two sittings: stop after Step 7 (all TypeScript written), continue with the proxy and the runs.
- Source pack (optional): every new file is shown in full. The finished code, the exercise starter and the solution are in your clone under `capstones/backend-supabase/source/phase-3-api/03-api-core/`. Files unchanged from chapter 02 are not repeated.

## Steps
### Step 1. Register the function in `config.toml`
Open `supabase/config.toml`. Select the last block, `[auth.hook.custom_access_token]` (the last block of chapter 02, three lines with `enabled` and `uri`), and replace it with the text below. The text repeats that block unchanged and adds the two new blocks after it; everything above it stays as in chapter 02.

**File: `supabase/config.toml` (end of the file)**
```toml
[auth.hook.custom_access_token]
enabled = true
uri = "pg-functions://postgres/public/custom_access_token_hook"

# The API is one Edge Function (functions/api). It verifies the token itself and answers 401 as problem details,
# so the gateway's own JWT check is off for it.
[edge_runtime]
enabled = true
policy = "per_worker"
deno_version = 2

[functions.api]
verify_jwt = false
```
- `[edge_runtime]` is the container that runs functions. `policy = "per_worker"` is the value the CLI's own `config.toml` template writes: a worker stays alive between requests. The CLI reference recommends `"oneshot"` (a worker per request) for development with hot reload and `per_worker` for load tests, so **after you save a change to a function file, restart with `supabase stop` and `supabase start`** instead of relying on a reload. `deno_version = 2` selects Deno 2.
- `[functions.api] verify_jwt = false`: by default the platform rejects a request without a valid user JWT **before** your code runs, with its own error format. Our contract needs problem details, a public `/health`, and tokens that may come from Keycloak. So the check is off and `auth.ts` does it (never turn it off without such a check).

Check the file: run `supabase config validate` in the folder `tasksteams-supabase`. Expected: no problem reported, exit code `0` (typical). The function folder does not exist yet; the next step creates it.

### Step 2. The function's folder and `deno.json`
**PowerShell**
```powershell
New-Item -ItemType Directory -Path supabase\functions\api\routes | Out-Null
```
**bash**
```bash
mkdir -p supabase/functions/api/routes
```
Supabase finds the function by its **folder name** (`api`) and runs `index.ts`. Dependencies go into a `deno.json` next to it:

**File: `supabase/functions/api/deno.json`**
```json
{
  "imports": {
    "hono": "jsr:@hono/hono@^4.13.23",
    "jose": "npm:jose@^6.2.19",
    "postgres": "npm:postgres@3.4.10"
  }
}
```
An import map: `import { Hono } from 'hono'` means "the JSR package `@hono/hono`, any 4.x from 4.13.23". `jose` is the standard JavaScript library for JWTs. `postgres` is postgres.js, pinned to 3.4.10 (4.x exists since 2026-11-29; this lesson uses the 3.x API).

### Step 3. Configuration
All settings come from the environment, so the same code runs locally and hosted. A missing or bad value stops the function at start with a clear message.

**File: `supabase/functions/api/config.ts`**
```ts
// Every setting comes from the environment: supabase/functions/.env locally, `supabase secrets set` when hosted.
function required(name: string): string {
  const value = Deno.env.get(name)
  if (!value) throw new Error(`missing environment variable ${name}`)
  return value
}

function positive(name: string, fallback: number): number {
  const value = Number(Deno.env.get(name) ?? fallback)
  if (!Number.isInteger(value) || value < 1) throw new Error(`${name} must be a positive integer`)
  return value
}

const mode = Deno.env.get('AUTH_MODE') ?? 'supabase'
if (mode !== 'supabase' && mode !== 'oidc') throw new Error('AUTH_MODE must be supabase or oidc')

function databaseUrl(): string {
  const explicit = Deno.env.get('TASKS_APP_DATABASE_URL')
  if (explicit) return explicit
  // Local stack: reuse the host and database of SUPABASE_DB_URL, but connect as the limited role tasks_app.
  const url = new URL(required('SUPABASE_DB_URL'))
  // Under `supabase start` the host is supabase_db_<project>, which postgres.js cannot resolve; the container's network alias is `db`.
  if (url.hostname.startsWith('supabase_db_')) url.hostname = 'db'
  url.username = 'tasks_app'
  url.password = required('TASKS_APP_PASSWORD')
  return url.toString()
}

const explicitJwks = Deno.env.get('JWKS_URL')

export const config = {
  authMode: mode,
  issuer: required('TOKEN_ISSUER'),
  audience: required('TOKEN_AUDIENCE'),
  algorithms: mode === 'oidc' ? ['RS256'] : ['ES256', 'RS256'],
  // Supabase mode without JWKS_URL uses the key set Supabase injects; otherwise keys are fetched and cached from JWKS_URL.
  localJwks: mode === 'supabase' && !explicitJwks ? (Deno.env.get('SUPABASE_JWKS') ?? '') : '',
  jwksUrl: explicitJwks ?? (mode === 'oidc' ? required('JWKS_URL') : `${required('SUPABASE_URL')}/auth/v1/.well-known/jwks.json`),
  databaseUrl: databaseUrl(),
  publicBaseUrl: (Deno.env.get('PUBLIC_BASE_URL') ?? 'http://localhost:8000').replace(/\/+$/, ''),
  corsOrigins: (Deno.env.get('CORS_ORIGINS') ?? 'http://localhost:4200,http://localhost:5173')
    .split(',')
    .map((origin) => origin.trim())
    .filter(Boolean),
  rateLimit: positive('RATE_LIMIT_PER_MINUTE', 100),
  rateLimitAnonymous: positive('RATE_LIMIT_ANONYMOUS_PER_MINUTE', 30),
  maxBodyBytes: 1_048_576,
  version: '1.0.0',
}
```
- `Deno.env.get(name)` reads an environment variable. Supabase injects some (`SUPABASE_URL`, `SUPABASE_DB_URL`, `SUPABASE_JWKS`); the rest come from `supabase/functions/.env` (Step 8).
- **Two token modes.** `AUTH_MODE=supabase`: tokens from Supabase Auth, algorithms `ES256` or `RS256`. `AUTH_MODE=oidc`: tokens from Keycloak or Authentik, `RS256` only, and the key address `JWKS_URL` is required. The mode decides where roles come from (`auth.ts`).
- **`databaseUrl()`.** The function must **not** use `SUPABASE_DB_URL` as it is: that URL logs in as `postgres`, the all-powerful owner. The code keeps its host and database and swaps the user for `tasks_app`. Under `supabase start` the host is a container name that starts with `supabase_db_`, which postgres.js cannot resolve (Supabase's [development environment guide](https://supabase.com/docs/guides/functions/development-environment#reach-the-local-supabase-services) says to use `db` instead), so the `if` line replaces it. `url.password = ...` percent-encodes special characters for you. Hosted setups set `TASKS_APP_DATABASE_URL` instead (chapter 06).
- `localJwks`: in Supabase mode Supabase injects the public key set as `SUPABASE_JWKS`, so no network call is needed. Setting `JWKS_URL` forces the remote fetch (better in production: a key rotation needs no redeploy).
- `publicBaseUrl` is the address clients use. It goes into `Location` headers: inside the function, the request URL is an internal address, which clients must never see.

### Step 4. Problem details
**File: `supabase/functions/api/problem.ts`**
```ts
const TYPE_BASE = 'https://code101.example/problems/'

const TITLES: Record<string, string> = {
  'bad-request': 'Bad request',
  unauthorized: 'Unauthorized',
  forbidden: 'Forbidden',
  'not-found': 'Not found',
  'method-not-allowed': 'Method not allowed',
  conflict: 'Conflict',
  'payload-too-large': 'Payload too large',
  'unsupported-media-type': 'Unsupported media type',
  'precondition-failed': 'Precondition failed',
  'validation-error': 'Validation failed',
  'precondition-required': 'Precondition required',
  'rate-limited': 'Too many requests',
  'internal-error': 'Internal server error',
  'service-unavailable': 'Service unavailable',
}

export interface FieldError {
  pointer: string
  detail: string
}

interface Extra {
  errors?: FieldError[]
  code?: string
  headers?: Record<string, string>
}

export class ApiError extends Error {
  constructor(readonly status: number, readonly type: string, detail: string, readonly extra: Extra = {}) {
    super(detail)
  }
}

export const problems = {
  badRequest: (detail: string) => new ApiError(400, 'bad-request', detail),
  unauthorized: (detail = 'A bearer access token is required.') =>
    new ApiError(401, 'unauthorized', detail, { headers: { 'WWW-Authenticate': 'Bearer realm="tasksteams"' } }),
  forbidden: (detail: string) => new ApiError(403, 'forbidden', detail),
  notFound: (what: string) => new ApiError(404, 'not-found', `${what} was not found.`),
  methodNotAllowed: (allow: string[]) =>
    new ApiError(405, 'method-not-allowed', 'This method is not allowed for this path.', { headers: { Allow: allow.join(', ') } }),
  conflict: (detail: string, code?: string) => new ApiError(409, 'conflict', detail, { code }),
  tooLarge: () => new ApiError(413, 'payload-too-large', 'The request body is larger than 1 MiB.'),
  unsupportedMediaType: () =>
    new ApiError(415, 'unsupported-media-type', 'The Content-Type must be application/json or application/merge-patch+json.'),
  preconditionFailed: (detail: string) => new ApiError(412, 'precondition-failed', detail),
  preconditionRequired: () => new ApiError(428, 'precondition-required', 'The If-Match header is required.'),
  validation: (errors: FieldError[], detail = 'One or more fields are invalid.') =>
    new ApiError(422, 'validation-error', detail, { errors }),
  unavailable: () =>
    new ApiError(503, 'service-unavailable', 'The database is not reachable. Try again shortly.', { headers: { 'Retry-After': '5' } }),
  internal: () => new ApiError(500, 'internal-error', 'An unexpected error occurred.'),
}

export function problemBody(error: ApiError, instance: string, traceId: string) {
  return {
    type: TYPE_BASE + error.type,
    title: TITLES[error.type] ?? 'Error',
    status: error.status,
    detail: error.message,
    instance,
    traceId,
    ...(error.extra.code ? { code: error.extra.code } : {}),
    ...(error.extra.errors ? { errors: error.extra.errors } : {}),
  }
}
```
**RFC 9457 "problem details"** is the standard shape for an HTTP error: `type` (a URI naming the kind of problem), `title`, `status`, `detail`, `instance` and, here, `traceId` and optional `code` and `errors`. `ApiError` is an exception that carries all of it; anywhere in the code you `throw problems.notFound('The team')` and the error handler (Step 7) turns it into the response. The four statuses the contract leaves open (405, 413, 415, 503) are the extra types at the end.

### Step 5. Verifying the token
**File: `supabase/functions/api/auth.ts`**
```ts
import { createLocalJWKSet, createRemoteJWKSet, jwtVerify, type JWTPayload, type JWTVerifyGetKey } from 'jose'
import { config } from './config.ts'
import { ApiError, problems } from './problem.ts'

export interface Principal {
  id: string
  roles: string[]
  scopes: string[]
  isAdmin: boolean
  username: string | null
  email: string | null
  displayName: string | null
}

const UUID = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i
let keys: JWTVerifyGetKey | undefined

function keySet(): JWTVerifyGetKey {
  if (!keys) {
    keys = config.localJwks ? createLocalJWKSet(JSON.parse(config.localJwks)) : createRemoteJWKSet(new URL(config.jwksUrl))
  }
  return keys
}

function strings(value: unknown): string[] {
  return Array.isArray(value) ? value.filter((item): item is string => typeof item === 'string') : []
}

function text(value: unknown): string | null {
  return typeof value === 'string' && value.trim() ? value.trim() : null
}

// One normalised caller, whichever identity provider signed the token.
function principalFrom(payload: JWTPayload): Principal {
  const id = String(payload.sub ?? '')
  if (!UUID.test(id)) throw problems.unauthorized('The token subject is not a user id.')
  const oidc = config.authMode === 'oidc'
  const claimed = oidc ? strings((payload.realm_access as { roles?: unknown } | undefined)?.roles) : strings(payload.roles)
  const roles = ['admin', 'member'].filter((role) => claimed.includes(role))
  const metadata = (payload.user_metadata ?? {}) as Record<string, unknown>
  return {
    id,
    roles: roles.length ? roles : ['member'],
    scopes: typeof payload.scope === 'string' ? payload.scope.split(' ').filter((scope) => scope.startsWith('tasks:')) : [],
    isAdmin: roles.includes('admin'),
    username: text(oidc ? payload.preferred_username : metadata.username),
    email: text(payload.email),
    displayName: text(oidc ? payload.name : metadata.full_name),
  }
}

export async function verifyBearer(header: string): Promise<Principal> {
  const match = /^Bearer\s+(\S+)$/i.exec(header)
  if (!match) throw problems.unauthorized('The Authorization header must be a Bearer token.')
  try {
    const { payload } = await jwtVerify(match[1], keySet(), {
      issuer: config.issuer,
      audience: config.audience,
      algorithms: config.algorithms,
      clockTolerance: 30,
      requiredClaims: ['exp', 'sub'],
    })
    return principalFrom(payload)
  } catch (error) {
    if (error instanceof ApiError) throw error
    throw problems.unauthorized('The access token is invalid or expired.')
  }
}
```
How a token is checked, in order:
1. The header must be `Authorization: Bearer <token>`.
2. `jwtVerify` finds the public key by the token's `kid` in the key set (`createLocalJWKSet` for the injected keys, `createRemoteJWKSet` for a URL: it caches the keys and refetches on an unknown `kid`, with a cooldown), verifies the **signature**, and checks `iss` (exactly the configured issuer), `aud` (contains the configured audience), `exp` (not expired, with 30 seconds of clock skew) and that the **algorithm** is in the allow-list. `algorithms` matters: without it an attacker could pick a weak algorithm. `alg: none` is never accepted.
3. `principalFrom` turns the claims into one `Principal`, whatever the provider. Roles: from `roles` (Supabase hook) or `realm_access.roles` (Keycloak). Only `admin` and `member` count; nobody without a role is an admin. Scopes: the `scope` string, only entries that start with `tasks:`.
4. Any failure becomes a 401 with a generic message: the reason (expired, wrong audience, bad signature) is not leaked to the caller.

### Step 6. Database access
**File: `supabase/functions/api/db.ts`**
```ts
import postgres from 'postgres'
import { config } from './config.ts'
import type { Principal } from './auth.ts'
import { ApiError, problems } from './problem.ts'

export type Row = Record<string, unknown>
export type Db = postgres.Sql

export const sql = postgres(config.databaseUrl, {
  max: 5,
  prepare: false, // the hosted transaction pooler (Supavisor) does not support prepared statements
  idle_timeout: 20,
  connect_timeout: 10,
  onnotice: () => {},
})

// Every statement in this API is static text with $1, $2 ... placeholders: user input only ever travels as a parameter.
export function run(db: Db, text: string, params: unknown[] = []): Promise<Row[]> {
  return db.unsafe(text, params as never[]) as unknown as Promise<Row[]>
}

// One transaction per request. The acting user is set for the audit trigger, and the user row exists after this point.
export async function withTx<T>(principal: Principal | null, work: (tx: Db) => Promise<T>): Promise<T> {
  const result = await sql.begin(async (tx) => {
    if (principal) {
      await run(tx, "SELECT set_config('app.current_user_id', $1, true)", [principal.id])
      await run(tx, 'SELECT id FROM ensure_user($1, $2, $3, $4)', [principal.id, principal.username, principal.email, principal.displayName])
    }
    return await work(tx)
  })
  return result as unknown as T
}

// A timestamp as text with microseconds, the exact value a keyset cursor must carry (a JavaScript Date keeps milliseconds only).
export const ts = (column: string): string => `to_char(${column} AT TIME ZONE 'UTC', 'YYYY-MM-DD"T"HH24:MI:SS.US"Z"')`

// SET a = $2, b = $3 for the keys of a validated body; column names come from the map, never from the client.
export function setClause(body: Row, columns: Record<string, string>, params: unknown[]): string {
  return Object.keys(body)
    .map((key) => `${columns[key]} = $${params.push(body[key])}`)
    .join(', ')
}

const UNAVAILABLE = ['CONNECTION_CLOSED', 'CONNECTION_ENDED', 'CONNECTION_DESTROYED', 'CONNECT_TIMEOUT', 'ECONNREFUSED', 'ENOTFOUND', 'ETIMEDOUT']

// SQLSTATE to problem: the custom codes come from the platform's stored functions (TS404, TS409, TS412, TS422).
export function toApiError(error: unknown): ApiError {
  if (error instanceof ApiError) return error
  const { code, message } = (error ?? {}) as { code?: string; message?: string }
  switch (code) {
    case 'TS404': return new ApiError(404, 'not-found', message ?? 'Not found.')
    case 'TS409': return problems.conflict(message ?? 'The request conflicts with the current state.')
    case 'TS412': return problems.preconditionFailed(message ?? 'The resource changed.')
    case 'TS422': return problems.validation([], message ?? 'One or more fields are invalid.')
    case '23505': return problems.conflict('A resource with the same name or key already exists.')
    case '23503':
    case '23514':
    case '22001':
      return problems.validation([], 'A value is missing, too long or refers to something that does not exist.')
  }
  if ((code && (UNAVAILABLE.includes(code) || code.startsWith('08') || code === '57P01' || code === '57P03'))) return problems.unavailable()
  return problems.internal()
}
```
- `postgres(url, {...})` creates a connection pool of at most 5 connections (Edge Functions are short-lived and the database has few connections; tune it in chapter 06). `prepare: false` avoids named prepared statements, which the hosted transaction pooler cannot route.
- `run(db, text, params)` is the only way SQL reaches the database in this project. `text` is **static** SQL with `$1`, `$2` placeholders and `params` carries the values: the database never parses user input as SQL, so injection is impossible by construction. `db.unsafe` is the name of postgres.js's "plain string" API (it is "unsafe" only if you glue user text into the string; this project never does).
- `withTx` opens a transaction, sets `app.current_user_id` (the platform's audit trigger reads this setting; the third argument `true` makes it last only for this transaction) and calls `ensure_user`, so the user's row exists before anything refers to it (`created_by` is a foreign key).
- `ts(column)` makes a text timestamp with microseconds. The reason is the keyset cursor in Step 7: JavaScript's `Date` keeps milliseconds, while Postgres keeps microseconds, so a cursor built from a `Date` could skip or repeat rows.
- `setClause` builds the `SET` part of an `UPDATE` from the keys of an **already validated** body; the map from JSON name to column name is ours, so a client can never name a column.
- `toApiError` is the one place that maps database errors to problems: the platform's `TS404`, `TS409`, `TS412`, `TS422` (raised by the stored functions) and Postgres's own `23505` (unique violation), `23503` (foreign key), `23514` (check), connection errors (503). Anything else is a 500 with a generic text; the cause goes to the log with the trace id, never to the client.

### Step 7. HTTP helpers, access checks, idempotency, middleware, errors, routes
**File: `supabase/functions/api/http.ts`**
```ts
import type { Context } from 'hono'
import { config } from './config.ts'
import type { Principal } from './auth.ts'
import { type Db, type Row, run } from './db.ts'
import { problems, type FieldError } from './problem.ts'

export type Env = { Variables: { principal: Principal | null; authError: string; traceId: string } }
export type Ctx = Context<Env>

const UUID = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i

export function uuidParam(c: Ctx, name: string): string {
  const value = c.req.param(name) ?? ''
  if (!UUID.test(value)) throw problems.badRequest(`${name} must be a UUID.`)
  return value
}

// Request bodies -------------------------------------------------------------

export async function readJson(c: Ctx): Promise<Row> {
  const type = (c.req.header('Content-Type') ?? '').split(';')[0].trim().toLowerCase()
  if (type !== 'application/json' && type !== 'application/merge-patch+json') throw problems.unsupportedMediaType()
  if (Number(c.req.header('Content-Length') ?? '0') > config.maxBodyBytes) throw problems.tooLarge()
  const text = await c.req.text()
  if (new TextEncoder().encode(text).length > config.maxBodyBytes) throw problems.tooLarge()
  let value: unknown
  try {
    value = JSON.parse(text)
  } catch {
    throw problems.badRequest('The body is not valid JSON.')
  }
  if (typeof value !== 'object' || value === null || Array.isArray(value)) throw problems.badRequest('The body must be a JSON object.')
  return value as Row
}

// Validation: a spec maps each allowed field to a check that returns an error text or null ---------

export type Check = (value: unknown) => string | null

export const str = (min: number, max: number): Check => (value) => {
  if (typeof value !== 'string') return 'must be a string'
  if (min > 0 ? value.trim().length < min || value.length > max : value.length > max) {
    return min > 0 ? `must be between ${min} and ${max} characters` : `must be at most ${max} characters`
  }
  return null
}
export const oneOf = (...allowed: string[]): Check => (value) =>
  typeof value === 'string' && allowed.includes(value) ? null : `must be one of ${allowed.join(', ')}`
export const uuid: Check = (value) => (typeof value === 'string' && UUID.test(value) ? null : 'must be a UUID')
export const bool: Check = (value) => (typeof value === 'boolean' ? null : 'must be true or false')
export const date: Check = (value) =>
  typeof value === 'string' && /^\d{4}-\d{2}-\d{2}$/.test(value) && !Number.isNaN(Date.parse(`${value}T00:00:00Z`)) ? null : 'must be a date (YYYY-MM-DD)'
export const pattern = (regex: RegExp, hint: string): Check => (value) => (typeof value === 'string' && regex.test(value) ? null : hint)
export const nullable = (check: Check): Check => (value) => (value === null ? null : check(value))

export function validate(body: Row, spec: Record<string, Check>, required: string[] = [], minProperties = 0): Row {
  const errors: FieldError[] = []
  for (const key of Object.keys(body)) {
    if (!Object.hasOwn(spec, key)) errors.push({ pointer: `/${key}`, detail: 'is not allowed' })
  }
  for (const key of required) {
    if (!Object.hasOwn(body, key)) errors.push({ pointer: `/${key}`, detail: 'is required' })
  }
  for (const [key, check] of Object.entries(spec)) {
    const detail = Object.hasOwn(body, key) ? check(body[key]) : null
    if (detail) errors.push({ pointer: `/${key}`, detail })
  }
  if (minProperties > 0 && Object.keys(body).length < minProperties) errors.push({ pointer: '', detail: `must have at least ${minProperties} field` })
  if (errors.length) throw problems.validation(errors)
  return body
}

// ETag and If-Match ------------------------------------------------------------

export const etagOf = (version: number): string => `"${version}"`

function parseIfMatch(header: string): number {
  const match = /^"(\d{1,9})"$/.exec(header.trim())
  if (!match) throw problems.badRequest('If-Match must be a quoted version such as "3".')
  return Number(match[1])
}

export function requireIfMatch(c: Ctx): number {
  const header = c.req.header('If-Match')
  if (header === undefined) throw problems.preconditionRequired()
  return parseIfMatch(header)
}

export function optionalIfMatch(c: Ctx): number | null {
  const header = c.req.header('If-Match')
  return header === undefined ? null : parseIfMatch(header)
}

export function checkVersion(current: number, expected: number, what: string): void {
  if (current !== expected) throw problems.preconditionFailed(`The ${what} changed since you read it (current version ${current}).`)
}

export function notModified(c: Ctx, version: number): boolean {
  const header = c.req.header('If-None-Match')
  if (header === undefined) return false
  return header
    .split(',')
    .map((tag) => tag.trim().replace(/^W\//, ''))
    .some((tag) => tag === '*' || tag === etagOf(version))
}

// Keyset pagination ------------------------------------------------------------

export type Cursor = [string | null, string]

export function parseLimit(raw: string | undefined): number {
  if (raw === undefined) return 25
  const limit = Number(raw)
  if (!Number.isInteger(limit) || limit < 1 || limit > 100) throw problems.badRequest('limit must be an integer from 1 to 100.')
  return limit
}

export function parseSort<T extends string>(raw: string | undefined, allowed: readonly T[], fallback: T): T {
  if (raw === undefined) return fallback
  if (!(allowed as readonly string[]).includes(raw)) throw problems.badRequest(`sort must be one of ${allowed.join(', ')}.`)
  return raw as T
}

export function likePrefix(raw: string): string {
  if (raw.length > 100) throw problems.badRequest('q must have at most 100 characters.')
  return raw.replace(/[\\%_]/g, '\\$&') + '%'
}

function encodeCursor(sort: string, key: Cursor): string {
  return btoa(JSON.stringify({ s: sort, k: key })).replaceAll('+', '-').replaceAll('/', '_').replace(/=+$/, '')
}

export function decodeCursor(raw: string | undefined, sort: string): Cursor | null {
  if (raw === undefined) return null
  try {
    const parsed = JSON.parse(atob(raw.replaceAll('-', '+').replaceAll('_', '/')))
    const [first, second] = parsed.k
    if (parsed.s === sort && (typeof first === 'string' || first === null) && typeof second === 'string') return [first, second]
  } catch {
    // falls through to the problem below
  }
  throw problems.badRequest('The cursor is not valid.')
}

// "Rows after the cursor" for an ORDER BY (time, id) with the same direction on both columns. It adds its values to params.
export function after(params: unknown[], cursor: Cursor | null, time: string, id: string, dir: 'asc' | 'desc', types: [string, string]): string | null {
  if (!cursor) return null
  const first = params.push(cursor[0])
  const second = params.push(cursor[1])
  return `(${time}, ${id}) ${dir === 'asc' ? '>' : '<'} ($${first}::${types[0]}, $${second}::${types[1]})`
}

export interface PageSpec {
  columns: string
  from: string
  where: string[]
  params: unknown[]
  order: string
  keys: [string, string]
  sort: string
  limit: number
}

export async function runPage(db: Db, spec: PageSpec) {
  const clause = spec.where.length ? `WHERE ${spec.where.join(' AND ')}` : ''
  const rows = await run(
    db,
    `SELECT ${spec.columns}, ${spec.keys[0]} AS _k1, ${spec.keys[1]} AS _k2 FROM ${spec.from} ${clause} ORDER BY ${spec.order} LIMIT ${spec.limit + 1}`,
    spec.params,
  )
  const items = rows.slice(0, spec.limit)
  const last = items[items.length - 1]
  const nextCursor = rows.length > spec.limit && last ? encodeCursor(spec.sort, [last._k1 as string | null, last._k2 as string]) : null
  return {
    items: items.map(({ _k1, _k2, ...item }) => item),
    page: { limit: spec.limit, nextCursor },
  }
}
```
What each part is for:
- **Types.** `Env` declares the per-request variables Hono carries (`principal`, `authError`, `traceId`); `Ctx` is Hono's request context with them.
- **`readJson`** accepts only `application/json` and `application/merge-patch+json` (415 otherwise), refuses bodies over 1 MiB twice (the declared `Content-Length` and the real size: a lying client cannot slip through) and answers 400 for broken JSON.
- **Validation.** A "spec" maps each allowed field to a check function. `validate` rejects unknown fields (the contract's `additionalProperties: false`), missing required fields, and bad values, and returns **every** problem at once as `errors: [{pointer, detail}]`, where `pointer` is a JSON Pointer such as `/name`. The detail `must be between 1 and 80 characters` is the contract's own example.
- **ETag.** The ETag is the quoted `version` (`"3"`). `requireIfMatch` answers 428 when the header is missing; `checkVersion` answers 412 when it is stale; `notModified` implements `If-None-Match` for the 304.
- **Keyset pagination.** Instead of "page 3" (offset), a page ends with a **cursor**: the sort key and id of the last row, encoded as base64url JSON (opaque to clients). The next page asks for rows strictly after it with a row comparison `(created_at, id) < ($1, $2)`, which a composite index answers without scanning skipped rows and which stays correct when rows are inserted. `runPage` asks for `limit + 1` rows: if the extra one exists there is a next page. The cursor carries the `sort` name, so a cursor from another sort order is a 400. `likePrefix` escapes `\`, `%` and `_` so a user's `q` is matched literally.

**File: `supabase/functions/api/access.ts`**
```ts
import type { Principal } from './auth.ts'
import { type Db, run } from './db.ts'
import { problems } from './problem.ts'

export type Access = 'admin' | 'lead' | 'member'

// The caller's standing in a team, or null when the team does not exist or is not visible to the caller.
export async function teamAccess(db: Db, principal: Principal, teamId: string): Promise<Access | null> {
  if (principal.isAdmin) {
    const found = await run(db, 'SELECT 1 FROM teams WHERE id = $1', [teamId])
    return found.length ? 'admin' : null
  }
  const found = await run(db, 'SELECT role FROM team_members WHERE team_id = $1 AND user_id = $2', [teamId, principal.id])
  return found.length ? (found[0].role as Access) : null
}

// Strangers get 404, so ids cannot be probed; a member who needs more than member rights gets 403.
export function needAccess(access: Access | null, what: string, minimum: 'member' | 'lead' = 'member'): Access {
  if (!access) throw problems.notFound(what)
  if (minimum === 'lead' && access === 'member') throw problems.forbidden('Only a team lead or an admin may do this.')
  return access
}

export function requireAdmin(principal: Principal): void {
  if (!principal.isAdmin) throw problems.forbidden('The admin role is required.')
}
```
Object-level authorization in three small functions. `teamAccess` answers "what is this caller to this team?" (admin, lead, member or nothing). `needAccess` turns "nothing" into a 404 (so a stranger cannot learn that a team exists) and "member where lead is needed" into a 403.

**File: `supabase/functions/api/idempotency.ts`**
```ts
import { config } from './config.ts'
import type { Principal } from './auth.ts'
import { type Db, type Row, run, withTx } from './db.ts'
import { type Ctx, etagOf } from './http.ts'
import { problems } from './problem.ts'

export interface Resource {
  path: (body: Row) => string
  versioned: boolean
}

async function sha256(text: string): Promise<string> {
  const digest = await crypto.subtle.digest('SHA-256', new TextEncoder().encode(text))
  return Array.from(new Uint8Array(digest), (byte) => byte.toString(16).padStart(2, '0')).join('')
}

// Runs a create inside one transaction. With an Idempotency-Key the first response is stored in the same transaction,
// so a replay returns it unchanged (Idempotent-Replayed: true) and the same key with another body is a 422.
// A second request that arrives while the first is still running waits for it, then replays (the contract says 409 here).
export async function created(c: Ctx, principal: Principal, request: Row, resource: Resource, work: (tx: Db) => Promise<Row>): Promise<Response> {
  const key = c.req.header('Idempotency-Key')
  if (key !== undefined && (key.length < 8 || key.length > 128)) throw problems.badRequest('Idempotency-Key must have 8 to 128 characters.')
  const hash = key ? await sha256(`${c.req.method} ${c.req.path} ${JSON.stringify(request)}`) : ''
  const outcome = await withTx(principal, async (tx) => {
    if (key) {
      await run(tx, 'DELETE FROM idempotency_keys WHERE user_id = $1 AND key = $2 AND expires_at < now()', [principal.id, key])
      const claim = await run(
        tx,
        'INSERT INTO idempotency_keys (user_id, key, request_hash) VALUES ($1, $2, $3) ON CONFLICT (user_id, key) DO NOTHING RETURNING key',
        [principal.id, key, hash],
      )
      if (claim.length === 0) {
        const [stored] = await run(tx, 'SELECT request_hash, response_body FROM idempotency_keys WHERE user_id = $1 AND key = $2', [principal.id, key])
        if (stored.request_hash !== hash) {
          throw problems.validation([], 'The Idempotency-Key was already used with a different request.')
        }
        return { body: stored.response_body as Row, replayed: true }
      }
    }
    const body = await work(tx)
    if (key) {
      await run(tx, 'UPDATE idempotency_keys SET status_code = 201, response_body = $3::jsonb WHERE user_id = $1 AND key = $2', [
        principal.id,
        key,
        JSON.stringify(body),
      ])
    }
    return { body, replayed: false }
  })
  c.header('Location', config.publicBaseUrl + resource.path(outcome.body))
  if (resource.versioned) c.header('ETag', etagOf(Number(outcome.body.version)))
  if (outcome.replayed) c.header('Idempotent-Replayed', 'true')
  return c.json(outcome.body, 201)
}
```
An **idempotency key** makes "create" safe to retry: if a phone sends the request, loses the connection and sends it again, only one team is created. All four creates share this function. In one transaction: delete an expired key of the same caller, try to claim the key (`ON CONFLICT DO NOTHING`); if somebody else holds it, load the stored answer and either replay it (same request hash) or refuse (different request: 422); otherwise do the work and store the answer. Because claim and answer are in **one** transaction, a failure of the work rolls the claim back too. A concurrent second request blocks on the unique key until the first commits, then replays (ADR-10 of the TDD). The `Location` header is absolute (`PUBLIC_BASE_URL` + path) and `ETag` is the new version.

**File: `supabase/functions/api/middleware.ts`**
```ts
import type { MiddlewareHandler } from 'hono'
import { verifyBearer } from './auth.ts'
import { config } from './config.ts'
import { type Row, run, sql } from './db.ts'
import type { Ctx, Env } from './http.ts'
import { ApiError, problems } from './problem.ts'

const ALLOW_HEADERS = 'Authorization, Content-Type, If-Match, If-None-Match, Idempotency-Key'
const EXPOSE_HEADERS = 'ETag, Location, RateLimit-Limit, RateLimit-Remaining, RateLimit-Reset, Retry-After, Idempotent-Replayed'

// 1. A trace id, security headers and one JSON log line per request. No token, body or query string is ever logged.
export const trace: MiddlewareHandler<Env> = async (c, next) => {
  const traceId = crypto.randomUUID().replaceAll('-', '')
  const started = performance.now()
  c.set('traceId', traceId)
  c.header('X-Trace-Id', traceId)
  c.header('X-Content-Type-Options', 'nosniff')
  c.header('Cache-Control', 'no-store')
  c.header('Referrer-Policy', 'no-referrer')
  c.header('Content-Security-Policy', "default-src 'none'; frame-ancestors 'none'")
  await next()
  console.log(JSON.stringify({
    ts: new Date().toISOString(),
    level: 'info',
    traceId,
    method: c.req.method,
    path: new URL(c.req.url).pathname,
    status: c.res.status,
    ms: Math.round(performance.now() - started),
    userId: c.get('principal')?.id ?? null,
  }))
}

// 2. CORS allow-list: exact origins only, never a wildcard. Browsers send an OPTIONS preflight first.
export const cors: MiddlewareHandler<Env> = async (c, next) => {
  const origin = c.req.header('Origin')
  const allowed = origin !== undefined && config.corsOrigins.includes(origin)
  if (origin !== undefined && allowed) {
    c.header('Access-Control-Allow-Origin', origin)
    c.header('Vary', 'Origin')
    c.header('Access-Control-Expose-Headers', EXPOSE_HEADERS)
  }
  if (c.req.method !== 'OPTIONS') return await next()
  if (!allowed) throw problems.forbidden('This origin is not allowed.')
  c.header('Access-Control-Allow-Methods', 'GET, POST, PUT, PATCH, DELETE')
  c.header('Access-Control-Allow-Headers', ALLOW_HEADERS)
  c.header('Access-Control-Max-Age', '600')
  return c.body(null, 204)
}

// 3. Who is calling? A bad token is remembered here and answered with 401 only by the routes that need a user.
export const authenticate: MiddlewareHandler<Env> = async (c, next) => {
  c.set('principal', null)
  const header = c.req.header('Authorization')
  if (header) {
    try {
      c.set('principal', await verifyBearer(header))
    } catch (error) {
      c.set('authError', error instanceof ApiError ? error.message : 'The access token is invalid.')
    }
  }
  await next()
}

// 4. Fixed-window rate limit kept in Postgres (an Edge Function has no memory that survives between requests).
export const rateLimit: MiddlewareHandler<Env> = async (c, next) => {
  const principal = c.get('principal')
  const forwarded = c.req.header('X-Forwarded-For')?.split(',')[0].trim()
  const bucket = principal ? `user:${principal.id}` : `ip:${forwarded || 'unknown'}`
  const limit = principal ? config.rateLimit : config.rateLimitAnonymous
  let rows: Row[]
  try {
    rows = await run(sql, 'SELECT * FROM rate_limit_hit($1, $2, 60)', [bucket, limit])
  } catch {
    return await next() // the database is down: the handlers answer 503 themselves
  }
  const hit = rows[0]
  c.header('RateLimit-Limit', String(limit))
  c.header('RateLimit-Remaining', String(hit.remaining))
  c.header('RateLimit-Reset', String(hit.reset_seconds))
  if (!hit.allowed) {
    throw new ApiError(429, 'rate-limited', 'Too many requests. Slow down.', { headers: { 'Retry-After': String(Math.max(1, Number(hit.reset_seconds))) } })
  }
  await next()
}

// Used by the routes -------------------------------------------------------------

export function requireUser(c: Ctx) {
  const principal = c.get('principal')
  if (!principal) throw problems.unauthorized(c.get('authError') || undefined)
  return principal
}

// Scope check: a valid token without the scope gets 403. Role and team checks come later, inside the handler.
export const need = (scope: string): MiddlewareHandler<Env> => async (c, next) => {
  if (!requireUser(c).scopes.includes(scope)) throw problems.forbidden(`The scope ${scope} is required.`)
  await next()
}
```
**Middleware** is code that wraps every request: it runs before the handler, calls `await next()` to continue, and can act again after. The order (set in `index.ts`) is: `trace`, `cors`, `authenticate`, `rateLimit`, then the route.
- `trace` gives each request a 32 character id (returned as `X-Trace-Id` and put in every problem) and writes one JSON log line afterwards. `Cache-Control: no-store` stops shared caches from keeping authenticated data; the others are standard hardening headers.
- `cors` allows a browser origin only if it is in the list. A browser first sends an `OPTIONS` **preflight** asking "may I send these headers?"; we answer `204` with the allowed methods and headers, or 403 for an unknown origin. `Expose-Headers` lists the response headers a browser's JavaScript may read (otherwise `ETag` and `Location` are hidden from it).
- `authenticate` never fails: a bad token is remembered and only the routes that need a user answer 401. So `/health` stays public.
- `rateLimit` calls `rate_limit_hit` (migration 0200) with a bucket per user (or per client address when anonymous: 100 and 30 per 60 seconds by default) and sets the three `RateLimit-*` headers on every answer; over the limit it throws 429 with `Retry-After`. If the database is down the limiter steps aside and the handlers report 503.
- `need('tasks:read')` is a tiny middleware **factory** used on each route: a valid token without the scope is a 403.

**File: `supabase/functions/api/errors.ts`**
```ts
import type { Hono } from 'hono'
import { toApiError } from './db.ts'
import type { Ctx, Env } from './http.ts'
import { ApiError, problemBody, problems } from './problem.ts'

// Every error leaves the API as RFC 9457 problem details, with the headers that were already prepared (CORS, RateLimit-*).
export function errorResponse(c: Ctx, error: unknown): Response {
  const problem = toApiError(error)
  const traceId = c.get('traceId') ?? ''
  if (problem.status >= 500) {
    const cause = error instanceof Error ? `${error.name}: ${error.message}` : String(error)
    console.error(JSON.stringify({ level: 'error', traceId, status: problem.status, cause }))
  }
  const headers = new Headers(c.res.headers)
  headers.set('Content-Type', 'application/problem+json')
  for (const [name, value] of Object.entries(problem.extra.headers ?? {})) headers.set(name, value)
  const instance = new URL(c.req.url).pathname.replace(/^\/api/, '') || '/'
  return new Response(JSON.stringify(problemBody(problem, instance, traceId)), { status: problem.status, headers })
}

// Hono answers an unknown path and a known path with the wrong method the same way; the contract wants 404 and 405.
export function notFoundResponse(c: Ctx, app: Hono<Env>): Response {
  const path = new URL(c.req.url).pathname
  const allow = new Set<string>()
  for (const route of app.routes) {
    if (route.method === 'ALL' || route.method === c.req.method) continue
    const pattern = new RegExp(`^${route.path.replace(/:[^/]+/g, '[^/]+')}$`)
    if (pattern.test(path)) allow.add(route.method)
  }
  const problem: ApiError = allow.size ? problems.methodNotAllowed([...allow].sort()) : problems.notFound('The path')
  return errorResponse(c, problem)
}
```
`errorResponse` is the single exit for every error: it maps the exception (`toApiError`), logs 5xx with the trace id, keeps the headers prepared so far (CORS, rate limit) and writes the problem as `application/problem+json`. `instance` is the request path without the internal `/api` prefix. `notFoundResponse` checks whether the path exists under another method: then it is a 405 with `Allow`, else a 404.

**File: `supabase/functions/api/routes/platform.ts`**
```ts
import { Hono } from 'hono'
import { config } from '../config.ts'
import { run, sql, ts, withTx } from '../db.ts'
import { after, decodeCursor, type Env, likePrefix, parseLimit, runPage } from '../http.ts'
import { need, requireUser } from '../middleware.ts'

export const platform = new Hono<Env>()

// Public: no token. 200 when the database answers, 503 and "degraded" when it does not.
platform.get('/health', async (c) => {
  try {
    await run(sql, 'SELECT 1')
    return c.json({ status: 'ok', version: config.version, database: 'up' })
  } catch {
    return c.json({ status: 'degraded', version: config.version, database: 'down' }, 503)
  }
})

// The caller, with roles and scopes from the token and teams from the database.
platform.get('/v1/me', need('tasks:read'), async (c) => {
  const principal = requireUser(c)
  const me = await withTx(principal, async (tx) => {
    const [user] = await run(tx, 'SELECT id, username, email, display_name AS "displayName" FROM users WHERE id = $1', [principal.id])
    const teams = await run(
      tx,
      'SELECT m.team_id AS "teamId", t.name, m.role FROM team_members m JOIN teams t ON t.id = m.team_id WHERE m.user_id = $1 ORDER BY t.name',
      [principal.id],
    )
    return { ...user, roles: principal.roles, scopes: principal.scopes, teams }
  })
  return c.json(me)
})

platform.get('/v1/users', need('tasks:read'), async (c) => {
  const principal = requireUser(c)
  const limit = parseLimit(c.req.query('limit'))
  const params: unknown[] = []
  const where: string[] = []
  const q = c.req.query('q')
  if (q) {
    const like = params.push(likePrefix(q))
    where.push(`(lower(u.username) LIKE lower($${like}) OR lower(u.display_name) LIKE lower($${like}))`)
  }
  const cursor = after(params, decodeCursor(c.req.query('cursor'), 'users'), 'u.created_at', 'u.id', 'asc', ['timestamptz', 'uuid'])
  if (cursor) where.push(cursor)
  const page = await withTx(principal, (tx) =>
    runPage(tx, {
      columns: 'u.id, u.username, u.display_name AS "displayName"',
      from: 'users u',
      where,
      params,
      order: 'u.created_at, u.id',
      keys: [ts('u.created_at'), 'u.id::text'],
      sort: 'users',
      limit,
    }))
  return c.json(page)
})
```
`/health` is public. `/v1/me` runs inside `withTx`, so the user row has just been created if this was the caller's first request (the contract: "the user row is created on the first authenticated request"). Note `params.push(...)` returns the new length, which **is** the placeholder number: that is how the code builds `$1`, `$2` ... without ever concatenating a value.

**File: `supabase/functions/api/routes/teams.ts`**
```ts
import { Hono } from 'hono'
import { needAccess, requireAdmin, teamAccess } from '../access.ts'
import { run, setClause, ts, withTx } from '../db.ts'
import { created } from '../idempotency.ts'
import {
  after, checkVersion, decodeCursor, type Env, etagOf, likePrefix, oneOf, parseLimit, parseSort, readJson, requireIfMatch, runPage, str, uuid,
  uuidParam, validate,
} from '../http.ts'
import { need, requireUser } from '../middleware.ts'
import { problems } from '../problem.ts'

export const teams = new Hono<Env>()

const TEAM_COLUMNS = `t.id, t.name, t.description, (SELECT count(*)::int FROM team_members m WHERE m.team_id = t.id) AS "memberCount",
  t.created_by AS "createdBy", t.version, t.created_at AS "createdAt", t.updated_at AS "updatedAt"`
const MEMBER_COLUMNS = `m.user_id AS "userId", u.username, u.display_name AS "displayName", m.role, m.joined_at AS "joinedAt"`
const MEMBER_FROM = 'team_members m JOIN users u ON u.id = m.user_id'

teams.get('/v1/teams', need('tasks:read'), async (c) => {
  const principal = requireUser(c)
  const limit = parseLimit(c.req.query('limit'))
  const sort = parseSort(c.req.query('sort'), ['-createdAt', 'createdAt'] as const, '-createdAt')
  const dir = sort === 'createdAt' ? 'asc' : 'desc'
  const params: unknown[] = []
  const where: string[] = []
  if (!principal.isAdmin) {
    where.push(`EXISTS (SELECT 1 FROM team_members m WHERE m.team_id = t.id AND m.user_id = $${params.push(principal.id)})`)
  }
  const q = c.req.query('q')
  if (q) where.push(`lower(t.name) LIKE lower($${params.push(likePrefix(q))})`)
  const cursor = after(params, decodeCursor(c.req.query('cursor'), sort), 't.created_at', 't.id', dir, ['timestamptz', 'uuid'])
  if (cursor) where.push(cursor)
  const page = await withTx(principal, (tx) =>
    runPage(tx, {
      columns: TEAM_COLUMNS,
      from: 'teams t',
      where,
      params,
      order: `t.created_at ${dir}, t.id ${dir}`,
      keys: [ts('t.created_at'), 't.id::text'],
      sort,
      limit,
    }))
  return c.json(page)
})

teams.post('/v1/teams', need('tasks:write'), async (c) => {
  const principal = requireUser(c)
  requireAdmin(principal)
  const body = validate(await readJson(c), { name: str(1, 80), description: str(0, 500), leadUserId: uuid }, ['name'])
  return await created(c, principal, body, { path: (team) => `/v1/teams/${team.id}`, versioned: true }, async (tx) => {
    const [made] = await run(tx, 'SELECT id FROM create_team($1, $2, $3, $4)', [body.name, body.description ?? '', body.leadUserId ?? principal.id, principal.id])
    const [team] = await run(tx, `SELECT ${TEAM_COLUMNS} FROM teams t WHERE t.id = $1`, [made.id])
    return team
  })
})

teams.get('/v1/teams/:teamId', need('tasks:read'), async (c) => {
  const principal = requireUser(c)
  const teamId = uuidParam(c, 'teamId')
  const team = await withTx(principal, async (tx) => {
    needAccess(await teamAccess(tx, principal, teamId), 'The team')
    const [row] = await run(tx, `SELECT ${TEAM_COLUMNS} FROM teams t WHERE t.id = $1`, [teamId])
    return row
  })
  c.header('ETag', etagOf(Number(team.version)))
  return c.json(team)
})

teams.patch('/v1/teams/:teamId', need('tasks:write'), async (c) => {
  const principal = requireUser(c)
  const teamId = uuidParam(c, 'teamId')
  const team = await withTx(principal, async (tx) => {
    needAccess(await teamAccess(tx, principal, teamId), 'The team', 'lead')
    const expected = requireIfMatch(c)
    const body = validate(await readJson(c), { name: str(1, 80), description: str(0, 500) }, [], 1)
    const [current] = await run(tx, 'SELECT version FROM teams WHERE id = $1 FOR UPDATE', [teamId])
    checkVersion(Number(current.version), expected, 'team')
    const params: unknown[] = [teamId]
    await run(tx, `UPDATE teams SET ${setClause(body, { name: 'name', description: 'description' }, params)} WHERE id = $1`, params)
    const [row] = await run(tx, `SELECT ${TEAM_COLUMNS} FROM teams t WHERE t.id = $1`, [teamId])
    return row
  })
  c.header('ETag', etagOf(Number(team.version)))
  return c.json(team)
})

teams.delete('/v1/teams/:teamId', need('tasks:admin'), async (c) => {
  const principal = requireUser(c)
  requireAdmin(principal)
  const teamId = uuidParam(c, 'teamId')
  const removed = await withTx(principal, (tx) => run(tx, 'DELETE FROM teams WHERE id = $1 RETURNING id', [teamId]))
  if (removed.length === 0) throw problems.notFound('The team')
  return c.body(null, 204)
})

// Members ------------------------------------------------------------------------

teams.get('/v1/teams/:teamId/members', need('tasks:read'), async (c) => {
  const principal = requireUser(c)
  const teamId = uuidParam(c, 'teamId')
  const limit = parseLimit(c.req.query('limit'))
  const params: unknown[] = [teamId]
  const where = ['m.team_id = $1']
  const cursor = after(params, decodeCursor(c.req.query('cursor'), 'members'), 'm.joined_at', 'm.user_id', 'asc', ['timestamptz', 'uuid'])
  if (cursor) where.push(cursor)
  const page = await withTx(principal, async (tx) => {
    needAccess(await teamAccess(tx, principal, teamId), 'The team')
    return await runPage(tx, {
      columns: MEMBER_COLUMNS,
      from: MEMBER_FROM,
      where,
      params,
      order: 'm.joined_at, m.user_id',
      keys: [ts('m.joined_at'), 'm.user_id::text'],
      sort: 'members',
      limit,
    })
  })
  return c.json(page)
})

teams.put('/v1/teams/:teamId/members/:userId', need('tasks:write'), async (c) => {
  const principal = requireUser(c)
  const teamId = uuidParam(c, 'teamId')
  const userId = uuidParam(c, 'userId')
  const result = await withTx(principal, async (tx) => {
    needAccess(await teamAccess(tx, principal, teamId), 'The team', 'lead')
    const body = validate(await readJson(c), { role: oneOf('lead', 'member') }, ['role'])
    const user = await run(tx, 'SELECT 1 FROM users WHERE id = $1', [userId])
    if (user.length === 0) throw problems.notFound('The user')
    const rows = await run(tx, 'SELECT user_id, role FROM team_members WHERE team_id = $1 FOR UPDATE', [teamId])
    const existing = rows.find((row) => row.user_id === userId)
    const leads = rows.filter((row) => row.role === 'lead').length
    if (existing?.role === 'lead' && body.role === 'member' && leads === 1) throw problems.conflict('A team needs at least one lead.', 'last_lead')
    await run(
      tx,
      'INSERT INTO team_members (team_id, user_id, role) VALUES ($1, $2, $3) ON CONFLICT (team_id, user_id) DO UPDATE SET role = EXCLUDED.role',
      [teamId, userId, body.role],
    )
    const [member] = await run(tx, `SELECT ${MEMBER_COLUMNS} FROM ${MEMBER_FROM} WHERE m.team_id = $1 AND m.user_id = $2`, [teamId, userId])
    return { member, inserted: !existing }
  })
  return c.json(result.member, result.inserted ? 201 : 200)
})

teams.delete('/v1/teams/:teamId/members/:userId', need('tasks:write'), async (c) => {
  const principal = requireUser(c)
  const teamId = uuidParam(c, 'teamId')
  const userId = uuidParam(c, 'userId')
  await withTx(principal, async (tx) => {
    needAccess(await teamAccess(tx, principal, teamId), 'The team', 'lead')
    const rows = await run(tx, 'SELECT user_id, role FROM team_members WHERE team_id = $1 FOR UPDATE', [teamId])
    const existing = rows.find((row) => row.user_id === userId)
    if (!existing) throw problems.notFound('The member')
    if (existing.role === 'lead' && rows.filter((row) => row.role === 'lead').length === 1) {
      throw problems.conflict('The last lead of a team cannot be removed.', 'last_lead')
    }
    await run(tx, 'DELETE FROM team_members WHERE team_id = $1 AND user_id = $2', [teamId, userId])
  })
  return c.body(null, 204)
})
```
Read one handler to see the whole pattern, for example `PATCH /v1/teams/:teamId`:
1. `need('tasks:write')`: scope (403).
2. `uuidParam`: the path id must be a UUID (400).
3. Inside **one transaction**: `needAccess(..., 'lead')` (404 for strangers, 403 for plain members); `requireIfMatch` (428); `readJson` and `validate` (415, 413, 400, 422; `minProperties = 1` so `{}` is refused); `SELECT ... FOR UPDATE` locks the row and `checkVersion` compares (412); then `UPDATE` with parameters from `setClause`. The platform's trigger `bump_version` raises the version only if a value really changed.
4. The new `ETag` (the new version) goes into the response.
Other points: `create_team` is the platform's stored function (it also makes the lead a member in the same transaction); `DELETE /v1/teams/:id` needs the scope `tasks:admin` **and** the admin role (the intersection the contract demands); `PUT .../members/:userId` returns 201 when the member was added and 200 when only the role changed (`inserted: !existing`), and refuses to demote or remove the last lead (409, `code: last_lead`).

**File: `supabase/functions/api/index.ts`**
```ts
import { Hono } from 'hono'
import { errorResponse, notFoundResponse } from './errors.ts'
import type { Env } from './http.ts'
import { authenticate, cors, rateLimit, trace } from './middleware.ts'
import { platform } from './routes/platform.ts'
import { teams } from './routes/teams.ts'

// Supabase routes /functions/v1/api/* to this function and keeps the function name in the path, so every route lives under /api.
const app = new Hono<Env>().basePath('/api')

app.use('*', trace, cors, authenticate, rateLimit)
app.route('/', platform)
app.route('/', teams)

app.onError((error, c) => errorResponse(c, error))
app.notFound((c) => notFoundResponse(c, app))

export default { fetch: app.fetch }
```
`new Hono().basePath('/api')` is required because the Edge Runtime keeps the function name in the path (the gateway strips only `/functions/v1/`). `app.use('*', ...)` registers the four middleware for every path; `app.route('/', platform)` mounts a group of routes; `onError` and `notFound` route every failure through `errorResponse`. `export default { fetch: app.fetch }` is the Edge Function entry point (the form shown in Supabase's routing guide).

### Step 8. The environment for the function
Two templates, one per token mode. You copy one to `supabase/functions/.env` (git-ignored), which the local stack reads on `supabase start`. Create both template files in the folder `supabase/functions/` (next to the folder `api`), each with exactly the text shown. **You change no value in them for the lessons**; the variables are explained in the [README, "Configure"](../../README.md#configure).

**File: `supabase/functions/.env.supabase.example`**
```text
# Copy to supabase/functions/.env (git-ignored). The local stack reads that file on `supabase start`.
# Mode 1: tokens issued by Supabase Auth (self-contained stack).
AUTH_MODE=supabase
TOKEN_ISSUER=http://127.0.0.1:54321/auth/v1
TOKEN_AUDIENCE=authenticated
# Password of the database role tasks_app (created by the baseline migration, fake and local).
TASKS_APP_PASSWORD=tasks_app_local_only
# Absolute URLs in Location headers: the address clients use, not the function's own address.
PUBLIC_BASE_URL=http://localhost:8000
CORS_ORIGINS=http://localhost:4200,http://localhost:5173
RATE_LIMIT_PER_MINUTE=100
RATE_LIMIT_ANONYMOUS_PER_MINUTE=30
```
**File: `supabase/functions/.env.oidc.example`**
```text
# Copy to supabase/functions/.env (git-ignored). The local stack reads that file on `supabase start`.
# Mode 2: tokens issued by Keycloak (the platform's realm tasksteams), so the web, mobile and desktop clients work unchanged.
# Start Keycloak first: docker compose -p platform up -d --wait keycloak   (in the platform capstone folder)
AUTH_MODE=oidc
TOKEN_ISSUER=http://localhost:8180/realms/tasksteams
TOKEN_AUDIENCE=tasks-api
# The function runs in a container: it reaches Keycloak on the host through host.docker.internal.
JWKS_URL=http://host.docker.internal:8180/realms/tasksteams/protocol/openid-connect/certs
# Authentik instead (see tutorials/authentik/GUIDE.md):
#   TOKEN_ISSUER=http://localhost:9000/application/o/tasks-teams/
#   JWKS_URL=http://host.docker.internal:9000/application/o/tasks-teams/jwks/
TASKS_APP_PASSWORD=tasks_app_local_only
PUBLIC_BASE_URL=http://localhost:8000
CORS_ORIGINS=http://localhost:4200,http://localhost:5173
RATE_LIMIT_PER_MINUTE=100
RATE_LIMIT_ANONYMOUS_PER_MINUTE=30
```
Why the issuer is `localhost:8180` but the keys come from `host.docker.internal:8180`: the **issuer** is a name compared as text (it is what Keycloak writes into tokens, the address your browser uses); the **key address** is where the function actually connects, and from inside a container `localhost` means the container itself. A secret name may not start with `SUPABASE_` (reserved), which is why none of ours do.

**File: `scripts/use_mode.py`**
```python
#!/usr/bin/env python3
"""Choose how the API verifies tokens: copy the matching example to supabase/functions/.env. Standard library only.

  python scripts/use_mode.py supabase    tokens issued by Supabase Auth (self-contained stack)
  python scripts/use_mode.py oidc        tokens issued by Keycloak or Authentik (the clients work unchanged)

Restart the stack afterwards: supabase stop, then supabase start (the function environment is read at start).
"""
import shutil
import sys
from pathlib import Path

FUNCTIONS = Path(__file__).resolve().parent.parent / "supabase" / "functions"


def main(argv):
    if len(argv) != 2 or argv[1] not in ("supabase", "oidc"):
        print(__doc__)
        return 2
    source = FUNCTIONS / f".env.{argv[1]}.example"
    target = FUNCTIONS / ".env"
    shutil.copyfile(source, target)
    print(f"mode {argv[1]}: copied {source.name} to {target.name}; restart the stack (supabase stop, supabase start)")
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv))
```
The script only copies one file over another. By hand that is PowerShell `Copy-Item supabase\functions\.env.supabase.example supabase\functions\.env` and bash `cp supabase/functions/.env.supabase.example supabase/functions/.env` (use `.env.oidc.example` for mode `oidc`).

### Step 9. The proxy for the contract's base URL
Supabase serves the function at `http://127.0.0.1:54321/functions/v1/api/...`. The contract, the clients and the conformance script use `http://localhost:8000/health` and `http://localhost:8000/v1/...`. One small container bridges the two. Create the folder `proxy` in the project root (PowerShell `New-Item -ItemType Directory -Force -Path proxy | Out-Null`, bash `mkdir -p proxy`), then these two files: `docker-compose.yml` in the project root, `Caddyfile` inside `proxy`.

**File: `docker-compose.yml`**
```yaml
name: tasksteams-supabase

# One small container in front of the Supabase gateway: the contract's base URL is http://localhost:8000
# and its paths are /health and /v1/..., while Supabase serves the function under /functions/v1/api/....
services:
  proxy:
    image: caddy:2.11.9-alpine
    user: "65532:65532"
    ports:
      - "127.0.0.1:8000:8000"
    volumes:
      - ./proxy/Caddyfile:/etc/caddy/Caddyfile:ro
    extra_hosts:
      - "host.docker.internal:host-gateway"
    read_only: true
    tmpfs:
      - /data
      - /config
    cap_drop:
      - ALL
    security_opt:
      - no-new-privileges:true
    healthcheck:
      test: ["CMD", "wget", "-q", "-O", "/dev/null", "http://127.0.0.1:8000/_proxy/health"]
      interval: 5s
      timeout: 3s
      retries: 10
```
- `name:` is the Compose project name (containers are called `tasksteams-supabase-proxy-1`).
- `image: caddy:2.11.9-alpine` is the pinned version of the small web server **Caddy** (the tag exists on Docker Hub).
- `user: "65532:65532"` runs it as a non-root user; `read_only: true` makes its file system read-only except the two `tmpfs` (memory) folders Caddy needs; `cap_drop: [ALL]` and `no-new-privileges` remove Linux capabilities and the ability to gain more.
- `ports: "127.0.0.1:8000:8000"` publishes the port to your machine **only** (not to the network).
- `extra_hosts: host.docker.internal:host-gateway` makes the name `host.docker.internal` point at your machine from inside the container (Docker Desktop does it already; Linux needs this line). The Supabase gateway runs on your machine at port 54321, so the proxy goes through that name.
- The `healthcheck` asks the proxy itself (`/_proxy/health`, answered without Supabase) so `docker compose up --wait` knows when it is ready.

**File: `proxy/Caddyfile`**
```text
{
	admin off
	auto_https off
}

:8000 {
	respond /_proxy/health "ok" 200

	# Browser origins that may call the API. Everything else gets no CORS headers.
	@allowed_origin header_regexp origin Origin ^http://localhost:(4200|5173)$
	@preflight {
		method OPTIONS
		header_regexp origin Origin ^http://localhost:(4200|5173)$
	}

	handle @preflight {
		header Access-Control-Allow-Origin "{http.request.header.Origin}"
		header Access-Control-Allow-Methods "GET, POST, PUT, PATCH, DELETE"
		header Access-Control-Allow-Headers "Authorization, Content-Type, If-Match, If-None-Match, Idempotency-Key"
		header Access-Control-Max-Age "600"
		header Vary "Origin"
		respond 204
	}

	handle {
		header @allowed_origin {
			>Access-Control-Allow-Origin "{http.request.header.Origin}"
			>Access-Control-Expose-Headers "ETag, Location, RateLimit-Limit, RateLimit-Remaining, RateLimit-Reset, Retry-After, Idempotent-Replayed"
			>Vary "Origin"
		}
		# /health -> /functions/v1/api/health, /v1/me -> /functions/v1/api/v1/me (the query string is kept)
		uri prefix /functions/v1/api
		reverse_proxy host.docker.internal:54321 {
			# The local gateway adds "Access-Control-Allow-Origin: *"; the allow-list above replaces it.
			header_down -Access-Control-Allow-Origin
			header_down -Access-Control-Allow-Methods
			header_down -Access-Control-Allow-Headers
			header_down -Access-Control-Allow-Credentials
			header_down -Access-Control-Expose-Headers
			header_down -Access-Control-Max-Age
		}
	}
}
```
(The Caddyfile uses tab indentation: keep the tabs; if your editor turned them into spaces Caddy still reads the file, only `caddy fmt` would complain.) Line by line:
- The first block (global options): `admin off` closes Caddy's admin API, `auto_https off` stops it from trying to get certificates (it serves plain HTTP on a local port).
- `:8000 { ... }` serves everything on port 8000. `respond /_proxy/health "ok" 200` is the proxy's own health answer.
- `@allowed_origin` and `@preflight` are **matchers**: the first matches a request whose `Origin` header is exactly `http://localhost:4200` or `:5173`; the second adds `method OPTIONS`.
- `handle @preflight`: answer a preflight from an allowed origin directly with `204` and the allow headers. A preflight from any other origin falls through to the second `handle` and reaches the function, which answers 403.
- `handle { ... }`: all other requests. For an allowed origin the `header` block adds the CORS response headers (`>` means "after the answer arrived", so they win over what upstream sent). `uri prefix /functions/v1/api` puts the function path in front of the request path. `reverse_proxy host.docker.internal:54321` forwards to the Supabase gateway.
- Why the `header_down -...` lines: the **local** Supabase gateway (Kong) runs a CORS plugin on functions that adds `Access-Control-Allow-Origin: *` to every answer, overwriting the function's allow-list. The proxy strips those headers and sets its own. Hosted Supabase does not do this, so the function's own `cors` middleware is the allow-list there ([ADR-12](../../TDD.md)).

### Step 10. Start everything and predict
**Terminal (folder `tasksteams-supabase`)**
```bash
python scripts/make_signing_key.py
python scripts/use_mode.py supabase
supabase stop
supabase start
python scripts/create_fixture_users.py
docker compose -p tasksteams-supabase up -d --wait
```
(Windows: `py` instead of `python` if needed.) The first command only matters on a clean folder (the pack): the config points at `signing_keys.json`, and the script keeps an existing key. `supabase start` reads `supabase/functions/.env` and serves the function. Expected: `supabase start` ends with `Started supabase local development setup.`; the last command pulls `caddy:2.11.9-alpine` the first time and ends with the proxy container `Healthy` (typical wording: `Container tasksteams-supabase-proxy-1  Healthy`). The three scripts print (typical; on Windows the path has a backslash; when you continue from chapter 02 the key line says `kept supabase/signing_keys.json (it already exists)` and the user lines say `exists  alice (...)`):
```text
wrote supabase/signing_keys.json with 1 ES256 key (git-ignored, never commit it)
mode supabase: copied .env.supabase.example to .env; restart the stack (supabase stop, supabase start)
created alice (a11ce000-0000-4000-8000-000000000001)
created bob (b0b00000-0000-4000-8000-000000000002)
created carol (ca401000-0000-4000-8000-000000000003)
fixture users ready: 3
```
(In the order of the commands: `make_signing_key.py`, `use_mode.py`, then `create_fixture_users.py`.)

**Predict before you run.** Without any token: what does `GET /health` return? What does `GET /v1/me` return? And `PUT /v1/me`? Write down status codes and (for the last two) the `type` of the problem.

## Run it
**PowerShell** (folder `tasksteams-supabase`)
```powershell
curl.exe -s http://127.0.0.1:8000/health
curl.exe -s -i http://127.0.0.1:8000/v1/me
curl.exe -s -i -X PUT http://127.0.0.1:8000/v1/me
```
**bash**
```bash
curl -s http://127.0.0.1:8000/health
curl -s -i http://127.0.0.1:8000/v1/me
curl -s -i -X PUT http://127.0.0.1:8000/v1/me
```
Expected output (derived from the code; header order and exact casing may differ, the `traceId` is a random 32 character hex string):
```text
{"status":"ok","version":"1.0.0","database":"up"}

HTTP/1.1 401 Unauthorized
Content-Type: application/problem+json
Www-Authenticate: Bearer realm="tasksteams"
Ratelimit-Limit: 30
Ratelimit-Remaining: 29
Ratelimit-Reset: 60
...
{"type":"https://code101.example/problems/unauthorized","title":"Unauthorized","status":401,"detail":"A bearer access token is required.","instance":"/v1/me","traceId":"<32 hex characters>"}

HTTP/1.1 405 Method Not Allowed
Allow: GET
Content-Type: application/problem+json
...
{"type":"https://code101.example/problems/method-not-allowed","title":"Method not allowed","status":405,"detail":"This method is not allowed for this path.","instance":"/v1/me","traceId":"<32 hex characters>"}
```
**Answers:** `/health` is public (200); `/v1/me` without a token is a 401 problem; `PUT /v1/me` is a 405 with `Allow: GET` (the path exists, the method does not). The anonymous rate-limit numbers start at 30 because no token means the per-address budget.

Now with a token. Run the token block of the [README, "Get a token and call the API by hand"](../../README.md#get-a-token-and-call-the-api-by-hand) (it sets `$KEY` and bob's `$TOKEN`), then:

**PowerShell**
```powershell
curl.exe -s http://127.0.0.1:8000/v1/me -H "Authorization: Bearer $TOKEN"
curl.exe -s "http://127.0.0.1:8000/v1/teams?limit=1" -H "Authorization: Bearer $TOKEN"
'{"name":"Not allowed"}' | curl.exe -s -i -X POST http://127.0.0.1:8000/v1/teams -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" --data-binary "@-"
curl.exe -s -i http://127.0.0.1:8000/v1/me -H "Authorization: Bearer not.a.token"
```
**bash**
```bash
curl -s http://127.0.0.1:8000/v1/me -H "Authorization: Bearer $TOKEN"
curl -s "http://127.0.0.1:8000/v1/teams?limit=1" -H "Authorization: Bearer $TOKEN"
curl -s -i -X POST http://127.0.0.1:8000/v1/teams -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" -d '{"name":"Not allowed"}'
curl -s -i http://127.0.0.1:8000/v1/me -H "Authorization: Bearer not.a.token"
```
Expected (derived from the seed and the code):
```text
{"id":"b0b00000-0000-4000-8000-000000000002","username":"bob","email":"bob@tasksteams.test","displayName":"Bob Member","roles":["member"],"scopes":["tasks:read","tasks:write"],"teams":[{"teamId":"7ea00000-0000-4000-8000-000000000002","name":"Mobile Team","role":"member"},{"teamId":"7ea00000-0000-4000-8000-000000000001","name":"Platform Team","role":"member"}]}
{"items":[{"id":"7ea00000-0000-4000-8000-000000000002","name":"Mobile Team","description":"Builds the phone apps.","memberCount":2,"createdBy":"a11ce000-0000-4000-8000-000000000001","version":1,"createdAt":"<time>","updatedAt":"<time>"}],"page":{"limit":1,"nextCursor":"<opaque text>"}}
HTTP/1.1 403 Forbidden
...
{"type":"https://code101.example/problems/forbidden","title":"Forbidden","status":403,"detail":"The admin role is required.","instance":"/v1/teams","traceId":"..."}
HTTP/1.1 401 Unauthorized
...
{"type":"https://code101.example/problems/unauthorized","title":"Unauthorized","status":401,"detail":"The access token is invalid or expired.","instance":"/v1/me","traceId":"..."}
```
The two teams have the same `created_at` (one `INSERT`), so the tie-break `id DESC` puts the Mobile Team first. Bob (a plain member) cannot create a team: the scope `tasks:write` is fine, the **role** is not.

If the function does not start, read its log: `docker logs supabase_edge_runtime_tasksteams-supabase` (typical container name; list the names with `docker ps --format "{{.Names}}"` and pick the one that contains `edge_runtime`). A message `missing environment variable ...` names the setting.

## How it works
1. A request to `http://localhost:8000/v1/me` reaches Caddy, which adds `/functions/v1/api` and forwards to the Supabase gateway on 54321. The gateway sends `/api/v1/me` to the Edge Runtime, which runs `index.ts` in a worker.
2. Hono matches the path, runs the four middleware, then the route handler. A route opens one transaction, does its checks and SQL, and returns JSON. Any `throw` ends up in `errorResponse`.
3. The function reaches Postgres as `tasks_app`. The platform's stored functions and triggers do the rules (`create_team` now; `complete_task` and `reassign_task` in chapter 04); the audit trigger knows the caller from `app.current_user_id`.
4. **Misconception:** "PostgREST can do all this with filters". It cannot produce a version `ETag`, `Location`, `Idempotent-Replayed`, problem details or the contract's paths; and exposing the stored functions through it would let a caller name any actor.
5. **Misconception:** "turning off `verify_jwt` makes the function public". It only turns off the platform's check; `authenticate` and `need()` still protect every route except `/health`.

## Try it
**Rung 1, guided.** The ETag rules as two small functions, run with Deno. Create a folder `try03` next to `tasksteams-supabase`, save the file below in it as `etag.ts` (or copy `exercise/starter/etag.ts` from your clone), and fill the four TODOs. Run it inside `try03` with `deno run etag.ts`.

**File: `exercise/starter/etag.ts`**
```ts
// Exercise 03: the ETag rules of the contract as two small functions. Run with: deno run etag.ts

export function etagOf(version: number): string {
  // TODO 1: return the strong ETag of a version: the number in double quotes, for example "3"
  return ''
}

export function parseIfMatch(header: string | undefined): { status: number; version?: number } {
  // TODO 2: no header at all means the request must be refused with 428
  // TODO 3: a header that is not a quoted whole number (for example 3 without quotes) means 400
  // TODO 4: otherwise answer { status: 200, version: <the number> }
  return { status: 0 }
}

if (import.meta.main) {
  console.log(etagOf(3))
  console.log(JSON.stringify(parseIfMatch(undefined)))
  console.log(JSON.stringify(parseIfMatch('3')))
  console.log(JSON.stringify(parseIfMatch('"3"')))
}
```
Goal: four lines: `"3"`, then `{"status":428}`, `{"status":400}`, `{"status":200,"version":3}`.

**Rung 2, change.** Add `compare(current: number, expected: number): number` returning 200 when equal and 412 when not, and print `compare(4, 3)`.

**Rung 3, stretch (optional).** The function makes about three database round trips per request (rate limit, `ensure_user`, the statement). Design a way to cut one of them without losing correctness (a short in-memory cache of "user exists"? rate limiting in the proxy?). Write down what you give up. No single answer.

<details><summary>Solution (rung 1)</summary>

**File: `exercise/solution/etag.ts`**
```ts
// Exercise 03: the ETag rules of the contract as two small functions. Run with: deno run etag.ts

export function etagOf(version: number): string {
  return `"${version}"`
}

export function parseIfMatch(header: string | undefined): { status: number; version?: number } {
  if (header === undefined) return { status: 428 }
  const match = /^"(\d{1,9})"$/.exec(header.trim())
  if (!match) return { status: 400 }
  return { status: 200, version: Number(match[1]) }
}

if (import.meta.main) {
  console.log(etagOf(3))
  console.log(JSON.stringify(parseIfMatch(undefined)))
  console.log(JSON.stringify(parseIfMatch('3')))
  console.log(JSON.stringify(parseIfMatch('"3"')))
}
```
Expected output:
```text
"3"
{"status":428}
{"status":400}
{"status":200,"version":3}
```
`3` without quotes does not match the pattern `"digits"`, so it is a 400; `undefined` means the header was absent (428). The real function in `http.ts` throws problems instead of returning a status, but the rules are the same.
</details>

## Check yourself
1. Why does the code build the SQL text from fixed strings and a `params` array? <details><summary>Answer</summary>User values only travel as parameters, never inside the SQL text, so they cannot change the statement (no SQL injection).</details>
2. A user who is not a member asks for `GET /v1/teams/<id>` of an existing team. Status? <details><summary>Answer</summary>404, so the caller cannot learn that the team exists. A member who lacks lead rights for a `PATCH` gets 403.</details>
3. Why does the cursor carry the sort name? <details><summary>Answer</summary>A cursor from one sort order is meaningless in another; the function refuses it with 400 instead of returning wrong rows.</details>
4. **Predict:** two identical `POST /v1/teams` requests arrive with the same `Idempotency-Key`. How many teams exist afterwards and what header does the second answer carry? <details><summary>Answer</summary>One team; `Idempotent-Replayed: true` with the same body and status 201.</details>
5. **Find the bug:** a developer changes `config.ts` so the function connects with `SUPABASE_DB_URL` unchanged. What is lost? <details><summary>Answer</summary>The function would run as `postgres`, the owner: no least privilege, it could change the schema and rewrite the audit log, and a bug in one query could damage anything.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| `missing environment variable TASKS_APP_PASSWORD` in the function log (typical) | `supabase/functions/.env` was not created or the stack was not restarted | `python scripts/use_mode.py supabase`, then `supabase stop` and `supabase start` |
| `401` with `The access token is invalid or expired.` for a fresh token | `TOKEN_ISSUER` does not match the token's `iss`, or the stack still signs with HS256 | compare with `inspect_token.py`; check `signing_keys_path` |
| `502 Bad Gateway` from the proxy (typical) | The Supabase stack is not running, or the proxy cannot reach `host.docker.internal:54321` | `supabase status`; on Linux keep the `extra_hosts` line |
| `404 Not found` for `/v1/me` straight on port 54321 | The path needs the prefix there | use `/functions/v1/api/v1/me`, or port 8000 |
| Browser console: two `Access-Control-Allow-Origin` values | You bypassed the proxy and hit the gateway | call port 8000 |
| `permission denied for function ...` in the log | A function was created without a grant for `tasks_app` | add `GRANT EXECUTE ... TO tasks_app` in a migration |
| `deno: command not found` in the exercise | Deno is not installed or the terminal is old | install Deno, open a new terminal |
| `error: ... imports ... 'hono'` (typical Deno message) | You ran the exercise from the function folder | run it from the `try03` folder |

## Best practice
Verify every token yourself against the issuer's public keys, check issuer, audience, expiry and the algorithm list, and keep the database role of an API as small as the API's job. Source: RFC 8725, "JSON Web Token Best Current Practices" https://www.rfc-editor.org/info/rfc8725 and Supabase, "JSON Web Token (JWT)" https://supabase.com/docs/guides/auth/jwts

## Going further
- Supabase docs: [Edge Functions](https://supabase.com/docs/guides/functions) cover the runtime, secrets and limits.
- The platform [chapter 01](../../../platform/tutorials/phase-1-contract/01-openapi-contract.md) is the contract these routes implement.
- Chapter 04 adds projects, tasks, comments and the audit log.

## Summary
- You explained why the contract needs a function and a proxy, and served it on port 8000.
- You verified tokens in two modes and mapped claims to one `Principal`.
- You returned every error as problem details, with CORS, a rate limit and a trace id.
- You implemented health, `me`, users, teams and members with parameterised SQL, `If-Match` and idempotent creates.

## Next lesson
04. The API resources: projects, tasks (filters, `dueDate` paging, `complete`, `reassign`), comments and the audit log.
