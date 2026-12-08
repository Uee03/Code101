# TDD: Web client, Angular (Tasks and Teams)

| Field | Value |
|-------|-------|
| Id | web-angular |
| Level | 201 |
| Status | Written, not yet run end to end; browser sign-in, storage, renewal and accessibility checks are manual (section 10) |
| Depends on | `platform` (contract, realm client `tasks-web`) and any one backend on port 8000 |
| Stack | Angular 22.3.0 and CLI 22.3.0 (standalone, signals, zoneless by default since v21), TypeScript 6.0.3 (Angular 22 accepts `>=6.0.0 <6.1.0` only), RxJS 7.8.2, `ng-openapi-gen` 1.1.0, `angular-oauth2-oidc` 22.0.2, `tsx` 4.23.15 (script runner), Node 26.13.1 and npm 11.20.0 (Angular 22 supports Node `^26.0.0`), `node:26-alpine` and `nginxinc/nginx-unprivileged:1.30-alpine`. Sources for every pin: [VERSIONS.md](VERSIONS.md) |
| Estimated learner time | 5 chapters, about 20 hours (4 weeks, 5 hours a week) |
| Last updated | 2026-11-23 |

## 1. Purpose and learning goals
Build the web client of the "Tasks and Teams" family in Angular. It signs users in with Keycloak, shows teams, projects, tasks, comments and the admin audit log, and works unchanged against the Python, ASP.NET, Go or Rust backend because it only knows the [platform contract](../platform/TDD.md). The React client ([web-react](../web-react/TDD.md)) has **the same screens, requirement ids (`W-xx`) and phases**, so you can pick one or compare them side by side.

Skills gained: (1) generate a typed API client from `openapi.yaml` instead of writing `HttpClient` calls by hand; (2) sign in with the authorization code flow plus PKCE and keep tokens out of storage and URLs; (3) model server state with signals and use RxJS only where a stream fits; (4) use `ETag`, `If-Match` and `Idempotency-Key` for optimistic updates, rollback and 412 conflicts; (5) turn RFC 9457 problem details and 401, 403, 404, 429 and network errors into clear screens and banners; (6) page lists with opaque cursors ("load more") and keep filters in the URL; (7) meet key WCAG 2.2 AA criteria with semantic HTML, focus management and live regions; (8) ship a production build behind nginx with a strict Content Security Policy.

Prerequisites (Web 101, `tutorials/web/101-zero-to-hero`): 03 Forms and semantic HTML, 04 CSS basics, 06 Flexbox, 07 Grid and responsive design, 08 JavaScript basics, 09 The DOM and events, 10 TypeScript first steps, 11 TypeScript in the browser (`fetch` and modules), 12 the personal page project. Platform chapters 01 (contract) and 03 (Keycloak) are recommended.

**TypeScript versions.** Web 101 uses TypeScript 7.0.2 to teach the language. This capstone pins **its own** version because Angular 22 only accepts TypeScript `>=6.0.0 <6.1.0` ([version compatibility](https://angular.dev/reference/versions)). The React capstone pins 5.9.x for a different reason (its generator's peer range). The language you learn in Web 101 carries over; only the compiler version in `package.json` differs.

## 2. Scope
**In scope:** the screens in section 3.1, generated client, PKCE sign-in, token handling, error handling, accessibility, Docker production image, smoke scripts, the five chapters.
**Out of scope:** a backend-for-frontend, server-side rendering, offline write queue (offline is detected and shown, writes are disabled), push notifications, i18n beyond English strings in one place, e2e and unit test suites (lessons may mention testing; none is provided), file attachments, drag and drop.
**Assumptions:** the platform stack (Postgres 17, Keycloak 26.8.2) and one backend run on the host; browsers are current Edge, Chrome, Firefox or Safari; learner uses `localhost`, never `127.0.0.1`, in the browser, because the token issuer is `http://localhost:8180/realms/tasksteams` and must match exactly.
**Constraints:** dev server on 4200 (not in Docker); Docker runs the platform stack for development and the production image in chapter 05, and both are temporary (`docker compose down -v --remove-orphans`); no secrets in the repository (the realm client is public); the contract is never edited here. English UI strings stay next to their templates (no translation catalogue). The small exercises practise single protocol ideas; they are not copies of the application.

## 3. Requirements

### 3.1 Screens and routes
| Screen | Route | Access | Operations used (operationId) | Notes |
|--------|-------|--------|-------------------------------|-------|
| Login | `/login` | public | none (OIDC discovery) | Button "Sign in"; shows `error` from the callback |
| Callback | `/auth/callback` | public | token endpoint (library) | "Signing you in" status; removes `code` and `state` from the URL |
| Dashboard | `/` | signed in | `getMe`, `getHealth` | Greeting, roles, scopes, my teams (from `getMe`), API status |
| Teams | `/teams` | signed in | `listTeams`, `createTeam`, `deleteTeam` | Search `q`, sort, load more; create and delete for admin |
| Team detail | `/teams/:teamId` | member | `getTeam`, `updateTeam`, `listMembers`, `putMember`, `removeMember` | Edit with `If-Match`; member tab; lead controls hidden for members |
| Projects | `/teams/:teamId/projects` | member | `listProjects`, `createProject`, `updateProject`, `deleteProject` | Show or hide archived; create, archive, restore and delete for leads |
| Tasks | `/projects/:projectId` | member | `getProject`, `listTasks`, `createTask`, `listMembers` | List and board views, filters, load more, create task |
| Task detail | `/tasks/:taskId` | member | `getTask`, `updateTask`, `completeTask`, `reassignTask`, `deleteTask`, `listComments`, `createComment`, `deleteComment` | Optimistic edit, 412 dialog, comments |
| Audit log | `/admin/audit` | admin | `listAuditLog`, `getMe` | Needs scope `tasks:admin` (step-up sign-in); filters, load more |
| Forbidden | `/forbidden` | public | none | "You do not have access" panel; target of `adminGuard` when the caller is not an admin |
| Not found | `**` | public | none | 404 page with link home |

**Diagram 3: routes and guards.** Open [diagrams/03-routes-and-guards.drawio](diagrams/03-routes-and-guards.drawio) (VS Code extension "Draw.io Integration", id `hediet.vscode-drawio`, or drag the file onto https://app.diagrams.net).

How to read it:
- Three boxes group the routes by guard: public routes, routes behind `authGuard` (signed in), and `/admin/audit` behind `authGuard` and `adminGuard`.
- Arrows are the navigation a user normally follows (Dashboard to Teams to Team detail to Projects to Tasks to Task detail); the arrow from Login to Callback is the redirect through Keycloak, and Callback returns to the route that was requested.
- `authGuard` sends an unsigned user to `/login?returnUrl=...`; `adminGuard` sends a non-admin to `/forbidden`, and starts the silent step-up sign-in when the user is an admin without the scope `tasks:admin`.
- Colours: blue sign-in routes, green signed-in screens, yellow admin screen, red error screens. Every route is lazy-loaded with `loadComponent`.

Cross-cutting UI: error banner (API and network), offline banner, 403 panel ("You do not have access"), 404 panel for a missing or invisible object (the API answers 404 for non-members, so the client never says "exists but forbidden"), 429 notice with a countdown, toast region for success messages.

### 3.2 Functional requirements
| Id | Requirement | Priority | Acceptance check | Phase |
|----|-------------|----------|------------------|-------|
| W-01 | The project is an Angular workspace written file by file (no `ng new`, no global Angular CLI), builds, and the dev server answers on port 4200 | Must | `npm run build` exits 0; `GET http://localhost:4200/` returns 200 | 1 |
| W-02 | `contract/openapi.yaml` is a verbatim copy of the platform file (27 operations) and is never edited | Must | file hash equals the platform file | 1 |
| W-03 | One npm script generates the client into `src/app/api` (git-ignored); `prebuild` and `prestart` run it | Must | `npm run api:gen` lists generated functions such as `getMe` | 1 |
| W-04 | API base URL, issuer and client id come from `src/environments`; defaults `http://localhost:8000`, `http://localhost:8180/realms/tasksteams`, `tasks-web` | Must | `environment.ts` holds all three; no URL appears elsewhere | 1 |
| W-05 | `npm run smoke` gets a token (client `tasks-smoke`) and calls `getHealth` and `getMe` through the generated client | Must | prints `health: ok` and `me: alice (admin)` | 1 |
| W-06 | Sign-in uses authorization code with PKCE `S256` and client `tasks-web`; scopes `openid profile email tasks:read tasks:write` | Must | `npm run smoke:auth`: authorization URL contains `code_challenge_method=S256` and Keycloak answers 200 | 2 |
| W-07 | Callback route completes sign-in, restores the original route, removes `code` and `state` from the address bar and history, shows `error` values | Must | manual: browser shows no `code=` after sign-in | 2 |
| W-08 | Tokens live in memory only; transient PKCE values may use `sessionStorage`; no token in `localStorage` or logs; no access or refresh token in any URL (the ID-token hint of W-11 is the one documented exception, section 12.1) | Must | `smoke:auth` prints the storage rules checked in `auth.config.ts`; manual DevTools check | 2 |
| W-09 | Access token is renewed with the refresh token before expiry; concurrent renewals share one request (refresh rotation is on) | Must | manual: after 6 minutes the app still calls the API; code review of the single-flight guard | 2 |
| W-10 | The bearer header is added only to requests for the API base URL; a 401 triggers one renewal and one retry, then sign-in | Must | code review of `auth.interceptor.ts`; `smoke` sends no token to other hosts | 2 |
| W-11 | Sign-out ends the Keycloak session (`id_token_hint`, post-logout redirect to `/login`) and clears memory | Must | manual: after sign-out `/teams` redirects to `/login` | 2 |
| W-12 | Guards: `authGuard`, `adminGuard`; opening `/admin/audit` without `tasks:admin` starts a step-up sign-in that adds the scope, silently through the SSO session | Must | alice reaches the audit page; bob sees the 403 panel | 2 |
| W-13 | App shell: header, nav, main landmark, skip link, user menu, route-change focus and title | Must | `build` ok; skip link is first tab stop | 3 |
| W-14 | Dashboard shows the caller, roles, scopes, my teams (from `getMe`) and API health | Must | page renders alice's two teams | 3 |
| W-15 | Teams list with search, sort and load more; admins create (with `Idempotency-Key`) and delete teams | Must | `smoke` follows `nextCursor` and prints `teams: 2` | 3 |
| W-16 | Team detail: edit name and description with `If-Match`; members tab: list, add, change role, remove (leads) | Must | 200 after edit; 412 path tested in W-24 | 3 |
| W-17 | Projects: list, create (key pattern `^[A-Z][A-Z0-9]{1,9}$` validated in the form), archive and restore | Must | project appears; duplicate key shows 409 text | 3 |
| W-18 | Task list and board views; filters status, priority, assignee, due range, title text and sort live in the query string; load more uses `page.nextCursor` | Must | `smoke` walks `listTasks` with `limit=2` until `nextCursor` is null | 3 |
| W-19 | Create task sends one `Idempotency-Key` per submit attempt and reuses it when the same submit is retried | Must | replay response has `Idempotent-Replayed: true` (smoke phase 4) | 3 |
| W-20 | Task detail: edit fields, complete, reassign (lead), delete (lead) | Must | task shows `done` and `completedAt` after complete | 3 |
| W-21 | Comments: list with load more, add, delete (author, lead, admin) | Must | new comment appears at the end | 3 |
| W-22 | Audit log screen for admins: filters entity type, actor, from, to; load more | Must | alice sees entries; bob gets the 403 panel | 3 |
| W-23 | Edits are applied optimistically, send the exact `ETag` value received as `If-Match`, replace the stored `ETag` from the response, and roll back on any error | Must | UI changes before the response; rollback restores the old values | 4 |
| W-24 | A 412 opens a conflict dialog showing server and local values with "Use the server version" and "Apply my changes on top"; the second choice re-reads the task and resends with the new `ETag` | Must | `smoke` prints `412 precondition-failed` for a stale `If-Match` | 4 |
| W-25 | One parser turns `application/problem+json` into an `ApiProblem` (type, status, title, detail, traceId, `errors[]`); `errors[].pointer` maps to form fields; the trace id is shown in support text | Must | `smoke` parses a 404 and a 422 with it | 4 |
| W-26 | 401, 403, 404, 429 and 5xx each have defined behaviour (section 4.4); 429 waits `Retry-After` seconds and retries only GET requests, once | Must | walk the table in the chapter; the problem parser reads `Retry-After` from a canned 429 response in `smoke` | 4 |
| W-27 | Offline banner (`online` and `offline` events plus failed requests); writes are disabled while offline; "Try again" re-fetches | Should | manual: DevTools offline mode shows the banner within 1 second | 4 |
| W-28 | WCAG 2.2 AA items of section 7.5 are met on every screen | Must | checklist in the chapter, keyboard-only walk | 4 |
| W-29 | Production nginx sends the CSP and headers of section 7.4; deep links fall back to `index.html` | Must | `curl -I` shows `Content-Security-Policy`; `/teams` returns 200 | 5 |
| W-30 | Fourteen CC0 icons from `assets/art` (section 8.2) are copied with their licence; thirteen are used from phase 3 and the alert icon from phase 4; each use has an accessible name | Should | files exist in `public/icons`; icon-only buttons have `aria-label` | 3 |
| W-31 | Multi-stage Dockerfile builds a non-root nginx image that serves the build on container port 8080 | Must | `docker build` exits 0; container healthy | 5 |
| W-32 | Run, check and clean up leaves no container, image or network behind | Must | `docker ps -a` and `docker images` show nothing from this lab | 5 |
| W-33 | Task detail revalidates on window focus with `If-None-Match`; a 304 keeps the data | Could | network tab shows 304 | 4 |

### 3.3 Non-functional requirements
| Area | Target |
|------|--------|
| Performance | Initial JavaScript under 250 kB gzip (read from the build output); every route except login is lazy-loaded; list pages request `limit=25` |
| Responsiveness and browsers | Works from 320 px width (WCAG reflow); current Edge, Chrome, Firefox, Safari |
| Accessibility | WCAG 2.2 level AA key criteria (section 7.5), full keyboard use |
| Security | Strict CSP, no `innerHTML` with API data, no token outside memory, run `npm audit --omit=dev` before shipping |
| i18n and reliability | English strings; dates via `Intl.DateTimeFormat` (the API sends UTC ISO 8601); every failed call ends in a visible message with a retry or a way back |

## 4. Architecture
**Diagram 1: system context.** Open [diagrams/01-system-context.drawio](diagrams/01-system-context.drawio) (VS Code extension "Draw.io Integration", id `hediet.vscode-drawio`, or drag the file onto https://app.diagrams.net).

How to read it:
- The learner uses the Angular SPA at `http://localhost:4200`. The SPA talks to two servers: Keycloak (`http://localhost:8180`, realm `tasksteams`, client `tasks-web`) for sign-in with the authorization code flow and PKCE, and one backend (`http://localhost:8000`) with JSON and a bearer token.
- The backend validates the token with the Keycloak signing keys (JWKS) and reads PostgreSQL 17 (`:5432`) as the database role `tasks_app`. Any of the four backends (Python, ASP.NET, Go, Rust) fits the same box.
- The dashed arrow is build time: `contract/openapi.yaml` (a copy of the platform file) is turned into the typed client by `npm run api:gen`.

**Diagram 2: layers inside the SPA.** Open [diagrams/02-spa-layers.drawio](diagrams/02-spa-layers.drawio) (same viewer as above).

How to read it:
- Each box is a folder under `src/app`; an arrow points to the layer that is called. The big chain is Router, Pages, Signal stores, generated Api, HTTP interceptors, then the Backend; the interceptors also ask `AuthService` for the token and `AuthService` talks to Keycloak.
- Pages read signals from stores and render Shared UI; pages use Core services for notices, connectivity and retry; only stores call the generated `Api`; only `http/` and `auth/` touch tokens.
- Colours: blue routing and pages, green data, yellow helpers, red HTTP and auth. Dashed boxes are outside the SPA.

| Component | Responsibility |
|-----------|----------------|
| Router | Lazy `loadComponent` per screen, `authGuard`, `adminGuard`, query-string state for filters, page title and focus per navigation (`core/title-focus.ts`) |
| Page components | Standalone, `ChangeDetectionStrategy.OnPush`, read signals from stores, no `HttpClient` calls |
| Signal stores | `@Injectable({providedIn: 'root'})` classes holding `signal`s and `computed` views; list stores extend `CursorList<T>` (`core/state.ts`) with `load(loader)` and `more()`, and expose `items`, `nextCursor`, `status`, `error` through `state` |
| Generated `Api` | `ng-openapi-gen` output; each operation is a typed function; the `$Response` variant gives headers (needed for `ETag`, `Location`, `Retry-After`) |
| Interceptors | Functional `HttpInterceptorFn`s registered in this order with `provideHttpClient(withFetch(), withInterceptors([problemInterceptor, authInterceptor, retryAfterInterceptor]))`: `problemInterceptor` (maps `HttpErrorResponse` to `ApiProblem`), `authInterceptor` (bearer, one renewal and retry on 401), `retryAfterInterceptor` (GET only, once) |
| `AuthService` | Wraps `OAuthService`: discovery, `initCodeFlow`, step-up scope, single-flight renewal, sign-out, `isAdmin` and `hasScope` signals |
| Shared UI | `shared/`: `feedback.ts` (error banner, offline banner, toast region), `confirm-dialog.ts` and `conflict-dialog.ts` (native `<dialog>`), `field-errors.ts` (error summary and field messages), `icon.ts` (CSS-mask icon component) |

Decisions (ADR style):

| Decision | Alternatives | Consequences |
|----------|--------------|--------------|
| Standalone components, signals, zoneless (CLI default) | NgModules, Zone.js, NgRx | Least boilerplate; state is plain classes with signals; no devtools time travel |
| RxJS only for streams (online events, debounced search, interceptor plumbing) | Observables everywhere | Fewer operators to learn; request-response uses the generated Promise API |
| `ng-openapi-gen` 1.1.0, Promise results, `Api` service plus functions | OpenAPI Generator `typescript-angular`; hand-written services | Reads OpenAPI 3.1 (supported since 1.0, Angular 16+), small output, `$Response` variants expose headers. It never converts `date-time` to `Date` (strings stay strings). The OpenAPI Generator CLI (2.43.0 on npm) needs Java and produces larger code, so it is the documented alternative |
| `angular-oauth2-oidc` 22.0.2 | `keycloak-js` (26.2.5) with `keycloak-angular`; `oidc-client-ts` by hand | Generic OIDC library, versioned per Angular major, works with Authentik too (appendix). `keycloak-js` is Keycloak-only. Its storage is one `OAuthStorage`, so a small split storage is needed (section 7.3) |
| Reactive forms plus native validation | Signal Forms | Stable, widely documented. The design does not use Signal Forms, `resource` or `httpResource` |
| Tokens in memory, silent re-entry through the Keycloak SSO session | `sessionStorage`, `localStorage`, BFF | Smallest XSS exposure for a pure SPA; a reload costs one redirect round trip. A BFF is stronger but needs server code (out of scope) |
| Direct CORS to the backend (no dev proxy); generated code git-ignored and rebuilt | `proxy.conf.json`; committed generated code | Exercises the real CORS and `Expose-Headers` rules; no stale client, but `contract/openapi.yaml` must be in every build context |

### 4.1 Client state model
| State | Where it lives | Notes |
|-------|----------------|-------|
| Server data (lists, entities, `ETag`) | Signal stores, one per area | A store entry for a single resource is `{ value, etag }`; lists keep `items`, `nextCursor`, `status` (`idle`, `loading`, `loadingMore`, `error`) |
| Filters, sort, view mode | URL query string, read with `ActivatedRoute.queryParamMap` | Shareable and back-button friendly; a change resets the cursor |
| Form drafts | Reactive `FormGroup` in the component | Kept when a 412 dialog is open (no redundant re-entry, WCAG 3.3.7) |
| Auth | `AuthService` signals: `user`, `roles`, `scopes`, `isAdmin` | Roles and scopes come from `getMe`, not by decoding the token |
| Connectivity | `online` signal in `core/connectivity.ts` from `online` and `offline` events (`fromEvent`) plus failed requests | Writes are disabled when false; `Versioned<T>` and `ListState<T>` are in section 5 |

### 4.2 Sign-in, boot and renewal
```mermaid
sequenceDiagram
    autonumber
    participant B as Browser (SPA)
    participant K as Keycloak 8180
    participant A as Backend API 8000
    B->>B: boot, no token in memory
    B->>K: GET discovery document
    B->>B: make code_verifier, code_challenge S256, state, nonce (sessionStorage)
    B->>K: redirect to authorize, response_type code, client tasks-web, PKCE
    K->>B: login page, or straight back when the SSO session exists
    K->>B: redirect to /auth/callback with code and state
    B->>K: POST token with code and code_verifier
    K->>B: access token 5 min, refresh token, id token
    B->>B: keep tokens in memory, remove code and state from the URL
    B->>A: GET /v1/me with Authorization Bearer
    A->>B: 200 Me (roles, scopes, teams)
    Note over B,K: at about 75 percent of the lifetime one shared refresh_token request renews the tokens
    B->>K: POST token grant_type refresh_token (single flight)
    K->>B: new tokens, the old refresh token is revoked
```
Reload: memory is empty, so the app checks a non-secret flag `ts.hint` in `localStorage` (value `1`, no token). If set, it redirects with `prompt=none`; Keycloak answers with a code when the SSO session lives (idle 30 minutes) or with `error=login_required`, which clears the flag and shows `/login`.

### 4.3 Optimistic update with conflict
```mermaid
sequenceDiagram
    autonumber
    participant U as User A
    participant S as TaskStore
    participant A as API
    U->>S: change title and priority
    S->>S: keep snapshot, show new values, mark saving
    S->>A: PATCH /v1/tasks/id with If-Match "3"
    alt version is current
        A->>S: 200 Task and ETag "4"
        S->>S: store response and new ETag
    else somebody else saved first
        A->>S: 412 problem+json precondition-failed
        S->>S: restore snapshot, open conflict dialog
        U->>S: choose Apply my changes on top
        S->>A: GET /v1/tasks/id then PATCH with the new ETag
        A->>S: 200 Task and new ETag
    end
```

### 4.4 Status handling
| Status | Where | Behaviour |
|--------|-------|-----------|
| 400, 428 | any | Developer errors (the client builds valid requests and always sends `If-Match`): banner with `detail` and trace id |
| 401 | any | One renewal and one retry; if it fails, clear memory and go to `/login?returnUrl=...` |
| 403, 404 | any, detail screens | 403: "You do not have access" panel, no retry. 404: "Not found" panel (the object does not exist or you may not know it) |
| 409 | forms | Show `detail` next to the form (duplicate name or key, rule violated); `code=last_lead` gets its own text |
| 412 | edits | Conflict dialog (section 4.3) |
| 422 | forms | `errors[].pointer` such as `/title` maps to the form control `title`; summary at the top focused |
| 429 | any | Notice "Too many requests, retrying in N s" from `Retry-After`; GET retried once, writes ask the user |
| 405, 413, 415, 503 | any | Banner with `detail`; no automatic retry of writes, even when a 503 carries `Retry-After` |
| 5xx, network | any | Error banner with "Try again"; offline banner when `navigator.onLine` is false |

## 5. Domain and data model
The data model is the platform's ([entities and ER diagram](../platform/TDD.md#5-domain-and-data-model)); the client has no database. It adds only these types in `src/app`:

**Diagram 6: client types.** Open [diagrams/06-client-types.drawio](diagrams/06-client-types.drawio) (same viewer as above).

How to read it: each box is a TypeScript type with its fields and methods. The four list stores (`TeamsStore`, `ProjectsStore`, `TasksStore`, `AuditStore`) extend `CursorList<T>`, which holds a `ListState<T>` in its `state` signal. `Versioned<T>`, `Creation`, `ApiProblem` and `TaskFilter` stand alone.

| Type | Fields | Where | Purpose |
|------|--------|-------|---------|
| `ApiProblem` | `type`, `title`, `status`, `detail?`, `instance?`, `traceId?`, `code?`, `errors?: {pointer, detail}[]`, `retryAfter?` | `http/problem.ts` | Result of the problem parser (framework-free file, also imported by the smoke scripts) |
| `Versioned<T>` | `value: T`, `etag: string` | `core/state.ts` | Resource plus the exact header value |
| `ListState<T>` | `items`, `nextCursor: string or null`, `status`, `error?` | `core/state.ts` | Shape of every list store; `CursorList<T>` owns it |
| `Creation` | one pending `{json, key}` pair; `send(body, submit)` | `core/state.ts` | Keeps one `Idempotency-Key` per submitted payload until the request succeeds |
| `TaskFilter` | `Omit<ListTasks$Params, 'projectId' \| 'limit' \| 'cursor'>`: `status[]`, `priority[]`, `assigneeId?`, `dueAfter?`, `dueBefore?`, `q?`, `sort?` | `features/tasks/tasks.store.ts` | Mirrors the `listTasks` query parameters and the URL |

`environment.ts` holds the client configuration (`apiBaseUrl`, `issuer`, `clientId`, `scopes`; section 8.3).

Cursors are opaque: the client copies `page.nextCursor` and never builds or parses one. Entity types (`Team`, `Task`, `Comment`, ...) are the generated models; there are no hand-written copies.

## 6. API design (consumption)
All 27 operations are in the [platform API table](../platform/TDD.md#6-api-design). This client uses 26 of them (every operation except `listUsers`, because assignee choices come from `listMembers`). Rules it follows:

| Rule | Client behaviour |
|------|------------------|
| Errors | `application/problem+json`; the client never shows raw JSON or stack traces |
| Pagination | `limit=25`, send `cursor` from the last `page.nextCursor`; stop when it is `null`; a `400 bad-request` for a cursor resets the list |
| Filters | Repeat `status` and `priority` query parameters; dates as `yyyy-MM-dd`; `q` trimmed, 1 to 100 chars |
| Concurrency | Read `ETag` from the response header (exposed by CORS), store it, send it unchanged as `If-Match` on `PATCH`, `complete`, `reassign`, `PATCH team and project` |
| Idempotency | `Idempotency-Key: <crypto.randomUUID()>` on `createTeam`, `createProject`, `createTask`, `createComment`; new key per user action, same key for a retry of that action |
| Rate limits | Read `RateLimit-Remaining`; show a notice when it is 0; honour `Retry-After` |
| Merge patch | `updateTask` sends only changed fields; `null` clears `assigneeId` and `dueDate` |

## 7. Identity and security design

### 7.1 Keycloak client (from the platform realm, not changed here)
| Setting | Value |
|---------|-------|
| Client | `tasks-web`, public, standard flow only, PKCE `S256` required |
| Redirect URIs and web origins (CORS for the token endpoint) | `http://localhost:4200/*` and `http://localhost:5173/*`; this app uses `http://localhost:4200/auth/callback` and post-logout `http://localhost:4200/login` |
| Scopes | default `profile email roles web-origins tasks:read tasks:write tasks-api-audience` (audience `tasks-api`); optional `tasks:admin` (step-up), `offline_access` (not used) |
| Lifetimes | access 5 min, SSO idle 30 min, SSO max 10 h, refresh token rotation on |

The backend's CORS allow-list also contains only the origins 4200 and 5173 (platform TDD section 7). Consequence: a real sign-in only works from `http://localhost:4200` (or 5173 for React). Only one client may own a port at a time.

### 7.2 Roles, scopes, guards
| Check | Source | UI effect |
|-------|--------|-----------|
| `admin` realm role | `getMe().roles` | Shows Teams create and delete, Audit nav item |
| Team `lead` | `getMe().teams[].role` | Shows member, project and reassign controls |
| Scope `tasks:admin` | `getMe().scopes` | If missing and `admin` is present, `/admin/audit` runs the step-up sign-in |

UI checks only hide controls. The API is the authority and answers 403 or 404, which the client always handles.

### 7.3 Token storage rules
| Option | XSS can read it | Survives reload | Multi-tab | Verdict |
|--------|-----------------|-----------------|-----------|---------|
| Memory (a JavaScript variable) | only while the attacker runs inside the page | no (silent re-entry) | each tab signs in alone, one redirect | **Chosen** |
| `sessionStorage` | yes, any script | yes, per tab | no | Documented fallback; the library default |
| `localStorage` | yes, any script, every tab | yes | yes | Rejected for tokens |
| BFF with HttpOnly cookie | no | yes | yes | Best, needs a server (stretch goal) |

`angular-oauth2-oidc` keeps everything in one `OAuthStorage` and needs the `nonce` and `PKCE_verifier` values to survive the redirect to Keycloak (a page navigation destroys memory). The app provides `SplitStorage`: those two keys go to `sessionStorage`, every other key (access, refresh and id tokens, expiry, claims) goes to a `Map`. Acceptance: after sign-in no `sessionStorage` or `localStorage` key contains `token`. Renewal uses the refresh token (no hidden iframes, which break when third-party cookies are blocked). The app never logs tokens or the `Authorization` header, never puts an access or refresh token in a URL (the ID-token hint on logout is the documented exception, section 12.1), and removes `code` and `state` from the address bar after the exchange (the library does this after `tryLoginCodeFlow`; the app then calls `history.replaceState`). RFC 10017 and RFC 9700 describe the trade-offs.

**Diagram 4: sign-in and token storage.** Open [diagrams/04-token-storage.drawio](diagrams/04-token-storage.drawio) (same viewer as above).

How to read it:
- Top row: `authInterceptor` asks `AuthService` for the token (`token()`, `renew()`) and adds it as a `Bearer` header to requests for the backend only. `AuthService` drives `OAuthService` (`initCodeFlow`, refresh), which talks to Keycloak (authorize, token and logout endpoints).
- `OAuthService` reads and writes through `SplitStorage`. Two keys, `nonce` and `PKCE_verifier`, go to `sessionStorage` because they must survive the redirect to Keycloak. Every other key goes to an in-memory `Map` (access, refresh and ID token, expiry, claims) and is lost on reload.
- `AuthService` itself keeps two non-secret keys in `sessionStorage` (`ts.return`: the route to open after sign-in; `ts.adminStep`: set during the step-up sign-in) and one flag in `localStorage` (`ts.hint` = `1`: "a session probably exists, try the silent sign-in"). None of these holds a token.
- Colours: red = holds secrets (memory only), green = browser storage without tokens, blue = code, yellow = identity provider, dashed = outside the SPA.

### 7.4 Web security checklist
| Threat | Control |
|--------|---------|
| XSS | Angular's template escaping; no `innerHTML`, no `bypassSecurityTrust*`; comments rendered as text; strict CSP; no third-party scripts or fonts |
| Token theft | Section 7.3; short lifetime; `connect-src` restricts where scripts may send data |
| Open redirect | `returnUrl` must start with `/` and not `//`; checked before navigation |
| CSRF | Not applicable: bearer header, no cookies on the API origin |
| Clickjacking | `frame-ancestors 'none'` and `X-Frame-Options: DENY` |
| Information leak | Problem `detail` shown, stack traces never; trace id offered for support; `npm audit --omit=dev` and a committed lockfile before release |

Production CSP (nginx, localhost values; replace hosts for a real deployment):
```nginx
add_header Content-Security-Policy "default-src 'self'; script-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data:; font-src 'self'; connect-src 'self' http://localhost:8000 http://localhost:8180; frame-ancestors 'none'; base-uri 'self'; form-action 'self'; object-src 'none'" always;
add_header X-Content-Type-Options "nosniff" always;
add_header Referrer-Policy "no-referrer" always;
add_header X-Frame-Options "DENY" always;
```
`style-src 'unsafe-inline'` is an accepted, documented exception: Angular injects component styles at runtime. Scripts stay strict. Stretch goal: nonce-based styles through `CSP_NONCE`. The React capstone needs no such exception. The sign-in redirect is a navigation, so `connect-src` only needs the token and discovery hosts.

### 7.5 Accessibility (WCAG 2.2 AA key items)
| Criterion | How this app meets it |
|-----------|-----------------------|
| 1.1.1, 1.3.1 Non-text content, structure | Decorative icons `aria-hidden`, icon-only buttons have `aria-label`; landmarks (`header`, `nav`, `main`), headings in order, `<label for>`, table headers with `scope` |
| 1.4.3, 1.4.11, 1.4.10 Contrast, reflow | Text 4.5:1, icons and focus rings 3:1, light and dark scheme; usable at 320 px, filters collapse into a disclosure |
| 2.1.1, 2.1.2 Keyboard | Everything reachable; dialogs trap focus (native `<dialog>`) and `Esc` closes them |
| 2.4.1, 2.4.3, 2.4.7 Bypass, focus order, focus visible | "Skip to content" link first; `:focus-visible` outline 2 px; focus moves to the page `h1` after navigation |
| 2.4.11 Focus not obscured (new in 2.2) | Sticky header uses `scroll-padding-top` |
| 2.5.7, 2.5.8 Dragging, target size (new in 2.2) | Board has no drag, each card has a "Move to" select; buttons and links at least 24 by 24 CSS px |
| 3.3.1, 3.3.3 Errors | Error summary focused on submit, field messages tied with `aria-describedby`, text not colour |
| 3.3.7, 3.3.8 Redundant entry, accessible authentication (new in 2.2) | Drafts are kept across the 412 dialog and failed saves; login is the Keycloak page, no cognitive tests added |
| 4.1.2, 4.1.3 Name, role, value; status messages | Native elements first, ARIA only when needed; one `role="status"` region for toasts, `role="alert"` for the error banner |

## 8. Project structure

### 8.1 Folder tree
```text
capstones/web-angular/
  README.md  TDD.md  GLOSSARY.md  VERSIONS.md
  diagrams/NN-name.drawio                    six draw.io diagrams
  tutorials/phase-N-slug/NN-slug.md          five chapters
  source/phase-N-slug/PACK-README.md
  source/phase-N-slug/NN-slug/{code, exercise/{starter,solution}, verify.json}
  source/phase-5-ship/05-build-run-ship/code/        the finished app
    contract/openapi.yaml                    copy of the platform file, never edited
    ng-openapi-gen.json  angular.json  package.json  tsconfig*.json
    Dockerfile  nginx.conf  .dockerignore  .gitignore
    scripts/                                 write-env.mjs  generated-summary.mjs  node-client.ts  node-spike.ts
                                             smoke.ts  smoke-auth.ts  smoke-errors.ts  check-auth.ts  probe-static.mjs
    smoke-backend/                           copy of the Python backend final phase: app, db, keycloak, Dockerfile, compose files
    public/icons/{ui,arrows,users,cloud-network,time}/*.svg  public/icons/LICENSE-ICONS-CC0.txt
    src/main.ts  src/index.html  src/styles.css
    src/environments/{environment.ts, environment.development.ts}
    src/app/
      app.config.ts  app.routes.ts  app.ts
      api/            generated by ng-openapi-gen (git-ignored, never edited)
      auth/           auth.service.ts  auth.config.ts  split-storage.ts  guards.ts
      http/           auth.interceptor.ts  problem.interceptor.ts  retry-after.interceptor.ts  problem.ts (framework-free)
      core/           state.ts  actions.ts  notice.ts  connectivity.ts  title-focus.ts
      shared/         feedback.ts  confirm-dialog.ts  conflict-dialog.ts  field-errors.ts  icon.ts
      features/{dashboard,teams,team-detail,projects,tasks,task-detail,audit,login,callback,forbidden,not-found}/
                      each screen folder holds <name>.ts and, where it loads data, <name>.store.ts
```
Rules: `features` may import `core`, `shared`, `auth`, `http`, `api`; `shared` imports nothing from `features`; only `http/` and `auth/` touch tokens; components never call `HttpClient`. Naming: files kebab-case, signals without a suffix, stores `*.store.ts`, Promise-returning methods are verbs (`load`, `more`). The project is written file by file in the chapters; no `ng new` is needed and the Angular CLI is never installed globally.

### 8.2 Icons (CC0, copied from `assets/art/icons`)
| Icon files | Use |
|------------|-----|
| `ui/search`, `ui/filter`, `ui/plus`, `ui/x` | search field, filter disclosure, create buttons, close dialogs and banners |
| `ui/check-circle`, `ui/alert-triangle` | complete task and success toast, error banner and 412 dialog |
| `ui/list`, `ui/columns` | list and board view toggle |
| `arrows/log-in`, `arrows/log-out`, `arrows/refresh-cw` | sign in, sign out, "Try again" |
| `users/users`, `cloud-network/cloud-off`, `time/calendar-days` | teams and members, offline banner, due date |

Icons are drawn with a CSS mask (`mask: url(/icons/ui/plus.svg) center / contain no-repeat; background-color: currentColor`) so they follow the text colour and the high-contrast scheme. The `LICENSE-ICONS-CC0.txt` file is copied next to them.

### 8.3 Configuration
| Setting | Where | Default |
|---------|-------|---------|
| `apiBaseUrl` | `src/environments/environment.ts`, or `API_BASE_URL` read by `scripts/write-env.mjs` | `http://localhost:8000` |
| `issuer` | `environment.ts`, or `OIDC_ISSUER` | `http://localhost:8180/realms/tasksteams` |
| `clientId` | `environment.ts`, or `OIDC_CLIENT_ID` | `tasks-web` |
| Smoke: `SMOKE_ALICE_PASSWORD` | process environment of `npm run smoke` | `alice-local-fake` (the fake local password of the seeded user `alice` in the realm file) |

Switching backend: stop one, start another on port 8000; the client needs no change. Only a backend on another host or port needs `API_BASE_URL`; CORS depends on the client origin (4200), which does not change. `environment.ts` is compiled in; changing it needs a rebuild (a restart of `ng serve` picks it up). The file holds no secret because `tasks-web` is a public client.

## 9. Delivery plan (phases)
Everything is in one zip, `packs/web-angular.zip`; unzip it once and open the phase folder.

| Phase | Title | Chapters | Requirement ids | Exit check (smoke) | Pack folder (in the zip) |
|-------|-------|----------|-----------------|--------------------|-------------|
| 1 | Setup and generated client | 01 Create the app, generate the client | W-01 to W-05 | `npm run build` exits 0; dev server 200 on 4200; `npm run smoke` prints `health: ok` and `me: alice (admin)` | `web-angular/phase-1-setup/` |
| 2 | Auth (PKCE) and token handling | 02 Sign in with Keycloak | W-06 to W-12 | build ok; `npm run smoke:auth` gets a 200 login page for the generated authorization URL | `web-angular/phase-2-auth/` |
| 3 | Screens and state | 03 Screens, stores and pagination | W-13 to W-22, W-30 | build ok; `npm run smoke` prints `teams: 2` and walks `listTasks` cursors to the end | `web-angular/phase-3-screens/` |
| 4 | Errors, conflicts, accessibility | 04 Problem details, 412, offline, WCAG | W-23 to W-28, W-33 | build ok; `smoke` prints `412 precondition-failed`, a parsed 422 and `Idempotent-Replayed: true` | `web-angular/phase-4-errors/` |
| 5 | Build, run and ship | 05 Docker, nginx, CSP | W-29, W-31, W-32 | `docker build` ok; container on 8200 answers `curl -I /` with CSP and `/teams` with 200; cleanup leaves nothing | `web-angular/phase-5-ship/` |

Every requirement id above appears in exactly one phase; each pack holds the whole project at that point.

## 10. Acceptance checks
Two kinds of check: commands that print a known result, and manual browser checks. Everything runs against the temporary stack of the README (`docker compose -p angular-manual`, section "Run it" there) or any backend that prints `18 passed, 0 failed` in the platform's `conformance.py`.

| Phase | Command checks (from the `code` folder of the phase) | Expected |
|-------|------------------------------------------------------|----------|
| 1 | `npm ci --no-audit --no-fund`, `npm run build`, `npm start` (leave it running), then in a second terminal `npm run smoke` | build ends with `Application bundle generation complete.`; smoke prints `health: ok` and `me: alice (admin)` |
| 2 | as 1; `npm run smoke:auth` is part of `npm run smoke` from this phase | `authorization: code_challenge_method=S256; login page: 200` |
| 3, 4 | as 1 | the lines listed in the "Exit check" column of section 9 |
| 5 | `docker build -t angular-manual-web .`, `docker run -d --name angular-manual-web -p 127.0.0.1:8200:8080 angular-manual-web`, `curl -I http://localhost:8200/` and `curl -I http://localhost:8200/teams` (Windows PowerShell: `curl.exe`), then `docker rm -f angular-manual-web` and `docker image rm angular-manual-web` | both `curl` calls answer `HTTP/1.1 200 OK` with a `Content-Security-Policy` header; `docker ps -a` and `docker images` show nothing from the check |

Manual checks (a browser is required; no automation is provided): sign-in and callback (W-06, W-07), storage inspection (W-08), six-minute renewal (W-09), step-up and sign-out (W-11, W-12), keyboard, focus and contrast (W-13, W-28), conflict dialog choices (W-24), offline mode in DevTools (W-27), and the 304 on window focus (W-33). Each chapter lists the exact clicks and what to see.

No unit tests, linters or browser automation are part of this capstone. Every call goes through the generated client, so the client is conformant with the platform contract when `smoke` passes against a backend that passes the conformance script. Only the bundled Python backend was used to write the expected outputs; the other three backends are expected to behave the same because they pass the same contract checks.

## 11. Deployment and operations
**Diagram 5: deployment and ports.** Open [diagrams/05-deployment.drawio](diagrams/05-deployment.drawio) (same viewer as above).

How to read it:
- The big box is your computer; every published port is bound to `127.0.0.1`. Inside it, the browser talks to the Angular dev server on 4200 (`npm start`, not in Docker).
- Docker Desktop runs the Compose project `angular-manual` on the network `tasksteams-net`: `api` (host 8000), `keycloak` (host 8180 to container 8080) and `db` (host 5432). The browser calls `api` and signs in at `keycloak`; `api` reads `db` and fetches signing keys from `keycloak`.
- The right-hand box exists only in chapter 05: the `web` container (nginx, host 8200 for the smoke check or 4200 for a real sign-in, container port 8080). Dashed arrow = chapter 05 check only. The dev server and the nginx container must never both own port 4200.

| Item | Value |
|------|-------|
| Dev server | `npm start` (`ng serve --host localhost --port 4200`), not in Docker |
| Production image | Stage 1 `node:26-alpine`: `npm ci`, `node scripts/write-env.mjs` (build args `API_BASE_URL`, `OIDC_ISSUER`, `OIDC_CLIENT_ID`), `npm run build`. Stage 2 `nginxinc/nginx-unprivileged:1.30-alpine`: copy `dist/web-angular/browser` and `nginx.conf`; runs as user 101, listens on 8080 |
| Host port, plain smoke | **8200** (`-p 127.0.0.1:8200:8080`): checks static serving, headers and the SPA fallback only. Sign-in cannot work there because `http://localhost:8200` is not a registered redirect URI or web origin |
| Host port, real sign-in test | Publish on **4200** (`-p 127.0.0.1:4200:8080`) after stopping `ng serve`; the origin then matches the realm and the backend CORS list. Only one process may own 4200 at a time; run one web client (Angular or React) at a time |
| `nginx.conf` | `try_files $uri $uri/ /index.html` fallback, one-year cache for `.js` and `.css`, `no-cache` for `index.html`, the headers of section 7.4, `/healthz` returning 200 |
| Health, logs, ignore | `HEALTHCHECK CMD wget -q -O /dev/null http://127.0.0.1:8080/healthz`; `docker logs angular-manual-web` (the app logs nothing sensitive); `.dockerignore` excludes `node_modules`, `dist`, `.angular`, `.git`, `*.log` |

Port 8200 (Angular nginx) and port 8201 (React nginx) are used only by temporary containers.

## 12. Risks, open questions, decisions
| Risk or question | Impact | Mitigation / decision |
|------------------|--------|-----------------------|
| Angular 22 pins TypeScript 6.0.x while the Web 101 lessons use 7.0.2 | Learners see two TypeScript versions | Web 101 teaches the language; the capstone pins its own compiler in `package.json`; chapter 1 explains this |
| `HttpClient` generated functions run in Node for `smoke` | Standing up `HttpClient` without a browser app may be awkward | Chapter 1 does a spike with `createEnvironmentInjector` and `provideHttpClient(withFetch())` run by `tsx`; see 12.1 item 4 for the fallback |
| `angular-oauth2-oidc` key names `nonce` and `PKCE_verifier` and its refresh behaviour must match the 22.0.2 source | Split storage could break sign-in | Chapter 02 reads the library's `oauth-service.ts` at tag 22.0.2; the acceptance check (no `token` key in browser storage) catches mistakes |
| Refresh rotation with reuse 0 revokes sessions on parallel refresh; `ng-openapi-gen` keeps dates as strings | Random sign-outs; learners expect `Date` | Single-flight guard in `AuthService` (W-09); format with `Intl.DateTimeFormat` |
| Origins 8200 and 8201 are not allowed by realm and CORS | Cannot sign in on the nginx smoke port | Publish on 4200 or 5173 for a full test; no platform change |
| IETF draft headers (Rate-Limit, Idempotency-Key) | Names may change | Headers read in one place (`problem.ts`, interceptors) |

### 12.1 Known deviations and findings
These are decisions already taken; the code follows them.

1. **W-08 and W-11 pull in different directions.** W-08 says no token in URLs; W-11 requires the OIDC `id_token_hint` on logout. `angular-oauth2-oidc` 22.0.2 sends the ID token in the end-session URL. This implementation follows W-11: access and refresh tokens never enter URLs; the ID-token hint only goes to the issuer's discovered end-session endpoint; `Referrer-Policy` is `no-referrer`; no token is printed. A strict "no ID token in any URL" policy needs a separately designed transport (and CSP changes for a cross-origin form).
2. **Archived nginx image.** Docker Hub marks `nginxinc/nginx-unprivileged` as archived and points to `nginx/nginx-unprivileged`. The tag `1.30-alpine` resolves and is kept to match this design. Replace it only after choosing and checking a maintained pin; this is a maintenance issue, not an API defect.
3. **Generator warning about media types.** `ng-openapi-gen` reports that `application/merge-patch+json` and `application/json` are the same `$Json` variant and selects `application/json`. The Python backend accepts that, and the PATCH in the smoke script succeeds. Never edit the contract to silence the warning.
4. **Private Angular export in the Node smoke only.** `scripts/node-client.ts` uses Angular's private `INJECTOR_SCOPE` export to build a root injector in Node. Browser code uses public APIs only. After an Angular upgrade, re-run `npx tsx scripts/node-spike.ts`; if it fails, the fallback is a smoke script that uses the generated models with `fetch`, and W-05 must then be recorded as a deviation.
5. **Contract rules followed (platform TDD 12.1, Decision column).** `If-None-Match` is used on task reads only; `409` with `code=last_lead` is handled on demotion and removal; response header lookup is case-insensitive; idempotent data are compared as JSON; rate-limit headers are ignored on `/health`; `400`, `405`, `413`, `415` and `503` show visible errors.
6. **Scope of the checks.** The seeded client `tasks-smoke` has every scope, so a real "missing scope" rejection is not exercised by `smoke`. The 429 behaviour is checked against a canned response, not a live rate limiter.

## 13. References
- Angular versions (Node, TypeScript, RxJS): https://angular.dev/reference/versions; local setup: https://angular.dev/tools/cli/setup-local; HttpClient setup and interceptors: https://angular.dev/guide/http/setup; zoneless: https://angular.dev/guide/zoneless
- `ng-openapi-gen` (OpenAPI 3.0 and 3.1, Angular 16+): https://github.com/cyclosproject/ng-openapi-gen
- `angular-oauth2-oidc`: https://github.com/manfredsteyer/angular-oauth2-oidc
- OpenAPI Specification 3.1.1: https://spec.openapis.org/oas/v3.1.1.html
- RFC 9457 Problem Details: https://www.rfc-editor.org/info/rfc9457; RFC 9110 (ETag, If-Match, 412, 304): https://www.rfc-editor.org/info/rfc9110; RFC 6585 (428, 429): https://www.rfc-editor.org/info/rfc6585
- RFC 7636 PKCE: https://www.rfc-editor.org/info/rfc7636; RFC 9700 OAuth 2.0 Security BCP: https://www.rfc-editor.org/info/rfc9700; RFC 10017 OAuth 2.0 for Browser-Based Applications: https://www.rfc-editor.org/info/rfc10017; OpenID Connect Core 1.0: https://openid.net/specs/openid-connect-core-1_0.html; Keycloak: https://www.keycloak.org/documentation
- WCAG 2.2: https://www.w3.org/TR/WCAG22/; MDN CSP: https://developer.mozilla.org/en-US/docs/Web/HTTP/Guides/CSP; OWASP Cheat Sheet Series: https://cheatsheetseries.owasp.org/; nginx: https://nginx.org/; Docker Hub `nginxinc/nginx-unprivileged` and `node`
- Platform: [TDD](../platform/TDD.md), [README](../platform/README.md); sibling client: [web-react TDD](../web-react/TDD.md)
