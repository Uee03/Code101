# Practice capstone: Booking and Scheduling for a Studio

| Field | Value |
|-------|-------|
| Id | P02-booking-and-scheduling |
| Level | 201 |
| Sprint length | 4 weeks, 12 hours per week (48 hours in total) |
| Prerequisites | [Databases 101](../../../tutorials/databases/101-zero-to-hero) lessons 05 to 12 (changing data, keys, joins, design, transactions, indexes). [Databases 201](../../../tutorials/databases/201-hero-to-super-hero) lessons [02 constraints](../../../tutorials/databases/201-hero-to-super-hero/phase-1-schema-design/02-constraints-domains-and-types.md) and [03 plain SQL migrations](../../../tutorials/databases/201-hero-to-super-hero/phase-1-schema-design/03-plain-sql-migrations.md). [Docker 101](../../../tutorials/docker/101-zero-to-hero) lessons 05 to 08. The 201 lessons of the language you pick (section 6.2) |
| Stacks | A: C# (.NET 11, ASP.NET Core, EF Core, PostgreSQL). B: Python (FastAPI, SQLAlchemy, PostgreSQL). C: Go (net/http, pgx, PostgreSQL). All versions are pinned in section 6.2 |
| Last updated | 2026-12-08 |

No solution code ships with this capstone. This document is the whole specification: every table, endpoint, rule, number and file is decided here. Your work is to write the code that satisfies it and to prove it with the tests in section 13. A web user interface is not part of the sprint (decision D-12).

## 1. The brief

**Client:** Lumen Physio and Pilates, a fictional studio with 3 locations (Lisbon, Dublin, Vancouver), 9 practitioners, 5 treatment rooms per location and about 400 appointments a week. Bookings are taken by phone and written into a shared calendar. Last month a practitioner was booked in two rooms at once, a client in Vancouver received a reminder at 3 a.m., and after the clocks changed in March every Dublin appointment was shown an hour off.

**Your job:** build the booking back end (an HTTP JSON API, a background worker, a PostgreSQL schema and a Keycloak realm). Clients pick a service, a practitioner and a free slot. The system guarantees that a practitioner, a room or a client is never booked twice at the same time, shows each location's time correctly everywhere, sends reminders at the right local hour, and gives staff a day and week calendar.

**At the end you can demo** (section 13.3): a client holds, confirms, reschedules and cancels a booking; 200 simultaneous requests for the last slot produce exactly one winner; a Dublin appointment is read back correctly across the March clock change; reminders are written at the right moment by two workers without duplicates; the front desk reads the week calendar of a location in local time. The load data (section 8.6) adds 60,000 bookings, from 730 days in the past to no later than 606 days ahead, so the performance numbers mean something.

## 2. Goals and non-goals

**Learning goals**
- Enforce "no overlapping bookings" in the database with range types and exclusion constraints, not only in code.
- Store instants in UTC, keep the location's IANA time zone, convert at the edges, and survive daylight saving changes.
- Compute available slots from weekly rules, exceptions and existing bookings.
- Use transactions and short-lived holds so concurrent users cannot corrupt a schedule.
- Run reliable background work: reminders written once, even with two workers.
- Apply role-based and object-level authorization to personal data.

**Non-goals:** payments and invoices; real e-mail or SMS (reminders are files); a mobile app; a web user interface; marketplace features; multi-currency (every price is EUR); languages other than English.

## 3. Decisions and glossary

### 3.1 Decisions

| Id | Decision | Choice | Why |
|----|----------|--------|-----|
| D-01 | Where overlap is prevented | Three exclusion constraints (practitioner, room, client) on `booking`, active statuses `held` and `confirmed` only | Only the database serialises concurrent writers; a check-then-insert in code races |
| D-02 | Slot generation | Computed on the fly per request from rules, exceptions and bookings; no slot table | Rules change often; the data is small (at most 31 days x 9 practitioners per request) |
| D-03 | Hold expiry | A `held` row with `hold_expires_at` (10 minutes). The worker expires stale holds every 30 s, and every booking transaction first expires stale holds that overlap its range | The constraint cannot call `now()`, so an unexpired-looking stale row must be cleaned in the same transaction |
| D-04 | Time zones | Weekly hours and exceptions are wall-clock times in the location's IANA zone; bookings and reminders are UTC instants; conversion happens only at the API edge and inside `time_zones` | One conversion point is testable |
| D-05 | Reminder delivery | The worker claims one due row with `FOR UPDATE SKIP LOCKED`, creates the sink file `<reminder id>.json` with exclusive create, then marks the row `sent`, all in one transaction. A crash between file and commit retries and finds the file (treated as delivered) | Idempotent delivery gives exactly-once effect with at-least-once attempts |
| D-06 | Ids | Reference data: `bigint` identity (small, stable, seeded in a documented order). `booking`, `client`, `reminder`: `uuid` v4 (not guessable) | Object-level security and readable URLs for reference data |
| D-07 | Reschedule | One `UPDATE` of the same booking row | Atomic by construction; a failed update changes nothing |
| D-08 | Room choice | The practitioner's `default_room_id`; staff may pass `room_id` | Deterministic; no room search algorithm |
| D-09 | Denials | Role not allowed for the route: 403 `forbidden`. Role allowed but row not visible to the caller: 404 `not-found` | Does not reveal that another client's booking exists |
| D-10 | Idempotency | No `Idempotency-Key` header. `confirm` and `cancel` are idempotent by id; a repeated `POST /bookings` by the same client for the same slot fails with 409 (`client-overlap` or `slot-taken`: PostgreSQL does not define which of the violated constraints it reports first, so tests must not depend on it) | Fewer moving parts; the constraints already protect |
| D-11 | Schema delivery | Plain SQL files run by the Postgres image on first start; the app connects as `lumen_app` without DDL rights | Same pattern as the platform capstone; no migration tool to learn |
| D-12 | User interface | None graded. Clients are scripts and tests. Keycloak registration is off; users are seeded | Fits 48 hours |
| D-13 | Quiet hours | Only the 24-hour reminder is moved; the 2-hour reminder is always sent at start minus 2 hours. Quiet hours are evaluated in the location's zone | A client who books a 06:00 appointment still needs the 2-hour reminder |
| D-14 | DST rules | A local time that does not exist (spring-forward gap) is skipped; a local time that occurs twice (fall-back) resolves to its first occurrence, so the repeated hour is not offered twice | Deterministic and testable |
| D-15 | Rate limiting | In-memory sliding window per `sub` and per group, single API instance | One instance by design; no shared store |
| D-16 | Problem types | `urn:lumen:problem:<slug>` | A URN is a valid URI and needs no web server |
| D-17 | Booking guards | Slot starts on a 15-minute local grid; at least 60 minutes from now for everyone; at most 3 active holds per client | Removes arbitrary starts and slot hoarding |
| D-18 | Money | Integer cents, currency fixed to `EUR` | No rounding questions in a scheduling sprint |
| D-19 | Several roles in one token | Effective role order: `admin`, `frontdesk`, `practitioner`, `client` (first match wins) | One rule for every check |
| D-20 | Practitioner and time off | A practitioner cannot cancel bookings. Creating time off returns the ids of conflicting bookings; the front desk moves them | Keeps the cancel rule to three roles |

### 3.2 Glossary

| Term | Meaning |
|------|---------|
| Instant | One point on the UTC timeline, for example `2027-03-29T08:00:00Z` |
| Wall-clock time | A local date and time without an offset, for example 09:00 on Mondays in Dublin |
| IANA zone | A name such as `Europe/Dublin` from the IANA time zone database; it carries all daylight saving rules |
| DST | Daylight saving time: the local offset changes twice a year |
| Gap | The local times skipped when clocks go forward (Dublin 2027-03-28 01:00 to 01:59) |
| Repeated hour | The local times that occur twice when clocks go back (Dublin 2027-10-31 01:00 to 01:59) |
| Slot | A bookable start time for one practitioner and one service |
| Buffer | Minutes after a service that block the practitioner and the room (cleaning, notes) but not the client |
| Blocked range | `[start_at, blocked_until)`: service plus buffer. Half-open: includes the start, excludes the end |
| Active booking | A booking with status `held` or `confirmed` |
| Hold | A `held` booking that reserves a slot for 10 minutes until the client confirms |
| Exclusion constraint | A PostgreSQL constraint that rejects a row when an operator (here range overlap `&&`) is true against another row |
| Walk-in client | A `client` row without a Keycloak account, created by the front desk |
| Sink | The folder `./sink` where the worker writes one JSON file per reminder instead of sending e-mail |
| BOLA | Broken object level authorization: reading or changing another user's object by its id |
| OIDC, PKCE, JWKS | OpenID Connect login protocol; the code-exchange protection for public clients; the public key set a token is verified against |
| Problem details | The error body format of RFC 9457 (`application/problem+json`) |
| p95 | The value below which 95 % of the measured durations fall (nearest rank, section 13.5) |
| MoSCoW | Priority labels: Must (required to pass), Should (worth marks, but the sprint can pass without it) |

## 4. Users and stories

| Persona | Keycloak realm role | Needs |
|---------|---------------------|-------|
| Sofia Almeida, client | `client` | Finds free slots, holds, confirms, reschedules, cancels, gets reminders |
| Daniel Murphy, practitioner | `practitioner` | Sees only his own calendar, blocks time off, adds a note to an appointment |
| Aoife Kelly, front desk (Dublin) | `frontdesk` | Books for walk-in and phone clients, sees all calendars of her location |
| Rui Ferreira, owner | `admin` | Manages locations, rooms, services, practitioners and working hours |

| Id | Story |
|----|-------|
| S-01 | As Sofia, I want free slots for a 45-minute service listed with the studio's local time and my own time zone on request, so that I can pick one without maths |
| S-02 | As Sofia, I want my slot held for 10 minutes while I confirm, so that nobody takes it while I decide |
| S-03 | As Sofia, I want to reschedule or cancel, and a cancellation up to 24 hours before the start is not marked late, so that I know the rule |
| S-04 | As Daniel, I want to block Friday afternoon as time off and be told which bookings it hits, so that the front desk can move them |
| S-05 | As Aoife, I want to book a phone client and be told instantly if the practitioner or room is taken, so that I never double-book |
| S-06 | As Aoife, I want a day and a week view per practitioner, room or location in local time, so that I see the gaps |
| S-07 | As Rui, I want weekly hours with exceptions (holiday, extra Saturday), so that availability stays accurate |
| S-08 | As Sofia, I want a reminder 24 hours and 2 hours before, and the 24-hour one never between 22:00 and 07:00 local, so that I am not woken |
| S-09 | As Rui, I want to create locations, rooms, services and practitioners, so that the studio can grow |
| S-10 | As Daniel, I want a private note on my appointment that only I and the owner can read, so that clinical remarks stay private |

## 5. Requirements

Priority uses MoSCoW. "AT" ids are acceptance tests in section 13.1 (Given/When/Then with real data).

| Id | Requirement | Priority | Acceptance tests |
|----|-------------|----------|------------------|
| R-01 | Reference data: locations (name, IANA zone, address), rooms (one location each), services (duration, buffer, price), practitioners (location, default room, offered services). Admin creates; every signed-in user reads | Must | AT-01, AT-02, AT-03 |
| R-02 | Weekly working hours per practitioner (one window per ISO weekday, wall-clock) and dated exceptions (`time_off` whole day or part of a day, `extra_hours`) | Must | AT-04, AT-05, AT-06 |
| R-03 | Slot search (A-18, section 9.1): grid starts inside the day windows, at least 60 minutes from now, with no active booking of the practitioner or the default room overlapping the blocked range; range at most 31 days; paged | Must | AT-07, AT-08, AT-09, AT-10 |
| R-04 | A practitioner has no two overlapping active bookings; enforced by exclusion constraint `booking_practitioner_no_overlap` | Must | AT-11 |
| R-05 | A room has no two overlapping active bookings; constraint `booking_room_no_overlap` | Must | AT-12 |
| R-06 | A client has no two overlapping active bookings (service time only, buffer excluded); constraint `booking_client_no_overlap` | Should | AT-13, AT-14 |
| R-07 | Cancelled and expired bookings free the slot | Must | AT-15 |
| R-08 | Booking lifecycle `held`, `confirmed`, `cancelled`, `completed`, `no_show`, `expired` (section 9.2); a hold lasts 10 minutes; an expired hold frees the slot even before the worker marks it | Must | AT-16, AT-17, AT-18, AT-19, AT-20 |
| R-09 | Reschedule is atomic: the new slot is taken and the old one released by one update, or nothing changes | Must | AT-21, AT-22, AT-23 |
| R-10 | Cancellation policy: cancelling a confirmed booking less than 24 hours before the start sets `late = true` | Should | AT-24, AT-25 |
| R-11 | Booking guards: 15-minute grid, start at least 60 minutes ahead, inside working hours, service offered by the practitioner, at most 3 active holds per client, verified e-mail for client role | Must | AT-26, AT-27, AT-28, AT-29, AT-30 |
| R-12 | Time handling: instants stored as `timestamptz`; the API sends ISO 8601 UTC with `Z` plus `start_local` with offset and `local_time_zone`; requests need an offset; optional `tz` parameter | Must | AT-31, AT-32 |
| R-13 | DST correctness proven by unit tests: spring-forward gap, fall-back repeated hour, a weekly rule across the change, a half-hour zone | Must | AT-33 |
| R-14 | Reminders: 24 h and 2 h before each confirmed booking, each written once, with two workers running | Must | AT-34, AT-35, AT-36, AT-37 |
| R-15 | Quiet hours: a 24-hour reminder due between 22:00 and 06:59 local is moved to the next 07:00 local | Should | AT-38 |
| R-16 | Staff calendar: day and week, by practitioner, room or location, in local time | Must | AT-39 |
| R-17 | Authentication: tokens validated for signature, issuer, audience, expiry and role | Must | AT-40 |
| R-18 | Authorization: role matrix (section 11.1) and object-level scoping with 403 for the role and 404 for the row | Must | AT-41, AT-42 |
| R-19 | Practitioner notes are visible only to the practitioner of the booking and to admin | Must | AT-43 |
| R-20 | Rate limits: `GET /slots` 20 and `POST /bookings` 10 per 10 seconds per user | Should | AT-44 |
| R-21 | Errors are RFC 9457 problem details with the stable `type` list of section 10.3 | Must | AT-45 |
| R-22 | Walk-in clients: the front desk creates and searches clients and books for them | Must | AT-46 |
| R-23 | Time off reports the conflicting bookings | Should | AT-47 |
| R-24 | Every status change writes a `booking_event` row; the application role cannot update or delete events | Must | AT-48 |
| R-25 | One command starts the stack, one removes it, and cleanup leaves nothing of this project | Must | AT-49 |
| R-26 | CORS allows only the configured origins; every response carries the headers of 10.1 | Must | AT-50 |

**Non-functional requirements** (how to measure: section 13.5)

| Id | Requirement | Pass threshold |
|----|-------------|----------------|
| N-01 | Slot search speed on the seed (60,000 bookings) | p95 below 300 ms for a 7-day, one-practitioner search |
| N-02 | Booking write speed on the seed | p95 below 150 ms for `POST /bookings` and for `confirm` |
| N-03 | Concurrency | 200 simultaneous `POST /bookings` for one slot: exactly 1 response 201, 199 responses 409 `slot-taken`, 0 responses 5xx |
| N-04 | Reminder timeliness | Every reminder is written 0 to 60 seconds after its `due_at` |
| N-05 | Tests | At least 20 automated tests, including every test marked "auto" in section 13.1 |
| N-06 | No secrets in git | Only `.env.example` is committed; `.env` is ignored |
| N-07 | Privacy in logs | After the full test run the logs of `api` and `worker` contain no note text, no e-mail address, no token |

## 6. Setup

Follow this section top to bottom once. Every command names its folder and shell. "Project folder" means the folder you create in step 6.1 (its name is `lumen-booking`).

### 6.1 Tools and accounts

No account or key is needed. Install the tools of the table row "all stacks" and the row of the stack you chose in 6.2.

| Tool | Version | Why | Windows (PowerShell) | macOS (Terminal) | Linux (Debian or Ubuntu) | Check and expected output | Download |
|------|---------|-----|----------------------|------------------|--------------------------|---------------------------|----------|
| Docker Desktop (Windows, macOS) or Docker Engine with Compose plugin (Linux) | Engine 29.9.3, Compose 5.7.0 (newer 29.x and 5.x work) | Runs PostgreSQL, Keycloak, the API and the worker | `winget install -e --id Docker.DockerDesktop`, then start Docker Desktop and wait until it says it is running (if it asks for WSL 2: administrator PowerShell, `wsl --install`, restart) | `brew install --cask docker`, then open Docker | Follow https://docs.docker.com/engine/install/ubuntu/ (Ubuntu) or https://docs.docker.com/engine/install/debian/ (Debian), including the Compose plugin | `docker --version` prints `Docker version 29.9.3, build ...`; `docker compose version` prints `Docker Compose version v5.7.0`; `docker info --format "{{.ServerVersion}}"` prints `29.9.3` (an error here means the daemon is not running) | https://docs.docker.com/engine/install/ |
| Git | 2.x | Version control for your repository | `winget install -e --id Git.Git`, then open a new terminal | `brew install git` | `sudo apt install git` | `git --version` prints `git version 2.` followed by digits | https://git-scm.com/downloads |
| curl | 8.x | Token and smoke requests | Included: use `curl.exe` (not the `curl` alias) | Included | `sudo apt install curl` | `curl --version` first line starts with `curl 8` | https://curl.se/download.html |

Optional editor setup (once): in VS Code install the extension `hediet.vscode-drawio` to open the `.drawio` diagrams of this folder.

### 6.2 Stack choice and pinned versions

Pick exactly one stack. The table is complete: nothing else needs installing on your computer; everything else is downloaded by the package manager of the stack or runs in Docker.

| | A: C# | B: Python | C: Go |
|---|-------|-----------|-------|
| Language and runtime on your computer | .NET SDK 11.0.100 | Python 3.14 (container uses 3.14.10) | Go 1.27.4 (a newer Go works; an older Go downloads 1.27.4 automatically) |
| Install, Windows | `winget install -e --id Microsoft.DotNet.SDK.11` | `winget install -e --id Python.Python.3.14` | `winget install -e --id GoLang.Go` |
| Install, macOS | the installer from https://dotnet.microsoft.com/en-us/download/dotnet/11.0 (SDK 11.0.100 or a later 11.0.1xx) | `brew install python@3.14` | `brew install go` |
| Install, Linux | https://learn.microsoft.com/dotnet/core/install/linux | `sudo apt install python3 python3-venv` (3.14 from https://www.python.org/downloads/ if your release ships an older one) | https://go.dev/dl/ |
| Check | `dotnet --version` prints `11.0.100` or a later `11.0.1xx` | `python --version` prints `Python 3.14.` followed by digits (macOS and Linux: `python3`) | `go version` prints `go version go1.27.4` (or newer) |
| Web framework | ASP.NET Core 11 minimal APIs (`app.MapGet`, `app.MapPost`) in `Microsoft.NET.Sdk.Web` | FastAPI 0.165.0, uvicorn 0.54.0, pydantic 2.14.4 | `net/http` with the Go 1.22 pattern router |
| Database access | EF Core 11.0.0 with `Npgsql.EntityFrameworkCore.PostgreSQL` 11.0.0; raw SQL (`Database.SqlQuery`, `ExecuteSql`), no migrations, no scaffolding | SQLAlchemy 2.1.9 Core (`text()` statements) with `psycopg[binary]` 3.3.9 | `github.com/jackc/pgx/v5` v5.13.0 |
| Token validation | `Microsoft.AspNetCore.Authentication.JwtBearer` 11.0.0 | `PyJWT[crypto]` 2.15.1 (`PyJWKClient`) | `github.com/golang-jwt/jwt/v5` v5.3.1 plus a JWKS fetch you write (see the lesson link in 16) |
| Time zone data | .NET `TimeZoneInfo` with IANA ids (do not set `InvariantGlobalization` in the project file) | `zoneinfo` plus package `tzdata` 2026.6 | `time.LoadLocation`; add `import _ "time/tzdata"` in `main.go` |
| Test tools | xUnit v3 (`xunit.v3.mtp-v2` 4.0.3), `Microsoft.AspNetCore.Mvc.Testing` 11.0.0 | pytest 8.3.5, httpx 0.28.1 | the `testing` package |
| Container base images | build `mcr.microsoft.com/dotnet/sdk:11.0.100-alpine3.24`, run `mcr.microsoft.com/dotnet/aspnet:11.0.0-alpine3.24` | `python:3.14.10-slim-trixie` | build `golang:1.27.4-alpine3.24`, run `gcr.io/distroless/static-debian13:nonroot` |

### 6.3 Project folder, repository and ignore files

1. Create the folder and the repository. Windows (PowerShell), macOS and Linux (bash) differ only in the path separator; use the form of your shell.

   Windows (PowerShell), in the folder where you keep projects:
   ```powershell
   mkdir lumen-booking
   cd lumen-booking
   git init
   mkdir api, db, keycloak, sink, scripts, docs
   ```
   macOS and Linux (bash):
   ```bash
   mkdir lumen-booking && cd lumen-booking
   git init
   mkdir api db keycloak sink scripts docs
   ```
   You see `Initialized empty Git repository`. On macOS and Linux also run `chmod 777 sink` (the worker runs as a non-root user in the container and must be able to write to the bind-mounted folder; Docker Desktop on Windows needs nothing).
2. Create the empty file `sink/.gitkeep` (any editor, empty content).
3. Create `.gitignore` in the project folder with exactly this content:

   ```text
   .env
   sink/*
   !sink/.gitkeep
   bin/
   obj/
   __pycache__/
   .venv/
   .pytest_cache/
   *.log
   ```
4. Create the other files as you reach them: the Keycloak realm in 6.7, the schema and seed files in section 8, the Dockerfile in 7.3.

### 6.4 Environment file

Create `.env.example` in the project folder with exactly this content, then create your private copy: Windows `Copy-Item .env.example .env`; macOS and Linux `cp .env.example .env`. Commit `.env.example`, never `.env` (N-06). All passwords are disposable local values; do not reuse them anywhere else.

```text
# Disposable local practice values. Never reuse them for a real system.
POSTGRES_DB=lumen
POSTGRES_USER=lumen_admin
POSTGRES_PASSWORD=lumen_admin_local_only
POSTGRES_PORT=5442
APP_DB_USER=lumen_app
APP_DB_PASSWORD=lumen_app_local_only
KEYCLOAK_ADMIN=kcadmin
KEYCLOAK_ADMIN_PASSWORD=kcadmin_local_only
KEYCLOAK_PORT=8180
API_PORT=8120
OIDC_ISSUER=http://localhost:8180/realms/lumen
OIDC_JWKS_URL=http://keycloak:8080/realms/lumen/protocol/openid-connect/certs
OIDC_METADATA_URL=http://keycloak:8080/realms/lumen/.well-known/openid-configuration
OIDC_AUDIENCE=lumen-api
CORS_ALLOWED_ORIGINS=http://localhost:4200,http://localhost:5173
RATE_LIMIT_SEARCH_PER_10S=20
RATE_LIMIT_HOLD_PER_10S=10
LOG_LEVEL=info
LUMEN_NETWORK=lumen-net
```

| Variable | Used by | Meaning | Change it |
|----------|---------|---------|-----------|
| `POSTGRES_DB`, `POSTGRES_USER`, `POSTGRES_PASSWORD` | db | Database name and the owner account that runs `schema.sql` | No |
| `POSTGRES_PORT` | Compose | Host port for PostgreSQL (container port stays 5432) | Only on a port conflict |
| `APP_DB_USER`, `APP_DB_PASSWORD` | api, worker | The account the application uses (DML only). `db/schema.sql` creates it with the same password: the two must match | No |
| `KEYCLOAK_ADMIN`, `KEYCLOAK_ADMIN_PASSWORD` | keycloak | Bootstrap admin of the Keycloak console at `http://localhost:8180` | No |
| `KEYCLOAK_PORT` | Compose | Host port for Keycloak (container port 8080). If you change it, change the host part of `OIDC_ISSUER` too | Only on a port conflict |
| `API_PORT` | Compose | Host port for the API (container port 8120) | Only on a port conflict |
| `OIDC_ISSUER` | api | Expected `iss` claim. It uses `localhost`, the name your scripts use to reach Keycloak, because `KC_HOSTNAME` makes Keycloak put exactly this value in every token | No |
| `OIDC_JWKS_URL` | api (stacks B, C) | Where the API fetches signing keys, using the container network name `keycloak` | No |
| `OIDC_METADATA_URL` | api (stack A) | Discovery document used by `JwtBearer` | No |
| `OIDC_AUDIENCE` | api | Required `aud` value; the realm adds it to tokens | No |
| `CORS_ALLOWED_ORIGINS` | api | Comma-separated browser origins allowed to call the API | No |
| `RATE_LIMIT_SEARCH_PER_10S`, `RATE_LIMIT_HOLD_PER_10S` | api | Limits of R-20. Tests that create many bookings set `RATE_LIMIT_HOLD_PER_10S=1000` temporarily | Only for those tests |
| `LOG_LEVEL` | api, worker | `debug`, `info`, `warn` or `error` | No |
| `LUMEN_NETWORK` | Compose | Docker network name | No |

Settings that the application reads from the environment (Compose passes them; for a run on your computer set them in your shell, see 6.8):

| Setting | Container value | Meaning |
|---------|-----------------|---------|
| `APP_MODE` | `api` or `worker` | Which role the process plays |
| `HTTP_PORT` | `8120` | Listen port in `api` mode (all interfaces inside the container) |
| `DB_HOST`, `DB_PORT`, `DB_NAME`, `DB_USER`, `DB_PASSWORD` | `db`, `5432`, `lumen`, `lumen_app`, from `.env` | Database connection |
| `OIDC_ISSUER`, `OIDC_JWKS_URL`, `OIDC_METADATA_URL`, `OIDC_AUDIENCE` | from `.env` | Token validation |
| `CORS_ALLOWED_ORIGINS`, `RATE_LIMIT_SEARCH_PER_10S`, `RATE_LIMIT_HOLD_PER_10S`, `LOG_LEVEL` | from `.env` | As above |
| `SINK_DIR` | `/sink` | Folder where the worker writes reminder files |

### 6.5 Local ports

| Host port | Service | Bound to | Container port | Variable |
|-----------|---------|----------|----------------|----------|
| 5442 | PostgreSQL `db` | 127.0.0.1 | 5432 | `POSTGRES_PORT` |
| 8180 | Keycloak `keycloak` | 127.0.0.1 | 8080 | `KEYCLOAK_PORT` |
| 8120 | `api` | 127.0.0.1 | 8120 | `API_PORT` |

Port 5432 is deliberately not used so this project can run next to a local PostgreSQL. Port 8180 is also used by the platform and backend capstones, and port 5442 by practice capstone P07: stop those first (`docker compose down` in their folder). To find what holds a port: Windows `Get-NetTCPConnection -LocalPort 8180 -State Listen | Select-Object OwningProcess` then `Get-Process -Id <that number>`; macOS and Linux `lsof -i :8180` (Linux alternative `ss -ltnp | grep 8180`). Free the port by stopping that program, or change the variable in `.env`.

### 6.6 Docker Compose file

Create `docker-compose.yml` in the project folder with exactly this content. The `api` and `worker` services use the same image; `APP_MODE` selects the role.

```yaml
name: lumen

x-app-env: &app-env
  HTTP_PORT: "8120"
  DB_HOST: db
  DB_PORT: "5432"
  DB_NAME: ${POSTGRES_DB}
  DB_USER: ${APP_DB_USER}
  DB_PASSWORD: ${APP_DB_PASSWORD}
  OIDC_ISSUER: ${OIDC_ISSUER}
  OIDC_JWKS_URL: ${OIDC_JWKS_URL}
  OIDC_METADATA_URL: ${OIDC_METADATA_URL}
  OIDC_AUDIENCE: ${OIDC_AUDIENCE}
  CORS_ALLOWED_ORIGINS: ${CORS_ALLOWED_ORIGINS}
  RATE_LIMIT_SEARCH_PER_10S: ${RATE_LIMIT_SEARCH_PER_10S:-20}
  RATE_LIMIT_HOLD_PER_10S: ${RATE_LIMIT_HOLD_PER_10S:-10}
  SINK_DIR: /sink
  LOG_LEVEL: ${LOG_LEVEL:-info}

services:
  db:
    image: postgres:17-alpine
    environment:
      POSTGRES_DB: ${POSTGRES_DB}
      POSTGRES_USER: ${POSTGRES_USER}
      POSTGRES_PASSWORD: ${POSTGRES_PASSWORD}
    ports:
      - "127.0.0.1:${POSTGRES_PORT:-5442}:5432"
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
      - lumen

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
      - ./keycloak/realm-lumen.json:/opt/keycloak/data/import/realm-lumen.json:ro
    healthcheck:
      test: ["CMD", "bash", "-c", "exec 3<>/dev/tcp/127.0.0.1/9000 && printf 'GET /health/ready HTTP/1.1\\r\\nHost: localhost\\r\\nConnection: close\\r\\n\\r\\n' >&3 && grep -q UP <&3"]
      interval: 5s
      timeout: 5s
      retries: 60
      start_period: 30s
    networks:
      - lumen

  api:
    build: ./api
    image: lumen-api:local
    environment:
      <<: *app-env
      APP_MODE: api
    depends_on:
      db:
        condition: service_healthy
      keycloak:
        condition: service_healthy
    ports:
      - "127.0.0.1:${API_PORT:-8120}:8120"
    networks:
      - lumen

  worker:
    build: ./api
    image: lumen-api:local
    environment:
      <<: *app-env
      APP_MODE: worker
    depends_on:
      db:
        condition: service_healthy
    volumes:
      - ./sink:/sink
    networks:
      - lumen

networks:
  lumen:
    name: ${LUMEN_NETWORK:-lumen-net}

volumes:
  pg_data:
```

| Block | What it does |
|-------|--------------|
| `name: lumen` | Fixes the Compose project name, so volumes and containers start with `lumen` and cleanup can find them |
| `x-app-env` | One shared list of settings merged into `api` and `worker` with `<<: *app-env` |
| `db` | PostgreSQL 17. Files in `/docker-entrypoint-initdb.d` run once, in file-name order, only when the data volume is empty. `./db:/scripts` lets you run `seed_load.sql` later |
| `keycloak` | Keycloak 26.8.2 in development mode; `--import-realm` imports `/opt/keycloak/data/import/realm-lumen.json` when the realm does not exist yet. `KC_HOSTNAME` fixes the issuer; `KC_HOSTNAME_BACKCHANNEL_DYNAMIC` lets the API fetch keys through `http://keycloak:8080` while tokens still say `http://localhost:8180` |
| `api`, `worker` | Built from `./api` (one Dockerfile, section 7.3). Only `worker` mounts `./sink`. Neither has a Compose health check; the smoke test polls `/health` |
| ports | Every published port is bound to `127.0.0.1`, so nothing is reachable from other computers |

Because the schema files run only on an empty volume, every change to `db/schema.sql` or `db/seed.sql` needs `docker compose down -v` and a new `up`.

### 6.7 Keycloak realm file

Create `keycloak/realm-lumen.json` in three pieces. Realm facts: name `lumen`; roles `client`, `practitioner`, `frontdesk`, `admin`; public web client `lumen-web` (authorization code with PKCE, for the optional stretch user interface); resource-server client `lumen-api` (only the audience); script client `lumen-smoke` (password grant, used only by scripts and tests; never use this grant in an application); 8 users with fixed ids so the database seed can refer to them; access token life 300 seconds; self-registration off.

**Piece 1.** Start the file with exactly this text:

```json
{
  "realm": "lumen",
  "displayName": "Lumen Physio and Pilates",
  "enabled": true,
  "sslRequired": "external",
  "registrationAllowed": false,
  "resetPasswordAllowed": false,
  "editUsernameAllowed": false,
  "loginWithEmailAllowed": true,
  "duplicateEmailsAllowed": false,
  "verifyEmail": false,
  "bruteForceProtected": true,
  "permanentLockout": false,
  "failureFactor": 5,
  "waitIncrementSeconds": 60,
  "maxFailureWaitSeconds": 900,
  "minimumQuickLoginWaitSeconds": 60,
  "maxDeltaTimeSeconds": 43200,
  "accessTokenLifespan": 300,
  "accessCodeLifespan": 60,
  "ssoSessionIdleTimeout": 1800,
  "ssoSessionMaxLifespan": 36000,
  "revokeRefreshToken": true,
  "refreshTokenMaxReuse": 0,
  "defaultSignatureAlgorithm": "RS256",
  "eventsEnabled": true,
  "eventsListeners": ["jboss-logging"],
  "roles": {
    "realm": [
      { "name": "client", "description": "Books own appointments" },
      { "name": "practitioner", "description": "Sees own calendar, blocks time off, writes notes" },
      { "name": "frontdesk", "description": "Books for walk-in clients at one location" },
      { "name": "admin", "description": "Manages reference data and sees everything" }
    ]
  },
  "clientScopes": [
```

**Piece 2 (copy, do not retype).** Open `capstones/platform/source/phase-3-identity/03-keycloak-identity/code/keycloak/realm-tasksteams.json` in this repository. Inside its `"clientScopes"` array, select the first five objects, the ones whose `"name"` is `basic`, `profile`, `email`, `roles` and `web-origins` (each starts with `{` indented four spaces and ends with `},`; at the time of writing that is lines 34 to 178). Paste them directly after the last line of piece 1. Do not copy `offline_access`, `tasks:read`, `tasks:write`, `tasks:admin` or `tasks-api-audience`. These five scopes are the ones the platform capstone verified: `basic` adds `sub`, `email` adds `email` and `email_verified`, `roles` adds `realm_access.roles`.

**Piece 3.** Continue the file directly after the pasted text (the pasted text ends with `},`) with exactly this:

```json
    {
      "name": "lumen-api-audience",
      "description": "Adds lumen-api to the aud claim of access tokens",
      "protocol": "openid-connect",
      "attributes": { "include.in.token.scope": "false", "display.on.consent.screen": "false" },
      "protocolMappers": [
        {
          "name": "lumen-api-audience",
          "protocol": "openid-connect",
          "protocolMapper": "oidc-audience-mapper",
          "consentRequired": false,
          "config": {
            "included.client.audience": "lumen-api",
            "id.token.claim": "false",
            "access.token.claim": "true",
            "introspection.token.claim": "true"
          }
        }
      ]
    }
  ],
  "clients": [
    {
      "clientId": "lumen-web",
      "name": "Lumen web client (stretch goal 1)",
      "enabled": true,
      "protocol": "openid-connect",
      "publicClient": true,
      "standardFlowEnabled": true,
      "implicitFlowEnabled": false,
      "directAccessGrantsEnabled": false,
      "serviceAccountsEnabled": false,
      "fullScopeAllowed": true,
      "redirectUris": ["http://localhost:4200/*", "http://localhost:5173/*"],
      "webOrigins": ["http://localhost:4200", "http://localhost:5173"],
      "attributes": {
        "pkce.code.challenge.method": "S256",
        "post.logout.redirect.uris": "http://localhost:4200/*##http://localhost:5173/*"
      },
      "defaultClientScopes": ["basic", "profile", "email", "roles", "web-origins", "lumen-api-audience"],
      "optionalClientScopes": []
    },
    {
      "clientId": "lumen-api",
      "name": "Lumen API (resource server)",
      "description": "Only the audience of access tokens. The API validates tokens and never logs in with this client.",
      "enabled": true,
      "protocol": "openid-connect",
      "publicClient": false,
      "standardFlowEnabled": false,
      "implicitFlowEnabled": false,
      "directAccessGrantsEnabled": false,
      "serviceAccountsEnabled": false,
      "fullScopeAllowed": false,
      "defaultClientScopes": [],
      "optionalClientScopes": []
    },
    {
      "clientId": "lumen-smoke",
      "name": "Scripts and tests only (password grant)",
      "enabled": true,
      "protocol": "openid-connect",
      "publicClient": true,
      "standardFlowEnabled": false,
      "implicitFlowEnabled": false,
      "directAccessGrantsEnabled": true,
      "serviceAccountsEnabled": false,
      "fullScopeAllowed": true,
      "defaultClientScopes": ["basic", "profile", "email", "roles", "lumen-api-audience"],
      "optionalClientScopes": []
    }
  ],
  "users": [
    {
      "id": "00000000-0000-4000-8000-000000000001",
      "username": "sofia", "email": "sofia@lumen.test", "emailVerified": true,
      "firstName": "Sofia", "lastName": "Almeida", "enabled": true,
      "credentials": [{ "type": "password", "value": "sofia-local-fake", "temporary": false }],
      "realmRoles": ["client"]
    },
    {
      "id": "00000000-0000-4000-8000-000000000002",
      "username": "liam", "email": "liam@lumen.test", "emailVerified": true,
      "firstName": "Liam", "lastName": "Byrne", "enabled": true,
      "credentials": [{ "type": "password", "value": "liam-local-fake", "temporary": false }],
      "realmRoles": ["client"]
    },
    {
      "id": "00000000-0000-4000-8000-000000000003",
      "username": "vera", "email": "vera@lumen.test", "emailVerified": false,
      "firstName": "Vera", "lastName": "Novak", "enabled": true,
      "credentials": [{ "type": "password", "value": "vera-local-fake", "temporary": false }],
      "realmRoles": ["client"]
    },
    {
      "id": "00000000-0000-4000-8000-000000000004",
      "username": "daniel", "email": "daniel@lumen.test", "emailVerified": true,
      "firstName": "Daniel", "lastName": "Murphy", "enabled": true,
      "credentials": [{ "type": "password", "value": "daniel-local-fake", "temporary": false }],
      "realmRoles": ["practitioner"]
    },
    {
      "id": "00000000-0000-4000-8000-000000000005",
      "username": "priya", "email": "priya@lumen.test", "emailVerified": true,
      "firstName": "Priya", "lastName": "Nair", "enabled": true,
      "credentials": [{ "type": "password", "value": "priya-local-fake", "temporary": false }],
      "realmRoles": ["practitioner"]
    },
    {
      "id": "00000000-0000-4000-8000-000000000006",
      "username": "aoife", "email": "aoife@lumen.test", "emailVerified": true,
      "firstName": "Aoife", "lastName": "Kelly", "enabled": true,
      "credentials": [{ "type": "password", "value": "aoife-local-fake", "temporary": false }],
      "realmRoles": ["frontdesk"]
    },
    {
      "id": "00000000-0000-4000-8000-000000000007",
      "username": "tiago", "email": "tiago@lumen.test", "emailVerified": true,
      "firstName": "Tiago", "lastName": "Ramos", "enabled": true,
      "credentials": [{ "type": "password", "value": "tiago-local-fake", "temporary": false }],
      "realmRoles": ["frontdesk"]
    },
    {
      "id": "00000000-0000-4000-8000-000000000008",
      "username": "rui", "email": "rui@lumen.test", "emailVerified": true,
      "firstName": "Rui", "lastName": "Ferreira", "enabled": true,
      "credentials": [{ "type": "password", "value": "rui-local-fake", "temporary": false }],
      "realmRoles": ["admin"]
    }
  ]
}
```

| Key or block | Meaning |
|--------------|---------|
| `sslRequired: external` | Plain HTTP is allowed from localhost and Docker networks only |
| `registrationAllowed: false`, `verifyEmail: false` | Nobody self-registers (D-12); users are seeded; the unverified user `vera` exists to test R-11 |
| `bruteForceProtected`, `failureFactor: 5` | Five wrong passwords lock a user for 60 seconds: do not script wrong-password loops against seeded users |
| `accessTokenLifespan: 300` | Tokens live 5 minutes; scripts fetch a fresh token per run |
| `clientScopes` | The five copied scopes provide claims; `lumen-api-audience` adds `lumen-api` to `aud` |
| `lumen-smoke.directAccessGrantsEnabled` | Allows `grant_type=password` for scripts |
| user `id` | Equals the `keycloak_sub` values in `db/seed.sql` (section 8.5) |

To check the file is valid JSON: Windows `Get-Content keycloak\realm-lumen.json -Raw | ConvertFrom-Json | Out-Null` (no output means valid); macOS and Linux `python3 -m json.tool keycloak/realm-lumen.json > /dev/null` (no output means valid).

### 6.8 Run the environment and confirm it works

1. In the project folder you now have `.env`, `docker-compose.yml`, `keycloak/realm-lumen.json`, `db/schema.sql` and `db/seed.sql` (written in section 8) and a first `api/Dockerfile` (section 7.3). Until the API exists, start only the infrastructure.
2. Start the infrastructure. Project folder, any shell:
   ```text
   docker compose up -d --wait db keycloak
   ```
   After 30 to 90 seconds you see two lines ending in `Healthy`. Failure `port is already allocated`: free the port (6.5). Failure `schema.sql` error: read `docker compose logs db`, fix the file, then `docker compose down -v` and start again.
3. Fetch a token. Windows (PowerShell):
   ```powershell
   $body = @{ grant_type = 'password'; client_id = 'lumen-smoke'; username = 'sofia'; password = 'sofia-local-fake' }
   $token = (Invoke-RestMethod -Method Post -Uri http://localhost:8180/realms/lumen/protocol/openid-connect/token -Body $body).access_token
   $token.Substring(0, 20)
   ```
   macOS and Linux (bash):
   ```bash
   TOKEN=$(curl -s -d grant_type=password -d client_id=lumen-smoke -d username=sofia -d password=sofia-local-fake http://localhost:8180/realms/lumen/protocol/openid-connect/token | python3 -c "import sys,json; print(json.load(sys.stdin)['access_token'])")
   echo ${TOKEN:0:20}
   ```
   You see 20 characters starting with `eyJ`. Typical failure `invalid_grant` or `Account is not fully set up`: the realm file is wrong; compare it with 6.7.
4. Check the claims by decoding the middle part of the token (between the two dots). Windows (PowerShell, continuing from step 3):
   ```powershell
   $p = $token.Split('.')[1].Replace('-', '+').Replace('_', '/')
   $p = $p.PadRight($p.Length + (4 - $p.Length % 4) % 4, '=')
   [Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($p))
   ```
   macOS and Linux (bash, continuing from step 3):
   ```bash
   echo "$TOKEN" | cut -d. -f2 | python3 -c "import sys,base64; s=sys.stdin.read().strip(); print(base64.urlsafe_b64decode(s+'='*(-len(s)%4)).decode())"
   ```
   You see one line of JSON containing `"iss":"http://localhost:8180/realms/lumen"`, `"aud"` with `lumen-api`, `"email_verified":true` and `"realm_access":{"roles":[` with `client` in the list.
5. Check the database. Project folder:
   ```text
   docker compose exec db psql -U lumen_admin -d lumen -c "SELECT count(*) FROM location;"
   ```
   You see a count of `3`.
6. Once the API runs (week 1), the full stack smoke test is: `docker compose up -d --build --wait`, then poll `http://127.0.0.1:8120/health` until it prints JSON with `"status":"ok"` (Windows `Invoke-RestMethod http://127.0.0.1:8120/health`; macOS and Linux `curl -s http://127.0.0.1:8120/health`).
7. **Cleanup (Docker is temporary).** Project folder:
   ```text
   docker compose down -v --remove-orphans
   docker image rm lumen-api:local
   ```
   (`docker image rm` prints `No such image` when you never built the API image; ignore that message.) Then delete the reminder files the worker wrote into your project folder: Windows `Get-ChildItem sink -Filter *.json | Remove-Item`; macOS and Linux `rm -f sink/*.json`. Proof that nothing is left: `docker ps -a --filter "label=com.docker.compose.project=lumen"`, `docker volume ls --filter "label=com.docker.compose.project=lumen"` and `docker network ls --filter "name=lumen-net"` each print only their header line. The pulled `postgres` and `keycloak` images stay as a cache; remove them with `docker image rm postgres:17-alpine quay.io/keycloak/keycloak:26.8.2` if you need the disk space.

**Running the API on your computer instead of in the container** (faster edit loop in weeks 2 and 3): `docker compose stop api`, then set these in your shell and start the program (the commands are in section 7.1).

| Variable | Value on your computer |
|----------|------------------------|
| `APP_MODE` | `api` (or `worker`) |
| `HTTP_PORT` | `8120` |
| `DB_HOST`, `DB_PORT` | `localhost`, `5442` |
| `DB_NAME`, `DB_USER`, `DB_PASSWORD` | `lumen`, `lumen_app`, `lumen_app_local_only` |
| `OIDC_ISSUER` | `http://localhost:8180/realms/lumen` |
| `OIDC_JWKS_URL` | `http://localhost:8180/realms/lumen/protocol/openid-connect/certs` |
| `OIDC_METADATA_URL` | `http://localhost:8180/realms/lumen/.well-known/openid-configuration` |
| `OIDC_AUDIENCE` | `lumen-api` |
| `CORS_ALLOWED_ORIGINS` | `http://localhost:4200,http://localhost:5173` |
| `RATE_LIMIT_SEARCH_PER_10S`, `RATE_LIMIT_HOLD_PER_10S` | `20`, `10` |
| `SINK_DIR` | the absolute path of the `sink` folder |
| `LOG_LEVEL` | `info` |

## 7. Architecture

### 7.1 Context and containers

**Diagram 1: System context.** Open [diagrams/01-context.drawio](diagrams/01-context.drawio) (VS Code extension "Draw.io Integration", id `hediet.vscode-drawio`, or drag the file onto https://app.diagrams.net).

How to read it:
- Four dashed boxes on the left are the people (Sofia, Daniel, Aoife, Rui); the arrow label says what each does.
- The blue box is the product: the API, the worker and the database together.
- Keycloak (yellow) issues tokens; the product only validates them (arrow "validates tokens (JWKS)").
- The dashed grey box "Fake mail sink" is the folder `./sink`, where the worker writes one JSON file per reminder.

**Diagram 2: Containers.** Open [diagrams/02-containers.drawio](diagrams/02-containers.drawio) (same viewer).

How to read it:
- Everything inside the grey frame runs in Docker on the network `lumen-net`: `api` (port 8120), `worker` (one or two copies), `keycloak` (port 8080 inside), `db` (PostgreSQL 17, port 5432 inside).
- Scripts and tests on your computer call the API on 8120 and ask Keycloak for tokens on 8180.
- `api` fetches signing keys from `keycloak` and runs SQL as `lumen_app`; `worker` claims reminders from `db` and writes files into `./sink`.

**Diagram 4: Local deployment.** Open [diagrams/04-deployment.drawio](diagrams/04-deployment.drawio).

How to read it:
- Each service box shows the host port mapping (all on 127.0.0.1) and the container port.
- Dashed boxes are files mounted read-only (`./db`, `./keycloak/realm-lumen.json`) or the writable `./sink` folder; the cylinder `pg_data` is the named volume that `down -v` deletes.
- Arrows labelled "runs on first start" and "imports on start" show which file feeds which service.

### 7.2 Code components

**Diagram 6: Code components.** Open [diagrams/06-code-components.drawio](diagrams/06-code-components.drawio).

How to read it:
- One code base builds one image; `APP_MODE` decides whether the process serves HTTP (blue boxes) or runs the two worker loops (orange boxes). Green boxes are shared by both.
- Arrows are calls. `routes` calls `auth` and `rate_limiter` first, then `booking_service`; `booking_service` asks `availability_engine` and `reminder_planner` (pure functions, no database) and uses `repository` for all SQL.
- `time_zones` is used by `availability_engine` and `reminder_planner` (arrows) and by `routes` for `start_local` (named in the legend; no arrow, to keep the picture readable).

| Component | Responsibility | Stack A (under `api/src/LumenApi/`) | Stack B (under `api/app/`) | Stack C (under `api/`) |
|-----------|----------------|-------------------------------------|----------------------------|------------------------|
| entry point | reads settings, starts `api` or `worker` by `APP_MODE`, JSON logging, request id | `Program.cs` | `main.py` | `cmd/api/main.go` |
| `auth` | token validation, effective role, owner row lookup | `Auth/Auth.cs` | `auth.py` | `internal/auth/` |
| `rate_limiter` | sliding window per `sub` and group | `RateLimiter.cs` | `rate_limiter.py` | `internal/ratelimit/` |
| `routes` | HTTP handlers, DTO validation, problem details | `Routes/*.cs`, `Problems.cs` | `routes.py`, `problems.py` | `internal/routes/` |
| `booking_service` | transactions and state rules (section 9) | `Services/BookingService.cs` | `booking_service.py` | `internal/booking/` |
| `availability_engine` | pure slot computation | `Domain/AvailabilityEngine.cs` | `availability_engine.py` | `internal/availability/` |
| `time_zones` | local to instant, instant to local, gap and repeated-hour rules | `Domain/TimeZones.cs` | `time_zones.py` | `internal/timezones/` |
| `reminder_planner` | pure reminder due times | `Domain/ReminderPlanner.cs` | `reminder_planner.py` | `internal/reminders/` |
| `repository` | all SQL | `Data/Repository.cs` | `repository.py` | `internal/repository/` |
| `reminder_loop`, `hold_reaper` | worker loops | `Worker/ReminderLoop.cs`, `Worker/HoldReaper.cs` | `worker.py` | `internal/worker/` |
| unit tests (no Docker) | `time_zones`, `availability_engine`, `reminder_planner` | `api/tests/LumenApi.Tests/Unit/` | `api/tests/unit/` | `*_test.go` next to the code |
| integration tests (stack running) | AT rows marked "auto" | `api/tests/LumenApi.Tests/Integration/` | `api/tests/integration/` | `api/tests/integration/` |

The pure components take every input as an argument, including "now"; they never read the clock, the database or the environment. This is what makes the DST tests of R-13 possible.

### 7.3 Stack files, Dockerfile and commands

Create the files of your stack exactly as shown (folder `api/` of the project folder). Source files of the components are your work.

**Stack A (C#).** Files: `api/global.json`, `api/src/LumenApi/LumenApi.csproj`, `api/tests/LumenApi.Tests/LumenApi.Tests.csproj`, `api/Dockerfile`, `api/.dockerignore`. Use ASP.NET Core minimal APIs (`app.MapGet`, `app.MapPost`) and route groups.

`api/global.json`:
```json
{
  "sdk": {
    "version": "11.0.100",
    "rollForward": "latestFeature"
  },
  "test": {
    "runner": "Microsoft.Testing.Platform"
  }
}
```
`api/src/LumenApi/LumenApi.csproj`:
```xml
<Project Sdk="Microsoft.NET.Sdk.Web">

  <PropertyGroup>
    <TargetFramework>net11.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="Microsoft.AspNetCore.Authentication.JwtBearer" Version="11.0.0" />
    <PackageReference Include="Microsoft.EntityFrameworkCore" Version="11.0.0" />
    <PackageReference Include="Npgsql.EntityFrameworkCore.PostgreSQL" Version="11.0.0" />
  </ItemGroup>

</Project>
```
`api/tests/LumenApi.Tests/LumenApi.Tests.csproj` (the same shape as the notes API test project of [C# 201 lesson 11](../../../tutorials/csharp/201-hero-to-super-hero/phase-4-security-and-quality/11-testing-and-notes-api.md)):
```xml
<Project Sdk="Microsoft.NET.Sdk.Web">

  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net11.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <IsPackable>false</IsPackable>
    <TestingPlatformDotnetTestSupport>true</TestingPlatformDotnetTestSupport>
    <StaticWebAssetsEnabled>false</StaticWebAssetsEnabled>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="xunit.v3.mtp-v2" Version="4.0.3" />
    <PackageReference Include="Microsoft.AspNetCore.Mvc.Testing" Version="11.0.0" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="..\..\src\LumenApi\LumenApi.csproj" />
  </ItemGroup>

  <ItemGroup>
    <Using Include="Xunit" />
  </ItemGroup>

</Project>
```
`api/Dockerfile`:
```dockerfile
# syntax=docker/dockerfile:1
FROM mcr.microsoft.com/dotnet/sdk:11.0.100-alpine3.24 AS build
WORKDIR /src
COPY global.json ./
COPY src/LumenApi/LumenApi.csproj src/LumenApi/
RUN dotnet restore src/LumenApi/LumenApi.csproj
COPY src/LumenApi/ src/LumenApi/
RUN dotnet publish src/LumenApi/LumenApi.csproj -c Release --no-restore -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:11.0.0-alpine3.24 AS runtime
RUN apk add --no-cache tzdata
WORKDIR /app
COPY --from=build /app/publish ./
ENV Urls=http://0.0.0.0:8120 \
    DOTNET_EnableDiagnostics=0 \
    DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=true
EXPOSE 8120
USER $APP_UID
ENTRYPOINT ["dotnet", "LumenApi.dll"]
```
`api/.dockerignore`:
```text
**/bin
**/obj
tests
```
Commands (folder `api`): restore `dotnet restore src/LumenApi/LumenApi.csproj`; run on your computer `dotnet run --project src/LumenApi` (environment of 6.8); tests: folder `api/tests/LumenApi.Tests`, `dotnet test`. The `apk add tzdata` line gives Alpine the IANA data that `TimeZoneInfo` reads; the globalization variable avoids loading ICU in the small image (as in the .NET backend capstone).

**Stack B (Python).** Files: `api/requirements.txt`, `api/requirements-dev.txt`, `api/pytest.ini`, `api/Dockerfile`, `api/.dockerignore`, package `api/app/` (with an empty `__init__.py`).

`api/requirements.txt`:
```text
fastapi==0.165.0
uvicorn==0.54.0
pydantic==2.14.4
SQLAlchemy==2.1.9
psycopg[binary]==3.3.9
PyJWT[crypto]==2.15.1
tzdata==2026.6
```
`api/requirements-dev.txt`:
```text
-r requirements.txt
pytest==8.3.5
httpx==0.28.1
```
`api/pytest.ini`:
```ini
[pytest]
pythonpath = .
testpaths = tests
```
`api/Dockerfile`:
```dockerfile
# syntax=docker/dockerfile:1
FROM python:3.14.10-slim-trixie AS builder
RUN python -m venv /opt/venv
COPY requirements.txt /tmp/requirements.txt
RUN /opt/venv/bin/pip install --no-cache-dir --only-binary=:all: -r /tmp/requirements.txt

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
EXPOSE 8120
CMD ["python", "-m", "app.main"]
```
`api/.dockerignore`:
```text
.venv
__pycache__
.pytest_cache
tests
```
Commands (folder `api`): create the environment, Windows `py -3.14 -m venv .venv` then `.\.venv\Scripts\python.exe -m pip install -r requirements-dev.txt`; macOS and Linux `python3.14 -m venv .venv` then `.venv/bin/python -m pip install -r requirements-dev.txt`. Run on your computer: Windows `.\.venv\Scripts\python.exe -m app.main`; macOS and Linux `.venv/bin/python -m app.main` (environment of 6.8). Tests: Windows `.\.venv\Scripts\python.exe -m pytest`; macOS and Linux `.venv/bin/python -m pytest`. `app.main` starts uvicorn programmatically in `api` mode and the worker loops in `worker` mode.

**Stack C (Go).** Files: `api/go.mod`, `api/Dockerfile`, `api/.dockerignore`, `api/cmd/api/main.go` and the packages of the component table.

`api/go.mod` (the indirect requirements and `go.sum` are written by `go mod tidy` once your code imports the two packages; the Docker build needs `go.sum`, so run it in week 1 after the first `main.go` imports both):
```text
module lumen

go 1.27.4

require (
	github.com/golang-jwt/jwt/v5 v5.3.1
	github.com/jackc/pgx/v5 v5.13.0
)
```
`api/Dockerfile`:
```dockerfile
# syntax=docker/dockerfile:1
FROM golang:1.27.4-alpine3.24 AS build
WORKDIR /src
COPY go.mod go.sum ./
RUN go mod download
COPY . .
RUN CGO_ENABLED=0 GOOS=linux go build -trimpath -ldflags="-s -w" -o /out/api ./cmd/api

FROM gcr.io/distroless/static-debian13:nonroot
COPY --from=build /out/api /app/api
USER nonroot:nonroot
EXPOSE 8120
ENTRYPOINT ["/app/api"]
```
`api/.dockerignore`:
```text
tests
.git
```
Commands (folder `api`): `go mod tidy`; run on your computer `go run ./cmd/api` (environment of 6.8); tests `go test ./...`. The integration tests live in `api/tests/integration` and are skipped when the variable `API_BASE_URL` is not set. The distroless image carries time zone data; on Windows the Go installation carries it too, and `import _ "time/tzdata"` embeds it so tests do not depend on either.

**Test environment variables** (all stacks, set in the shell that runs the integration tests):

| Variable | Value | Meaning |
|----------|-------|---------|
| `API_BASE_URL` | `http://127.0.0.1:8120` | Where the API listens |
| `TOKEN_URL` | `http://localhost:8180/realms/lumen/protocol/openid-connect/token` | Token endpoint |
| `TEST_DB_HOST`, `TEST_DB_PORT` | `localhost`, `5442` | Direct database access for fixtures |
| `TEST_DB_NAME`, `TEST_DB_USER`, `TEST_DB_PASSWORD` | `lumen`, `lumen_admin`, `lumen_admin_local_only` | The owner account (fixtures insert rows with fixed instants and expire holds) |

**Database connection pool** (all stacks). PostgreSQL allows 100 connections by default (3 are reserved), and N-03 sends 200 requests at once: each of `api` and `worker` must open at most 20 connections and make the other requests wait for a free connection (stack A: connection string option `Maximum Pool Size=20`; stack B: `create_engine(..., pool_size=20, max_overflow=0)`; stack C: `pgxpool` `MaxConns` 20). A pool without a limit turns the race test into 5xx answers.

## 8. Data model

### 8.1 Diagram

**Diagram 3: Data model.** Open [diagrams/03-data-model.drawio](diagrams/03-data-model.drawio) (viewer as in 7.1).

How to read it:
- One box per table with its key columns; the column lists of 8.3 are the complete truth.
- Colours: green = reference data, blue = availability rules, yellow = people, red = booking lifecycle.
- Each line is a foreign key from the table on the "many" end to the table on the "one" end; the label gives the cardinality. `room` to `practitioner` is `default_room_id`.
- `practitioner_service` is the join table of the many-to-many between practitioners and services.

### 8.2 Conventions

- PostgreSQL 17, schema `public`. Table and column names are snake_case; table names are singular.
- Instants are `timestamptz`. Local wall-clock values are `time` or `date` without zone and are always interpreted in the zone of the practitioner's location.
- Enumerations are `text` with a `CHECK ... IN (...)` constraint.
- Foreign keys state their `ON DELETE` rule. `RESTRICT` means the delete fails; there is no delete operation in the API for tables that use it.
- Text values are stored as sent after trimming leading and trailing spaces; control characters are rejected by the API (section 10.1).

### 8.3 Tables

`PK` primary key, `FK` foreign key, `UQ` unique. "Default" is the column default.

**`location`**

| Column | Type | Null | Default | Rule |
|--------|------|------|---------|------|
| `id` | `bigint` | no | identity (`GENERATED ALWAYS`) | PK |
| `name` | `text` | no | | UQ; length 1 to 80 |
| `time_zone` | `text` | no | | length 1 to 64; an IANA id known to the runtime (checked by the API) |
| `address_line` | `text` | no | | length 1 to 200 |

**`room`**

| Column | Type | Null | Default | Rule |
|--------|------|------|---------|------|
| `id` | `bigint` | no | identity | PK |
| `location_id` | `bigint` | no | | FK `location(id)` ON DELETE RESTRICT |
| `name` | `text` | no | | length 1 to 40; UQ `(location_id, name)` |
| | | | | UQ `(id, location_id)` (target of the composite FK from `practitioner`) |

**`service`**

| Column | Type | Null | Default | Rule |
|--------|------|------|---------|------|
| `id` | `bigint` | no | identity | PK |
| `name` | `text` | no | | UQ; length 1 to 80 |
| `duration_minutes` | `integer` | no | | 5 to 240 and a multiple of 5 |
| `buffer_minutes` | `integer` | no | 0 | 0 to 60 and a multiple of 5 |
| `price_cents` | `integer` | no | | at least 0 |
| `currency` | `char(3)` | no | `'EUR'` | must equal `'EUR'` |

**`practitioner`**

| Column | Type | Null | Default | Rule |
|--------|------|------|---------|------|
| `id` | `bigint` | no | identity | PK |
| `location_id` | `bigint` | no | | FK `location(id)` ON DELETE RESTRICT |
| `display_name` | `text` | no | | length 1 to 80 |
| `keycloak_sub` | `uuid` | yes | | UQ; the `sub` claim of the practitioner's account; NULL for practitioners without a login |
| `default_room_id` | `bigint` | no | | composite FK `(default_room_id, location_id)` references `room(id, location_id)` ON DELETE RESTRICT (the default room must be in the practitioner's location) |

**`practitioner_service`**

| Column | Type | Null | Default | Rule |
|--------|------|------|---------|------|
| `practitioner_id` | `bigint` | no | | FK `practitioner(id)` ON DELETE CASCADE |
| `service_id` | `bigint` | no | | FK `service(id)` ON DELETE RESTRICT |
| | | | | PK `(practitioner_id, service_id)` |

**`working_hours`**

| Column | Type | Null | Default | Rule |
|--------|------|------|---------|------|
| `id` | `bigint` | no | identity | PK |
| `practitioner_id` | `bigint` | no | | FK `practitioner(id)` ON DELETE CASCADE |
| `iso_weekday` | `smallint` | no | | 1 (Monday) to 7 (Sunday) |
| `start_local` | `time` | no | | wall clock |
| `end_local` | `time` | no | | greater than `start_local` |
| | | | | UQ `(practitioner_id, iso_weekday)`: one window per weekday |

**`availability_exception`**

| Column | Type | Null | Default | Rule |
|--------|------|------|---------|------|
| `id` | `bigint` | no | identity | PK |
| `practitioner_id` | `bigint` | no | | FK `practitioner(id)` ON DELETE CASCADE |
| `local_date` | `date` | no | | the local date in the location's zone |
| `kind` | `text` | no | | `time_off` or `extra_hours` |
| `start_local`, `end_local` | `time` | yes | | both NULL or both set; `end_local` greater than `start_local`; for `extra_hours` both are required. For `time_off`, both NULL means the whole day |
| `note` | `text` | yes | | length at most 200 |

**`client`**

| Column | Type | Null | Default | Rule |
|--------|------|------|---------|------|
| `id` | `uuid` | no | `gen_random_uuid()` | PK |
| `keycloak_sub` | `uuid` | yes | | UQ; NULL for walk-in clients |
| `full_name` | `text` | no | | length 1 to 120 |
| `email` | `text` | yes | | length at most 254 |
| `phone` | `text` | yes | | length at most 30 |
| `created_at` | `timestamptz` | no | `now()` | |

**`frontdesk_assignment`**

| Column | Type | Null | Default | Rule |
|--------|------|------|---------|------|
| `keycloak_sub` | `uuid` | no | | PK; the front-desk user's `sub` |
| `location_id` | `bigint` | no | | FK `location(id)` ON DELETE RESTRICT |

**`booking`**

| Column | Type | Null | Default | Rule |
|--------|------|------|---------|------|
| `id` | `uuid` | no | `gen_random_uuid()` | PK |
| `client_id` | `uuid` | no | | FK `client(id)` ON DELETE RESTRICT |
| `practitioner_id` | `bigint` | no | | FK `practitioner(id)` ON DELETE RESTRICT |
| `room_id` | `bigint` | no | | FK `room(id)` ON DELETE RESTRICT |
| `service_id` | `bigint` | no | | FK `service(id)` ON DELETE RESTRICT |
| `status` | `text` | no | | `held`, `confirmed`, `cancelled`, `completed`, `no_show` or `expired` |
| `start_at` | `timestamptz` | no | | |
| `end_at` | `timestamptz` | no | | `start_at` plus the service duration; greater than `start_at` |
| `blocked_until` | `timestamptz` | no | | `end_at` plus the service buffer; at least `end_at` |
| `hold_expires_at` | `timestamptz` | yes | | NOT NULL exactly when `status = 'held'` (check `(status = 'held') = (hold_expires_at IS NOT NULL)`) |
| `price_cents` | `integer` | no | | copied from the service when the hold is created; at least 0 |
| `late` | `boolean` | no | `false` | set by cancellation (section 9.5) |
| `practitioner_note` | `text` | yes | | length at most 1000 |
| `created_by_sub` | `uuid` | no | | `sub` of the caller who created the hold |
| `created_at`, `updated_at` | `timestamptz` | no | `now()` | `updated_at` is set to `now()` by every update the API makes |

**`booking_event`** (append-only audit trail)

| Column | Type | Null | Default | Rule |
|--------|------|------|---------|------|
| `id` | `bigint` | no | identity | PK |
| `booking_id` | `uuid` | no | | FK `booking(id)` ON DELETE RESTRICT |
| `action` | `text` | no | | `hold`, `confirm`, `expire`, `cancel`, `reschedule`, `complete`, `no_show` or `note` |
| `from_status` | `text` | yes | | NULL for `hold` |
| `to_status` | `text` | no | | the status after the action (unchanged for `reschedule` and `note`) |
| `actor_sub` | `uuid` | yes | | NULL when the actor is `system` |
| `actor_role` | `text` | no | | `client`, `practitioner`, `frontdesk`, `admin` or `system` |
| `at` | `timestamptz` | no | `now()` | |
| `detail` | `text` | yes | | at most 200 characters; for `reschedule`: `from <old start_at> to <new start_at>` in UTC ISO 8601; never a note text |

**`reminder`**

| Column | Type | Null | Default | Rule |
|--------|------|------|---------|------|
| `id` | `uuid` | no | `gen_random_uuid()` | PK; also the sink file name |
| `booking_id` | `uuid` | no | | FK `booking(id)` ON DELETE RESTRICT |
| `kind` | `text` | no | | `24h` or `2h` |
| `due_at` | `timestamptz` | no | | |
| `status` | `text` | no | `'pending'` | `pending`, `sent`, `cancelled` or `failed` |
| `sent_at` | `timestamptz` | yes | | NOT NULL exactly when `status = 'sent'` |
| `attempts` | `integer` | no | 0 | failed delivery attempts |
| `dedupe_key` | `text` | no | | UQ; `<booking id>:<kind>:<start_at as UTC epoch seconds>` |
| `created_at` | `timestamptz` | no | `now()` | |

### 8.4 Constraints, indexes, privileges

**The three exclusion constraints** (the heart of R-04 to R-07). Extension `btree_gist` must be created first (`CREATE EXTENSION IF NOT EXISTS btree_gist`). Each constraint applies only to rows whose status is in the active set `('held', 'confirmed')`:

| Constraint name | Equality part | Range part (half-open `[)` ) |
|-----------------|---------------|------------------------------|
| `booking_practitioner_no_overlap` | `practitioner_id` with `=` | `tstzrange(start_at, blocked_until, '[)')` with `&&` |
| `booking_room_no_overlap` | `room_id` with `=` | `tstzrange(start_at, blocked_until, '[)')` with `&&` |
| `booking_client_no_overlap` | `client_id` with `=` | `tstzrange(start_at, end_at, '[)')` with `&&` |

All three use `USING gist` and the predicate `WHERE (status IN ('held', 'confirmed'))`. The application maps SQLSTATE `23P01` plus the constraint name to a problem type: the first two to `slot-taken`, the third to `client-overlap` (section 10.3). A `blocked_until` column is stored (not generated) because adding an interval to a `timestamptz` is not an immutable expression, which a generated column and an index expression require.

**Indexes** (besides primary keys and unique constraints):

| Index | Columns | The query it serves |
|-------|---------|---------------------|
| `booking_practitioner_start_idx` | `(practitioner_id, start_at)` | Slot search and calendar: bookings of one practitioner in a time range |
| `booking_room_start_idx` | `(room_id, start_at)` | Room conflicts in slot search; calendar by room |
| `booking_client_start_idx` | `(client_id, start_at)` | `GET /bookings` of one client; hold count |
| `booking_held_expiry_idx` | `(hold_expires_at)` WHERE `status = 'held'` | The hold reaper |
| `booking_event_booking_idx` | `(booking_id, at)` | Reading the history of one booking |
| `reminder_due_idx` | `(due_at)` WHERE `status = 'pending'` | The worker's claim query |
| `reminder_booking_idx` | `(booking_id)` | Cancelling the reminders of a booking |
| `availability_exception_day_idx` | `(practitioner_id, local_date)` | Day windows in slot search |
| `practitioner_service_service_idx` | `(service_id, practitioner_id)` | `GET /practitioners` filtered by service |
| `client_name_idx` | `(lower(full_name) text_pattern_ops)` | `GET /clients` prefix search |

**Roles.** `db/schema.sql` creates the application role with `CREATE ROLE lumen_app LOGIN PASSWORD 'lumen_app_local_only'` (disposable; the value must equal `APP_DB_PASSWORD`). The owner `lumen_admin` creates everything. Grants to `lumen_app` (all on schema `public`; no `CREATE` on the schema; no ownership):

| Tables | Privileges |
|--------|-----------|
| schema `public` | `USAGE` (and no `CREATE`) |
| `location`, `room`, `service`, `practitioner`, `client`, `reminder`, `booking` | `SELECT`, `INSERT`, `UPDATE` |
| `practitioner_service`, `working_hours`, `availability_exception` | `SELECT`, `INSERT`, `UPDATE`, `DELETE` |
| `frontdesk_assignment` | `SELECT` |
| `booking_event` | `SELECT`, `INSERT` (append-only: an `UPDATE` fails with `permission denied`) |
| all sequences | `USAGE`, `SELECT` |

### 8.5 Seed data (`db/seed.sql`)

`db/schema.sql` runs first (file name `01-`), `db/seed.sql` second (`02-`). The seed inserts reference rows with explicit ids using `OVERRIDING SYSTEM VALUE`, then resets every identity sequence to the maximum id with `setval(pg_get_serial_sequence('<table>', 'id'), (SELECT max(id) FROM <table>))`. After it, `SELECT count(*) FROM location` is 3.

| Table | Rows (id, values) |
|-------|-------------------|
| `location` | 1 Lisbon, `Europe/Lisbon`, `Rua Augusta 100, Lisboa`; 2 Dublin, `Europe/Dublin`, `Grafton Street 22, Dublin 2`; 3 Vancouver, `America/Vancouver`, `Water Street 301, Vancouver BC` |
| `room` | ids 1 to 5 in location 1, 6 to 10 in location 2, 11 to 15 in location 3; names `Room 1` to `Room 5` inside each location |
| `service` | 1 `Physio initial assessment`, 60 min, buffer 15, 8000 cents; 2 `Physio follow-up`, 45, 15, 6000; 3 `Pilates private session`, 50, 10, 7000; 4 `Sports massage`, 30, 10, 4500 (currency EUR) |
| `practitioner` | 1 Marta Silva (location 1, room 1); 2 João Costa (1, room 2); 3 Inês Duarte (1, room 3); 4 Daniel Murphy (2, room 6, sub `00000000-0000-4000-8000-000000000004`); 5 Priya Nair (2, room 7, sub `...0005`); 6 Cian Walsh (2, room 8); 7 Emily Chen (3, room 11); 8 Noah Fraser (3, room 12); 9 Aiyana Cardinal (3, room 13). Subs of the others are NULL |
| `practitioner_service` | practitioners 1 to 9 offer services 1 and 2; practitioners 3, 5, 8 also offer service 3; practitioners 2, 6, 9 also offer service 4 |
| `working_hours` | every practitioner: weekdays 1 to 5, 09:00 to 17:00; practitioners 3, 6, 9 also weekday 6, 09:00 to 13:00 |
| `availability_exception` | none |
| `client` | `c0000000-0000-4000-8000-000000000001` Sofia Almeida, sub `00000000-0000-4000-8000-000000000001`, `sofia@lumen.test`; `c0000000-0000-4000-8000-000000000002` Liam Byrne, sub `00000000-0000-4000-8000-000000000002`, `liam@lumen.test`; `c0000000-0000-4000-8000-000000000003` Vera Novak, sub `00000000-0000-4000-8000-000000000003`, `vera@lumen.test` |
| `frontdesk_assignment` | sub `00000000-0000-4000-8000-000000000006` (Aoife) to location 2; sub `00000000-0000-4000-8000-000000000007` (Tiago) to location 1 |
| `booking`, `booking_event`, `reminder` | none |

Rui (sub `00000000-0000-4000-8000-000000000008`, admin) has no database row. Passwords of all seeded Keycloak users are `<username>-local-fake` (6.7).

### 8.6 Load data (`db/seed_load.sql`)

Run on demand, never at start-up. Command (project folder): `docker compose exec db psql -U lumen_admin -d lumen -v ON_ERROR_STOP=1 -f /scripts/seed_load.sql`. It takes under a minute. Rules (all deterministic, no random numbers):

1. Insert 2,000 walk-in clients: `full_name` = `Load Client ` followed by the number 1 to 2000 left-padded with zeros to 4 digits (`Load Client 0001`); `keycloak_sub`, `email`, `phone` NULL; `id` is the column default (tests look clients up by `full_name`).
2. Enumerate days `d` from `current_date - 730` to `current_date + 730` (database session date, UTC) whose ISO weekday is 1 to 5. Let `dayNumber` = `d - (current_date - 730)`.
3. For each day in ascending order and each practitioner id 1 to 9 in ascending order, book hours 9 to 16 (eight local hours) except one skipped hour `9 + ((practitioner_id + dayNumber) mod 8)`: seven bookings. Order: day, practitioner, hour. Stop after exactly 60,000 bookings (63 per day, so 953 weekdays are used and the last booking falls no later than day +606). Let `k` be the 1-based position in this order.
4. Booking values: `service_id` 2; `room_id` the practitioner's `default_room_id`; `client_id` the load client numbered `((k - 1) mod 2000) + 1`; `start_at` = the local date `d` at the local hour in the practitioner's location zone converted to UTC (`(d + hour) AT TIME ZONE zone`); `end_at` = `start_at` + 45 minutes; `blocked_until` = `start_at` + 60 minutes; `price_cents` 6000; `late` false; `created_by_sub` `00000000-0000-4000-8000-000000000006`; `created_at` and `updated_at` = `start_at` - 3 days; `hold_expires_at` and `practitioner_note` NULL.
5. Status: `cancelled` when `k mod 20 = 0`; otherwise, if `end_at` is before `now()`: `no_show` when `k mod 20 = 1`, else `completed`; if `end_at` is not before `now()`: `confirmed`.
6. End the file with `ANALYZE;` so the planner has statistics.

Checks after the run: `SELECT count(*) FROM booking` prints 60000; `SELECT count(*) FROM client` prints 2003. The rows cannot violate the exclusion constraints: each practitioner has distinct hourly ranges, each has its own default room, and a load client repeats only every 2000 positions (at least 31 weekdays apart). Seeded future bookings have no reminders.

## 9. Business rules

### 9.1 Slot computation

**Diagram 7: Slot pipeline.** Open [diagrams/07-slot-pipeline.drawio](diagrams/07-slot-pipeline.drawio).

How to read it:
- Seven boxes in order, left to right on the top row, then right to left on the bottom row; arrows carry the name of the data that moves on.
- Blue = work on local wall-clock values, yellow = filtering on instants, green = output.
- Steps 1 to 5 are the pure function `availability_engine`; the booking rows that step 5 needs are loaded by `repository` and passed in. Steps 6 and 7 page and format the result.

Inputs of the pure function: the practitioner's zone, weekly windows, exceptions, the service (duration, buffer), the local date range, `now` (an instant), and the practitioner's and default room's active bookings (instants). Output: slots. All times below are exact rules.

1. **Day windows** for each local date `D` from `date_from` to `date_to` inclusive: take the weekly window of `iso_weekday(D)` (none if absent); add every `extra_hours` exception of `D` as a window; if any `time_off` exception of `D` has no times, the day is empty; subtract every partial `time_off` interval from the windows; merge overlapping or touching windows.
2. **Grid candidates:** in each window, start at the first local time at or after the window start whose minute is 0, 15, 30 or 45, and step by 15 minutes of wall-clock time.
3. **Convert to instants:** a local time that does not exist (spring-forward gap) is skipped; a local time that exists twice (fall-back) uses its first occurrence (D-14). A window end is converted the same way; a nonexistent window end moves back to the first instant of the gap.
4. **Fit and notice:** keep a candidate when `start + duration` (absolute minutes) is at or before the window end instant, and `start` is at least 60 minutes after `now`. The buffer may extend beyond the window end.
5. **Remove conflicts:** drop a candidate when `[start, start + duration + buffer)` overlaps `[start_at, blocked_until)` of any active booking of the practitioner or of the practitioner's default room. Overlap is half-open: ranges overlap when `a.start < b.end` and `b.start < a.end`. A `held` booking counts only while `hold_expires_at` is after `now`.
6. **Sort and page** by `start_at` ascending, then `practitioner_id` ascending.
7. **Format** each slot (section 10.4).

**Worked example.** Practitioner 4 (Daniel, Dublin), service 2 (45 minutes, buffer 15), Monday 2027-03-29 (British Summer Time, UTC+1, started on Sunday 2027-03-28), weekly window 09:00 to 17:00, `now` = 2027-03-01T00:00:00Z, one confirmed booking 10:00 local (so `[10:00, 11:00)` is blocked). Candidates run from 09:00 to 16:15 (16:15 + 45 minutes = 17:00). A candidate is removed when `[s, s + 60 min)` overlaps `[10:00, 11:00)`, which is every start from 09:15 to 10:45. Slots left: 09:00, then 11:00, 11:15, ... , 16:15 (22 starts), so 23 slots. The first is `start_at` 2027-03-29T08:00:00Z, `start_local` `2027-03-29T09:00:00+01:00`.

**Daylight saving test vectors** (pure function; `now` = 2027-01-01T00:00:00Z; no bookings; weekly rules passed in directly):

| Vector | Zone, date, window | Service | Expected slot start instants (UTC) |
|--------|--------------------|---------|-------------------------------------|
| V-DST-1 spring-forward gap | `Europe/Dublin`, 2027-03-28, 00:00 to 04:00 | 60 min, buffer 0 | 9 slots: 2027-03-28T00:00Z, 00:15Z, 00:30Z, 00:45Z, 01:00Z, 01:15Z, 01:30Z, 01:45Z, 02:00Z (local 01:00 to 01:59 never appears; the fifth slot is `02:00:00+01:00`) |
| V-DST-2 fall-back repeated hour | `Europe/Dublin`, 2027-10-31, 00:00 to 04:00 | 60 min, buffer 0 | 13 slots: 2027-10-30T23:00Z, 23:15Z, 23:30Z, 23:45Z, 2027-10-31T00:00Z, 00:15Z, 00:30Z, 00:45Z, 02:00Z, 02:15Z, 02:30Z, 02:45Z, 03:00Z (the second 01:00 to 01:59, instants 01:00Z to 01:45Z, is not offered) |
| V-DST-3 weekly rule across the change | `Europe/Dublin`, window 09:00 to 17:00 on weekday 1 | 45 min, buffer 15 | Monday 2027-03-22 first slot 2027-03-22T09:00Z; Monday 2027-03-29 first slot 2027-03-29T08:00Z. `America/Vancouver`: Monday 2027-03-08 first slot 2027-03-08T17:00Z; Monday 2027-03-15 first slot 2027-03-15T16:00Z |
| V-DST-4 half-hour zone | `Asia/Kolkata`, 2027-04-05, 09:00 to 10:00 | 45 min, buffer 0 | 2 slots: 2027-04-05T03:30Z and 03:45Z |

### 9.2 Booking lifecycle

**Diagram 5: Booking states.** Open [diagrams/05-booking-state.drawio](diagrams/05-booking-state.drawio).

How to read it:
- Boxes are statuses of `booking.status`; arrows are transitions; the label names the trigger.
- Yellow and blue states block the slot (they are the active statuses of the exclusion constraints). Green states are finished appointments. Red states free the slot. `completed`, `no_show`, `cancelled` and `expired` are final.
- A reschedule changes the times of a `confirmed` booking and keeps the status (the diagram note on `confirmed`).

| From | Action | Who may do it | Preconditions (else error) | To | Side effects |
|------|--------|---------------|----------------------------|----|--------------|
| (none) | `POST /bookings` | client (self), frontdesk (own location), admin | guards of section 9.3 | `held` | `hold_expires_at` = now + 10 minutes; event `hold` |
| `held` | `confirm` | booking's client, frontdesk (own location), admin | `hold_expires_at` after now, else 410 `hold-expired` (the row becomes `expired` and that change is committed before the 410 is sent) | `confirmed` | `hold_expires_at` NULL; reminders created (9.6); event `confirm`. Already `confirmed`: 200, nothing changes |
| `held` | system expiry | worker and booking transactions | `hold_expires_at` not after now | `expired` | `hold_expires_at` NULL; event `expire` with actor `system` |
| `held` | `cancel` | as for `confirm` | now before `start_at` | `cancelled` | `hold_expires_at` NULL; `late` stays false; event `cancel` |
| `confirmed` | `cancel` | booking's client, frontdesk (own location), admin | now before `start_at`, else 409 `invalid-transition` | `cancelled` | `late` set by 9.5; pending reminders become `cancelled`; event `cancel`. Already `cancelled`: 200, nothing changes |
| `confirmed` | `reschedule` | booking's client (at least 24 h before the current start, else 409 `too-late`), frontdesk (own location), admin | new start valid (9.3 rules 4 and 6, same practitioner and service); different from the current start, else 400 with field `start_at` | `confirmed` | times updated in one `UPDATE` (9.4); pending reminders cancelled and created again for the new start; event `reschedule` |
| `confirmed` | `complete` | booking's practitioner, frontdesk (own location), admin | now at or after `end_at`, else 409 `too-early` | `completed` | event `complete` |
| `confirmed` | `no-show` | as for `complete` | now at or after `start_at`, else 409 `too-early` | `no_show` | event `no_show` |
| `confirmed` | `note` | booking's practitioner, admin | none | `confirmed` | `practitioner_note` replaced; event `note` |
| `completed`, `no_show` | `note` | as above | none | unchanged | as above |

Every other combination returns 409 `invalid-transition` (for example `cancel` on `completed`, `confirm` on `cancelled`, `reschedule` on `held`). A `held` booking whose `hold_expires_at` has passed is treated as `expired` everywhere, even before the worker has updated the row (representation, filters, calendar, counts).

### 9.3 Creating a hold (`POST /bookings`)

Checks in this order; the first failure ends the request:
1. Authentication and rate limit (section 11). Role must be client, frontdesk or admin (else 403 `forbidden`).
2. Body validation (10.2, A-19): unknown fields, wrong types, `start_at` without offset, `room_id` or `client_id` sent by a client: 400 `validation-error`.
3. Practitioner exists and, for frontdesk, works at the assigned location (else 404 `not-found`). Service exists and is offered by the practitioner (else 400 with field `service_id`). Frontdesk and admin only: `client_id` names an existing client (else 400 with field `client_id`) and a given `room_id` is a room of the practitioner's location (else 400 with field `room_id`).
4. `start_at` is on the 15-minute local grid (minute 0, 15, 30 or 45, seconds 0) (else 400 with field `start_at`).
5. Client role only: the token's `email_verified` is true (else 403 `email-not-verified`).
6. `start_at` is a valid start for the practitioner: it equals one of the candidate instants that 9.1 steps 1 to 3 produce for its local date and that fit the window (step 4 without the notice test), otherwise 422 `outside-hours` (this also rejects a nonexistent local time and the second occurrence of a repeated hour); then at least 60 minutes after now, otherwise 422 `too-soon`.
7. Transaction (read committed):
   1. Lock the client row: `SELECT ... FROM client WHERE id = $client FOR UPDATE`. This serialises concurrent holds of one client so the hold limit is exact.
   2. Expire stale holds that could conflict: every row with `status = 'held'` and `hold_expires_at <= now()` that has the same `practitioner_id` or the same `room_id` and whose `[start_at, blocked_until)` overlaps the new `[start_at, blocked_until)`, or that has the same `client_id` and whose `[start_at, end_at)` overlaps the new `[start_at, end_at)`, becomes `expired` with `hold_expires_at` NULL and gets an `expire` event (actor `system`).
   3. Count the client's holds with `status = 'held'` and `hold_expires_at > now()`; 3 or more: roll back, 409 `hold-limit`.
   4. Insert the booking: status `held`, `end_at = start_at + duration`, `blocked_until = end_at + buffer`, `hold_expires_at = now() + 10 minutes`, `price_cents` of the service, `room_id` from the request (staff only) or the practitioner's default room, `created_by_sub` the caller.
   5. On SQLSTATE `23P01`: roll back and answer 409 with `slot-taken` (constraint `booking_practitioner_no_overlap` or `booking_room_no_overlap`) or `client-overlap` (`booking_client_no_overlap`).
   6. Insert the `hold` event (`to_status` `held`, actor role of the caller).
8. Commit and answer 201 with the booking and the header `Location: /api/v1/bookings/<id>`.

A client's own `client_id` is the row whose `keycloak_sub` equals the token `sub`. Frontdesk and admin must send `client_id`.

### 9.4 Rescheduling

`POST /bookings/{id}/reschedule` with `{"start_at": "..."}`. Transaction: `SELECT ... FOR UPDATE` the booking; apply the lifecycle row of 9.2; validate the new start with rules 4 and 6 of 9.3 for the same practitioner and service; compute `end_at` and `blocked_until`; expire the stale holds that overlap the new range exactly as in 9.3 step 7.2; one `UPDATE booking SET start_at, end_at, blocked_until, updated_at` (room, practitioner and service never change); on `23P01` roll back and answer 409 `slot-taken` or `client-overlap` (the booking is unchanged); then cancel pending reminders, plan new ones, write the event with `detail` `from <old start_at> to <new start_at>`, commit, answer 200. The client's 24-hour rule uses the current `start_at` and `now()`.

### 9.5 Cancellation policy

`late` is set to `true` only when a `confirmed` booking is cancelled with `start_at - now()` strictly less than 24 hours (absolute time, not wall clock). Example with `start_at` 2027-03-29T08:00:00Z: cancelled at 2027-03-28T07:59:59Z (24 h 1 s before): `late` false; at 2027-03-28T08:00:00Z (exactly 24 h): false; at 2027-03-28T08:00:01Z (23 h 59 min 59 s): true. A hold that is cancelled is never late.

### 9.6 Reminders

**Planning** (pure function `reminder_planner`; inputs `start_at`, `confirmed_at`, the location zone):
- Kind `2h`: `due_at = start_at - 2 hours`.
- Kind `24h`: `raw = start_at - 24 hours`. Convert `raw` to local time. If its time of day is 22:00 or later, `due_at` is 07:00 local on the next local date. If it is earlier than 07:00, `due_at` is 07:00 local on the same local date. Otherwise `due_at = raw`. (07:00 itself is not quiet; 22:00 itself is.) Quiet hours apply to this kind only (D-13).
- A reminder is created only when `due_at` is strictly after `confirmed_at`; otherwise that kind is not created.

Test vectors (all fixed values, the `reminder_planner` unit tests):

| Vector | Zone | `start_at` | `confirmed_at` | Result |
|--------|------|------------|----------------|--------|
| V-REM-1 | `Europe/Dublin` | 2027-02-10T08:00Z | 2027-02-01T00:00Z | `24h` due 2027-02-09T08:00Z (08:00 local, not quiet); `2h` due 2027-02-10T06:00Z |
| V-REM-2 | `Europe/Dublin` | 2027-02-10T05:00Z | 2027-02-01T00:00Z | `24h` raw 05:00 local is quiet: due 2027-02-09T07:00Z |
| V-REM-3 | `Europe/Dublin` | 2027-02-10T23:30Z | 2027-02-01T00:00Z | `24h` raw 23:30 local: due 07:00 next local date: 2027-02-10T07:00Z |
| V-REM-4 | `Europe/Dublin` | 2027-03-29T05:30Z (06:30 BST) | 2027-03-01T00:00Z | `24h` raw 2027-03-28T05:30Z is 06:30 BST, quiet: due 07:00 BST = 2027-03-28T06:00Z |
| V-REM-5 | `Europe/Dublin` | 2027-02-10T07:00Z | 2027-02-01T00:00Z | `24h` raw 07:00 local is not quiet: due 2027-02-09T07:00Z |
| V-REM-6 | `Europe/Dublin` | 2027-02-10T22:00Z | 2027-02-01T00:00Z | `24h` raw 22:00 local is quiet: due 2027-02-10T07:00Z |
| V-REM-7 | `Europe/Dublin` | 2027-02-10T03:00Z | 2027-02-01T00:00Z | `2h` due 2027-02-10T01:00Z (never moved by quiet hours) |
| V-REM-8 | `America/Vancouver` | 2027-02-10T13:00Z (05:00 PST) | 2027-02-01T00:00Z | `24h` raw 05:00 PST is quiet: due 07:00 PST = 2027-02-09T15:00Z |
| V-REM-9 | `Europe/Dublin` | 2027-02-10T08:00Z | 2027-02-09T08:00Z | `24h` due 2027-02-09T08:00Z is not after `confirmed_at`: not created; `2h` due 2027-02-10T06:00Z created |

**When rows are written:** at `confirm` and at `reschedule`, in the same transaction, with `INSERT ... ON CONFLICT (dedupe_key) DO UPDATE SET status = 'pending', due_at = EXCLUDED.due_at WHERE reminder.status = 'cancelled'` (a booking moved away from a start and back to it gets its old reminder revived; a `sent` or `pending` row with the same key is left alone). On `cancel` and on `reschedule` (the old rows), the pending reminders of the booking become `cancelled`.

**Worker loop** (`reminder_loop`, runs every 5 seconds in `worker` mode; several workers may run at once):
1. `BEGIN`; select one row: `SELECT id, booking_id, kind, due_at FROM reminder WHERE status = 'pending' AND due_at <= now() ORDER BY due_at LIMIT 1 FOR UPDATE SKIP LOCKED`. No row: `COMMIT`, sleep 5 seconds.
2. Load the booking, client, practitioner's location (for the message). Create the file `<SINK_DIR>/<reminder id>.json` with exclusive create (it fails if the file exists). If the file already exists, a previous attempt crashed after writing: treat as delivered. Content below.
3. `UPDATE reminder SET status = 'sent', sent_at = now() WHERE id = $id`; `COMMIT`; go to step 1 without sleeping.
4. On any error: `ROLLBACK`; in a new transaction `UPDATE reminder SET attempts = attempts + 1, status = CASE WHEN attempts + 1 >= 5 THEN 'failed' ELSE status END WHERE id = $id`; log a `warn` line with the reminder id (never the content); sleep 5 seconds.

Sink file content (exactly these keys; `to` is the client's e-mail, else the phone, else `null`):

```json
{
  "reminder_id": "7d0f0d6a-2f1c-4a52-9a52-3f1d6c0f2e11",
  "booking_id": "2f6c5a0e-8f55-4c53-9a39-5d3a1d7f0c11",
  "kind": "24h",
  "to": "sofia@lumen.test",
  "message": "Reminder: your appointment at Dublin starts on 2027-03-29 at 09:00 (Europe/Dublin), Grafton Street 22, Dublin 2. Details: https://lumen.example/bookings/2f6c5a0e-8f55-4c53-9a39-5d3a1d7f0c11"
}
```
The message never contains the service name, the practitioner's name or a note. The time is `start_local` in the location's zone formatted `HH:mm`.

**Hold reaper** (`hold_reaper`, every 30 seconds in `worker` mode): in one transaction, `UPDATE booking SET status = 'expired', hold_expires_at = NULL, updated_at = now() WHERE status = 'held' AND hold_expires_at <= now() RETURNING id` and insert one `expire` event (actor `system`) per returned id.

### 9.7 Calendar

`GET /calendar` (A-28) returns bookings whose effective status is `held`, `confirmed`, `completed` or `no_show` (not `cancelled`, not `expired`). A day is the local date in the zone of the resource's location, from 00:00 to the next 00:00 local (23 or 25 hours on a change day). View `week` is Monday to Sunday of the ISO week containing `date`; the response always lists all 7 days (or 1 day for `day`) even when empty. Items are sorted by `start_at`.

### 9.8 Time and encoding rules

- Requests: instants must be ISO 8601 with `Z` or a numeric offset (`2027-03-29T09:00:00+01:00`); a value without offset is 400. Local dates are `YYYY-MM-DD`; local times are `HH:MM` (24 hours).
- Responses: instants in UTC with `Z`, seconds precision (`2027-03-29T08:00:00Z`); `start_local` with the offset of the zone at that instant; `local_time_zone` the IANA id used.
- The optional `tz` parameter (A-18, A-20, A-21, A-28) is an IANA id known to the runtime; it only changes `start_local` and `local_time_zone`. Unknown id: 400.
- JSON is UTF-8. Text fields are trimmed; a text value containing a control character (code points U+0000 to U+001F) is 400. Names such as `João Costa` must round-trip unchanged.
- Money is integer cents; currency is always `EUR`.
- All durations in the database and API are absolute minutes added to instants; wall-clock arithmetic is used only to generate grid candidates (9.1).

## 10. API

### 10.1 Conventions

- Base path `/api/v1` for everything except `GET /health`. JSON request and response bodies, `Content-Type: application/json`. Field names are snake_case.
- Authentication: header `Authorization: Bearer <access token>` on every operation except A-01.
- Request bodies larger than 16 KiB: 413 `payload-too-large`. Unknown JSON fields: 400 `validation-error` (clients cannot send `status`, `price_cents`, `late`, `practitioner_note` on create).
- Every response has `X-Request-Id` (the caller's value when it matches `^[A-Za-z0-9-]{1,64}$`, otherwise a new UUID), `Cache-Control: no-store` and `X-Content-Type-Options: nosniff`.
- Lists of reference data return `{"items": [...]}` without paging. Slots, bookings and reminders are paged with `limit` (default 50; slots default 100 and maximum 500; others maximum 200) and an opaque `cursor`; the response is `{"items": [...], "next_cursor": "..."}` with `next_cursor` null on the last page. A cursor is `base64url` (no padding) of the UTF-8 text `<start_at as UTC ISO 8601>|<tiebreaker>` where the tiebreaker is `practitioner_id` for slots and the booking `id` for bookings (reminders use `due_at` and the reminder `id`). A malformed cursor is 400. Client search (A-29) returns at most `limit` rows (default 20, maximum 20) and has no cursor.
- Common errors on every operation except A-01: 401 `unauthenticated`, 403 `forbidden`, 400 `validation-error`, 500 `internal-error`. Operations with an `{id}` add 404 `not-found`. A-18 and A-19 add 429 `rate-limited`.
- CORS preflight: an `OPTIONS` request from an origin listed in `CORS_ALLOWED_ORIGINS` is answered without authentication with a 2xx status and the headers `Access-Control-Allow-Origin` (that origin), `Access-Control-Allow-Methods` (`GET, POST, PUT, DELETE, OPTIONS`) and `Access-Control-Allow-Headers` (`Authorization, Content-Type`). Other origins get no CORS headers.

### 10.2 Operations

Roles: C client, P practitioner, F frontdesk, A admin. "Own" is defined in section 11.1.

| Id | Method and path | Roles | Request | Success | Operation-specific errors |
|----|-----------------|-------|---------|---------|---------------------------|
| A-01 | `GET /health` | public | none | 200 `{"status":"ok","db":"up"}`; the database check is `SELECT 1` with a 2 second timeout | 503 `{"status":"down","db":"down"}` |
| A-02 | `GET /api/v1/me` | all | none | 200 `{"sub","role","roles","email_verified","client_id","practitioner_id","location_id"}` (`role` effective role, `roles` the recognised roles in the token sorted alphabetically; ids null when not applicable; `location_id` for practitioner and frontdesk) | none |
| A-03 | `GET /locations` | all | none | 200 items `{id, name, time_zone, address_line}` | none |
| A-04 | `GET /locations/{id}` | all | none | 200 one location | 404 |
| A-05 | `POST /locations` | A | `{name, time_zone, address_line}` (limits in 8.3) | 201 location; header `Location` | 400 (unknown time zone), 409 `duplicate` (name) |
| A-06 | `GET /rooms` | all | optional `location_id` | 200 items `{id, location_id, name}` | none |
| A-07 | `POST /rooms` | A | `{location_id, name}` | 201 room | 400 (unknown location), 409 `duplicate` |
| A-08 | `GET /services` | all | none | 200 items `{id, name, duration_minutes, buffer_minutes, price_cents, currency}` | none |
| A-09 | `POST /services` | A | `{name, duration_minutes, buffer_minutes (default 0), price_cents}` | 201 service | 409 `duplicate` |
| A-10 | `GET /practitioners` | all | optional `location_id`, `service_id` | 200 items `{id, location_id, display_name, default_room_id, service_ids}` (never `keycloak_sub`) | none |
| A-11 | `GET /practitioners/{id}` | all | none | 200 one practitioner | 404 |
| A-12 | `POST /practitioners` | A | `{location_id, display_name, default_room_id, service_ids (at least 1), keycloak_sub (optional uuid)}` | 201 practitioner | 400 (room not in that location, unknown service), 409 `duplicate` (`keycloak_sub`) |
| A-13 | `GET /practitioners/{id}/working-hours` | A; P own; F own location | none | 200 `{"items":[{"iso_weekday","start_local","end_local"}]}` ordered by weekday | 404 |
| A-14 | `PUT /practitioners/{id}/working-hours` | A | `{"items":[...]}` 0 to 7 entries, unique weekdays, `start_local` before `end_local` | 200 the stored list; the old list is replaced in one transaction | 404 |
| A-15 | `GET /practitioners/{id}/exceptions` | A; P own; F own location | required `from`, `to` (local dates, at most 92 days apart) | 200 items `{id, local_date, kind, start_local, end_local, note}` | 404 |
| A-16 | `POST /practitioners/{id}/exceptions` | A; P own | `{local_date, kind, start_local, end_local, note}` (rules in 8.3; `local_date` not before today in the location's zone) | 201 the exception plus `"conflicts": [booking ids]`: bookings of that practitioner with effective status `held` or `confirmed` whose `[start_at, end_at)` overlaps the exception's UTC interval (a whole-day exception covers the local day) | 404 |
| A-17 | `DELETE /practitioners/{id}/exceptions/{exception_id}` | A; P own | none | 204 | 404 |
| A-18 | `GET /slots` | C, F, A | required `service_id`, `date_from`, `date_to` (local dates; at most 31 days inclusive; `date_from` not after `date_to`); optional `location_id`, `practitioner_id`, `tz`, `limit`, `cursor` | 200 paged items (10.4) | 400 (range too large, practitioner and location disagree), 429 |
| A-19 | `POST /bookings` | C, F, A | `{service_id, practitioner_id, start_at, client_id (F and A only, required), room_id (F and A only, optional)}` | 201 booking (status `held`) | 403 `email-not-verified`, 404, 409 `slot-taken`, `client-overlap`, `hold-limit`, 422 `outside-hours`, `too-soon`, 429 |
| A-20 | `GET /bookings` | C own; P own; F own location; A all | optional `status` (comma list of statuses), `from`, `to` (instants; filter `start_at` from inclusive to exclusive), `client_id`, `practitioner_id`, `location_id`, `tz`, `limit`, `cursor`; ordered by `start_at` then `id` | 200 paged items (10.4). Filters are combined with the caller's scope, so a foreign id gives an empty list | none |
| A-21 | `GET /bookings/{id}` | as A-20 | optional `tz` | 200 one booking | 404 |
| A-22 | `POST /bookings/{id}/confirm` | booking's C; F; A | none | 200 booking (`confirmed`) | 404, 409 `invalid-transition`, 410 `hold-expired` |
| A-23 | `POST /bookings/{id}/cancel` | booking's C; F; A | none | 200 booking (`cancelled`, `late` set) | 404, 409 `invalid-transition` |
| A-24 | `POST /bookings/{id}/reschedule` | booking's C; F; A | `{start_at}` | 200 booking | 404, 409 `invalid-transition`, `too-late`, `slot-taken`, `client-overlap`, 422 `outside-hours`, `too-soon` |
| A-25 | `POST /bookings/{id}/complete` | booking's P; F; A | none | 200 booking (`completed`) | 404, 409 `invalid-transition`, `too-early` |
| A-26 | `POST /bookings/{id}/no-show` | booking's P; F; A | none | 200 booking (`no_show`) | 404, 409 `invalid-transition`, `too-early` |
| A-27 | `PUT /bookings/{id}/note` | booking's P; A | `{"note": "<0 to 1000 characters>"}` (empty string clears) | 200 booking including the note | 404, 409 `invalid-transition` (status `held`, `cancelled` or `expired`) |
| A-28 | `GET /calendar` | P own practitioner only; F own location; A | `view` (`day` or `week`), `date` (local date), exactly one of `practitioner_id`, `room_id`, `location_id`; optional `tz` | 200 `{"view","date_from","date_to","time_zone","days":[{"date","items":[...]}]}` with booking items as in 10.4 | 400 (not exactly one resource), 404 |
| A-29 | `GET /clients` | F, A | required `q` (at least 2 characters; case-insensitive prefix of `full_name`), `limit` (default 20, maximum 20) | 200 items `{id, full_name, email, phone}` ordered by `full_name` then `id` | none |
| A-30 | `POST /clients` | F, A | `{full_name, email (optional), phone (optional), keycloak_sub (optional, A only)}`; `email` contains one `@` with text on both sides; `phone` matches `^\+?[0-9 ()-]{6,30}$` | 201 client | 409 `duplicate` (`keycloak_sub`) |
| A-31 | `GET /reminders` | A | optional `status`, `limit`, `cursor`; ordered by `due_at` then `id` | 200 paged items `{id, booking_id, kind, due_at, status, sent_at, attempts}` | none |

Scoping and denial rules (D-09):
- A role not listed for an operation gets 403 `forbidden` before anything is read.
- A listed role that may not see the row gets 404 `not-found`: a client reading another client's booking; a practitioner asking for another practitioner's calendar, bookings, hours or exceptions; a frontdesk user using a practitioner, room, booking or location outside the assigned location.
- A-28 for a practitioner: `practitioner_id` equal to the own id is allowed; another practitioner id gives 404; `room_id` or `location_id` gives 403.

### 10.3 Problem types

Every error body is `application/problem+json` (RFC 9457) with fields `type`, `title`, `status`, `detail` (one sentence, no internal details), `instance` (the request path) and `trace_id` (the `X-Request-Id` value). A validation error adds `errors`: a list of `{"field": "<name>", "message": "<text>"}`. A 401 adds `WWW-Authenticate: Bearer`. A 429 adds `Retry-After` (whole seconds, at least 1). The `type` is `urn:lumen:problem:<slug>`.

| Slug | Status | Title | When |
|------|--------|-------|------|
| `unauthenticated` | 401 | Authentication required | Missing, malformed, expired or wrongly signed token; wrong issuer or audience |
| `forbidden` | 403 | Forbidden | Role not allowed; token without a client or practitioner row for the operation; token without any of the four roles |
| `email-not-verified` | 403 | Email address not verified | A-19 by a client whose `email_verified` is not true |
| `not-found` | 404 | Not found | Unknown id, or an id the caller may not see |
| `validation-error` | 400 | Request validation failed | Any malformed request (types, limits, unknown fields, bad dates, unknown `tz`, bad cursor) |
| `payload-too-large` | 413 | Request body too large | Body above 16 KiB |
| `duplicate` | 409 | Duplicate value | Unique value already present |
| `slot-taken` | 409 | Slot is no longer available | Constraint `booking_practitioner_no_overlap` or `booking_room_no_overlap` |
| `client-overlap` | 409 | Client already has a booking at this time | Constraint `booking_client_no_overlap` |
| `hold-limit` | 409 | Too many active holds | The client already has 3 active holds |
| `invalid-transition` | 409 | Transition not allowed in this status | Section 9.2 |
| `too-late` | 409 | Too late to reschedule online | A client reschedules less than 24 hours before the start |
| `too-early` | 409 | Too early for this action | `complete` before `end_at`; `no-show` before `start_at` |
| `hold-expired` | 410 | Hold expired | `confirm` after `hold_expires_at` |
| `outside-hours` | 422 | Outside working hours | Start not inside the day windows (including a nonexistent local time) |
| `too-soon` | 422 | Start is less than 60 minutes ahead | Notice rule |
| `rate-limited` | 429 | Too many requests | Section 11.3 |
| `internal-error` | 500 | Internal error | Anything unexpected; the body never contains a stack trace or SQL |

Example (the loser of a race):

```json
{
  "type": "urn:lumen:problem:slot-taken",
  "title": "Slot is no longer available",
  "status": 409,
  "detail": "Another booking already uses this practitioner or room at that time.",
  "instance": "/api/v1/bookings",
  "trace_id": "4c9d6e1a-5a53-4c2d-8d1b-7c1e0f2f9a10"
}
```

### 10.4 Representations

**Slot item** (A-18):

```json
{
  "practitioner_id": 4,
  "practitioner_name": "Daniel Murphy",
  "location_id": 2,
  "room_id": 6,
  "start_at": "2027-03-29T08:00:00Z",
  "end_at": "2027-03-29T08:45:00Z",
  "blocked_until": "2027-03-29T09:00:00Z",
  "start_local": "2027-03-29T09:00:00+01:00",
  "local_time_zone": "Europe/Dublin"
}
```

**Booking** (A-19 to A-27, items of A-20 and A-28; `practitioner_note` is present only for the practitioner of the booking and for admin, and absent otherwise; `hold_expires_at` only while the effective status is `held`; `client` shows `email` and `phone` to frontdesk and admin only):

```json
{
  "id": "2f6c5a0e-8f55-4c53-9a39-5d3a1d7f0c11",
  "status": "held",
  "client": { "id": "c0000000-0000-4000-8000-000000000001", "full_name": "Sofia Almeida" },
  "practitioner": { "id": 4, "display_name": "Daniel Murphy" },
  "room": { "id": 6, "name": "Room 1" },
  "service": { "id": 2, "name": "Physio follow-up", "duration_minutes": 45, "buffer_minutes": 15 },
  "location_id": 2,
  "start_at": "2027-03-29T08:00:00Z",
  "end_at": "2027-03-29T08:45:00Z",
  "blocked_until": "2027-03-29T09:00:00Z",
  "start_local": "2027-03-29T09:00:00+01:00",
  "local_time_zone": "Europe/Dublin",
  "price_cents": 6000,
  "currency": "EUR",
  "late": false,
  "hold_expires_at": "2027-03-01T10:10:00Z"
}
```

**Calendar day** (inside A-28): `{"date": "2027-03-29", "items": [<booking>, ...]}`.

**Exception creation response** (A-16): the exception fields plus `conflicts`:

```json
{
  "id": 1,
  "local_date": "2027-03-26",
  "kind": "time_off",
  "start_local": "13:00",
  "end_local": "17:00",
  "note": null,
  "conflicts": ["2f6c5a0e-8f55-4c53-9a39-5d3a1d7f0c11"]
}
```

## 11. Security and identity

### 11.1 Roles and operations

Own, per role: a client owns bookings with `client_id` of the row whose `keycloak_sub` equals the token `sub`; a practitioner owns the practitioner row with that `sub` and the bookings of that practitioner; a frontdesk user owns the location in `frontdesk_assignment`; admin owns everything. "-" means 403.

| Operation group | Client | Practitioner | Frontdesk | Admin |
|-----------------|--------|--------------|-----------|-------|
| A-02, A-03, A-04, A-06, A-08, A-10, A-11 (read reference data) | yes | yes | yes | yes |
| A-05, A-07, A-09, A-12 (create reference data) | - | - | - | yes |
| A-13, A-15 (read hours, exceptions) | - | own | own location | yes |
| A-14 (replace hours) | - | - | - | yes |
| A-16, A-17 (exceptions) | - | own | - | yes |
| A-18 (slots) | yes | - | yes | yes |
| A-19 (hold) | own client row | - | own location, any client | yes |
| A-20, A-21 (read bookings) | own | own | own location | yes |
| A-22, A-23, A-24 (confirm, cancel, reschedule) | own booking (reschedule only 24 h or more before the start) | - | own location | yes |
| A-25, A-26 (complete, no-show) | - | own booking | own location | yes |
| A-27 (note) | - | own booking | - | yes |
| A-28 (calendar) | - | own practitioner only | own location | yes |
| A-29, A-30 (clients) | - | - | yes (A-30 without `keycloak_sub`) | yes |
| A-31 (reminders) | - | - | - | yes |

### 11.2 Identity design

**Diagram: login and token use** (sequence):

```mermaid
sequenceDiagram
    participant U as Script or browser
    participant K as Keycloak (8180)
    participant A as API (8120)
    participant D as PostgreSQL
    U->>K: token request (password grant for scripts, authorization code with PKCE for a browser)
    K-->>U: access token (RS256, 300 s, aud lumen-api, realm_access.roles)
    U->>A: GET /api/v1/bookings with Authorization Bearer
    A->>K: fetch signing keys (cached, refresh once a minute on unknown kid)
    A->>A: check signature, iss, aud, exp, role
    A->>D: SELECT as lumen_app, scoped by the caller
    D-->>A: rows
    A-->>U: 200 JSON
```

Token rules (the `auth` component):
- Algorithm RS256 only; any other `alg` (including `none` and HS256) is 401. Signing keys come from `OIDC_JWKS_URL` (stack A: `OIDC_METADATA_URL`), cached for 10 minutes and refetched at most once per minute when a `kid` is unknown.
- `iss` must equal `OIDC_ISSUER` exactly; `aud` must contain `OIDC_AUDIENCE`; `exp` must be in the future with 30 seconds of clock skew allowed; `sub` must be a UUID.
- Roles are read from `realm_access.roles`; only `client`, `practitioner`, `frontdesk`, `admin` count; the effective role follows D-19.
- Role to data: client to the `client` row by `sub`; practitioner to the `practitioner` row by `sub`; frontdesk to `frontdesk_assignment` by `sub`. A missing row is 403 `forbidden`. `email_verified` is read from the token for A-19.
- The API never issues tokens and never stores passwords. Keycloak settings that matter are in 6.7 (access token 300 seconds, brute-force protection, registration off).

### 11.3 Rate limiting

| Group | Operation | Limit (default; environment variable) |
|-------|-----------|----------------------------------------|
| search | A-18 | 20 requests in any 10-second window per `sub` (`RATE_LIMIT_SEARCH_PER_10S`) |
| hold | A-19 | 10 requests in any 10-second window per `sub` (`RATE_LIMIT_HOLD_PER_10S`) |

Algorithm: per `sub` and group keep the timestamps of the accepted requests of the last 10 seconds; a new request with the limit already reached is rejected with 429 `rate-limited` and `Retry-After` = whole seconds until the oldest stored timestamp is 10 seconds old, rounded up, at least 1. Every request that passes authentication counts, including requests that later fail validation; unauthenticated requests are not counted. State is in memory (one API instance).

### 11.4 Threats and controls

| Threat | Where it applies | Control | Proof |
|--------|------------------|---------|-------|
| API1 Broken object level authorization | `/bookings/{id}`, `/calendar`, hours, exceptions | Every query is scoped by the caller (10.2 scoping rules); 404 for rows not visible | AT-41, AT-42 |
| API2 Broken authentication | Every operation | Token rules of 11.2; verified e-mail for client holds; Keycloak brute-force protection and 300-second tokens | AT-30, AT-40 |
| API3 Broken object property level authorization | Create requests, notes | Strict request DTOs reject unknown fields; separate response shapes per role; note only for practitioner and admin | AT-41, AT-43 |
| API4 Unrestricted resource consumption | Slot search, holds | At most 31 days per search, page limits (10.1), 3 active holds per client, rate limits (11.3), body limit 16 KiB | AT-08, AT-26, AT-44 |
| API5 Broken function level authorization | `complete`, `no-show`, reference writes | Role matrix 11.1, deny by default: a route without an allow rule is 403 | AT-41 |
| API6 Unrestricted access to sensitive business flows | A bot holding all prime slots | Hold expiry 10 minutes, 3 holds per client, rate limit, 60-minute notice. A CAPTCHA is out of scope | AT-26, AT-44 |
| API8 Security misconfiguration | CORS, containers, defaults | CORS allows only `CORS_ALLOWED_ORIGINS`, methods GET, POST, PUT, DELETE, OPTIONS, headers `Authorization` and `Content-Type`, no credentials; no debug or documentation route in the image; non-root containers; secrets only from the environment; Keycloak admin password from `.env` | AT-50 |
| Race condition (double booking) | Concurrent holds and reschedules | Exclusion constraints (8.4), lazy expiry in the transaction | AT-11, AT-12, AT-13 |
| Duplicate reminders | Two workers | `FOR UPDATE SKIP LOCKED`, `dedupe_key` unique, exclusive file create | AT-34, AT-35 |
| SQL injection | Every query | Parameterised statements only; `lumen_app` has no DDL rights | AT-46 |
| Personal data in logs and reminders | Logs, sink files | Structured log fields of 11.5 only; reminder message without service, practitioner name or note | N-07, AT-43 |
| Time zone errors corrupting data | Every conversion | Instants in UTC, one `time_zones` module, DST tests | AT-33 |
| Secrets in git | Repository | `.gitignore`, only `.env.example` committed | N-06 |

### 11.5 Logging and secrets

- One JSON line per request on standard output with exactly these fields: `ts` (UTC ISO 8601), `level`, `msg`, `request_id`, `method`, `route` (the route template such as `/api/v1/bookings/{id}`, never the real path or query string), `status`, `duration_ms`, `sub` (when authenticated), `role`. Worker lines: `ts`, `level`, `msg`, `reminder_id` or `booking_id`.
- Never logged: request or response bodies, notes, e-mail addresses, phone numbers, names, tokens, passwords, SQL text.
- Secrets exist only in `.env` (ignored by git) and in the Keycloak realm file, whose passwords are disposable fakes by design.
- Debug logging (`LOG_LEVEL=debug`) must not add any field from the "never logged" list.

## 12. Sprint plan

Total 48 hours: weeks 1 to 4, 12 hours each. Each step has an hour estimate; the steps of a week add up to 12. Every exit criterion is a runnable check from section 13. A week starts only when the previous exit criteria pass.

| Week | Phase | Requirements done | Dependency |
|------|-------|-------------------|------------|
| 1 | Walking skeleton and reference data | R-01, R-17, R-18 (reference rows), R-21 (base), R-25 | none |
| 2 | Availability and slots | R-02, R-03, R-12 (slot formatting), R-13, N-01 | week 1 (tables, auth, problems) |
| 3 | Booking safely | R-04 to R-12, R-18, R-19, R-20, R-21, R-22, R-24, N-02, N-03 | week 2 (`availability_engine` validates starts) |
| 4 | Reminders, calendar, hardening, demo | R-14, R-15, R-16, R-23, R-26, N-04 to N-07 | week 3 (confirmed bookings exist) |

### Week 1: walking skeleton (12 h)

| Step | Hours | Deliverable |
|------|-------|-------------|
| 1.1 | 1.0 | Install the tools and the stack of your choice (6.1, 6.2); every check command prints the expected output |
| 1.2 | 3.0 | Project folder, `.gitignore`, `.env.example`, `.env`, `docker-compose.yml`, `db/schema.sql` (8.3, 8.4) and `db/seed.sql` (8.5); `docker compose up -d --wait db` (Keycloak starts in step 1.3, once its realm file exists); the count of 6.8 step 5 |
| 1.3 | 1.5 | `keycloak/realm-lumen.json` (6.7); `docker compose up -d --wait keycloak`; fetch tokens for all 8 users; claims check of 6.8 step 4; write `scripts/call.ps1` or `scripts/call.sh` (13.3) |
| 1.4 | 3.0 | API skeleton: settings from the environment, JSON logging (11.5), `X-Request-Id`, headers of 10.1, problem details of 10.3, A-01, `auth` (11.2), A-02 |
| 1.5 | 2.5 | A-03 to A-12 with the role checks of 11.1 |
| 1.6 | 1.0 | `api/Dockerfile` and `.dockerignore` (7.3), services `api` and `worker` (the worker logs one line `worker started` and sleeps); cleanup proof (6.8 step 7) |

Exit criteria: (1) `docker compose up -d --build --wait`, then `GET /health` returns `{"status":"ok","db":"up"}` within 60 seconds; (2) tests AT-01, AT-02, AT-40 (a) to (f), AT-41 (sofia `POST /locations` is 403), AT-45 (401, 403, 404, 400 rows) pass; (3) AT-49 passes.

### Week 2: availability and slots (12 h)

| Step | Hours | Deliverable |
|------|-------|-------------|
| 2.1 | 2.5 | `time_zones` (9.8, D-14) with unit tests V-DST-1 to V-DST-4 |
| 2.2 | 3.5 | `availability_engine` (9.1) with unit tests: the worked example (AT-07), AT-04, AT-05, AT-06, AT-09 as pure-function cases |
| 2.3 | 2.0 | A-13 to A-17 (A-16 returns `"conflicts": []` until week 4 step 4.6) |
| 2.4 | 2.0 | A-18 with paging, `tz`, range check |
| 2.5 | 1.5 | `db/seed_load.sql` (8.6); run it; measure N-01 (13.5) |
| 2.6 | 0.5 | Write the measured p95 into `docs/as-built.md` |

Exit criteria: unit tests pass; AT-04 to AT-10 and AT-33 pass; N-01 p95 below 300 ms with the numbers written down.

### Week 3: booking safely (12 h)

| Step | Hours | Deliverable |
|------|-------|-------------|
| 3.1 | 3.0 | A-19 exactly as 9.3, constraint mapping, `hold` events |
| 3.2 | 2.5 | A-22, A-23, A-25, A-26 with the lifecycle table of 9.2 (no reminders yet) |
| 3.3 | 1.5 | A-24 (9.4) |
| 3.4 | 2.0 | A-20, A-21, A-27 and the per-role booking representation (10.4) |
| 3.5 | 1.0 | `rate_limiter` (11.3) |
| 3.6 | 2.0 | A-29, A-30; the race script of 13.5; measure N-02 and N-03 |

Exit criteria: AT-03, AT-11 to AT-32, AT-41 to AT-46 and AT-48 pass, except the `/calendar` assertions of AT-41 and AT-42, which are checked in week 4 (A-28 does not exist yet); N-02 p95 below 150 ms; N-03 prints `1 success, 199 conflicts, 0 errors`.

### Week 4: reminders, calendar, hardening, demo (12 h)

| Step | Hours | Deliverable |
|------|-------|-------------|
| 4.1 | 1.5 | `reminder_planner` (9.6) with unit tests V-REM-1 to V-REM-9 |
| 4.2 | 1.0 | Reminder rows written at confirm, reschedule and cancel (9.6) |
| 4.3 | 2.5 | `reminder_loop` and `hold_reaper` in `worker` mode (9.6) |
| 4.4 | 1.0 | Two-worker test (AT-34), timeliness (AT-35), sink idempotence (AT-36) |
| 4.5 | 1.5 | A-28 (9.7) and A-31 |
| 4.6 | 1.0 | Conflicts list of A-16 (R-23) |
| 4.7 | 1.5 | CORS and headers (R-26), N-07 log check, the Proof column of the threat table (11.4) written into `docs/as-built.md` with your real test names |
| 4.8 | 2.0 | README, `docs/openapi.yaml`, `docs/as-built.md`, the demo run of 13.3, cleanup proof |

Exit criteria: AT-34 to AT-39, AT-47, AT-50 and the `/calendar` assertions of AT-41 and AT-42 pass; N-04 to N-07 pass; the demo script of 13.3 runs in under 10 minutes; at least 20 automated tests pass in one run.

**Cut line** if you are behind at the end of week 3: drop A-31 first, then the `week` view of A-28 (keep `day`), then R-23. Never cut R-04 to R-09, R-13, R-14, R-17 or R-18.

## 13. Verification

### 13.1 Acceptance tests

"auto" means an automated test with that id in its name must exist; "manual" means you perform it by hand and note the result in `docs/as-built.md`. All tests use the seed of 8.5 and (where stated) the load data of 8.6.

Fixtures used by many tests:
- Tokens: one per seeded user (6.8 step 3).
- The suite starts on a freshly created database (`docker compose down -v`, then `up`, then `seed_load.sql` of 8.6 where a test says it needs the load data); tests such as AT-01 expect ids that only a fresh database gives.
- Rate limits: the suite runs with `RATE_LIMIT_HOLD_PER_10S=1000` and `RATE_LIMIT_SEARCH_PER_10S=1000` (6.4) except AT-44, which needs the defaults 10 and 20: run AT-44 last, after restarting the `api` with the defaults.
- `LC(n)` is the id of the client named `Load Client <n left-padded to 4 digits>` (8.6); tests read it from `GET /clients?q=Load Client` as Aoife or Rui.
- "Today" in fixtures is the current date in Dublin. `FW-Mon` is the first Monday on or after (today + 700 days); `FW-Tue` to `FW-Sun` are the following days. The load data ends no later than 606 days ahead, so the far week is empty of bookings. Unless a test says otherwise it uses practitioner 4 (Dublin), service 2 and local times between 09:00 and 16:00. `FW2` is the week starting 7 days after `FW-Mon` (N-02 measurement); `FW3` starts 14 days after `FW-Mon`.
- `FP` is a fixture practitioner created once by the test setup through A-12 as Rui: `{"location_id":2,"display_name":"Fixture Practitioner","default_room_id":10,"service_ids":[1,2]}` with working hours Monday to Friday 09:00 to 17:00 (A-14). It never has seeded bookings, so tests that need a booking close to now (hours, not days, ahead) use `FP` and insert fixture rows directly.
- Fixture rows are inserted with the owner account (test variables of 7.3). Each test removes what it created: it cancels its bookings and deletes its exceptions (A-17).

| Id | Req | Given / When / Then | Type |
|----|-----|---------------------|------|
| AT-01 | R-01 | Given Rui's token, when `POST /locations` with `{"name":"Porto","time_zone":"Europe/Lisbon","address_line":"Rua de Santa Catarina 50, Porto"}`, then 201 with `id` 4 and header `Location: /api/v1/locations/4`, and `GET /locations` returns 4 items. The same request with Sofia's token is 403 `forbidden`; repeated with Rui's token it is 409 `duplicate`; with `time_zone` `Mars/Olympus` it is 400 with an error for field `time_zone` | auto |
| AT-02 | R-01 | `GET /practitioners?service_id=3` returns exactly the practitioners with ids 3, 5, 8; `service_id=4` returns 2, 6, 9; `location_id=3` returns 7, 8, 9; no item has a `keycloak_sub` key; the name `João Costa` (id 2) is returned unchanged by `GET /practitioners/2` | auto |
| AT-03 | R-01 | Given Sofia's hold of practitioner 4, service 2 at `FW-Mon` 10:00 Dublin local, then `end_at` is 45 minutes and `blocked_until` is 60 minutes after `start_at` | auto |
| AT-04 | R-02 | Given a whole-day `time_off` for practitioner 4 on `FW-Fri`, `GET /slots` for that date returns no items, and for `FW-Thu` returns items | auto |
| AT-05 | R-02 | Given an `extra_hours` exception on `FW-Sun` 10:00 to 12:00, slots for `FW-Sun` (service 2) start at local 10:00, 10:15, 10:30, 10:45, 11:00, 11:15 (6 slots) | auto |
| AT-06 | R-02 | Given a `time_off` on `FW-Mon` 12:00 to 14:00, slots for `FW-Mon` include 11:15 and 14:00 and none of 11:30 to 13:45 | auto |
| AT-07 | R-03 | The worked example of 9.1 (fixed date 2027-03-29, one booking at 10:00 local) returns 23 slots, the first with `start_at` 2027-03-29T08:00:00Z and `start_local` `2027-03-29T09:00:00+01:00`, and no start between 09:15 and 10:45 | auto (unit) |
| AT-08 | R-03 | `date_from` 2027-01-01 and `date_to` 2027-02-01 (32 days) is 400 with an error for `date_to`; 2027-01-01 to 2027-01-31 (31 days) is 200 | auto |
| AT-09 | R-03 | Pure function, window 09:00 to 17:00 Dublin, no bookings: with `now` 2027-03-29T07:30:00Z the first slot is 2027-03-29T08:30:00Z (exactly 60 minutes ahead is allowed); with `now` 2027-03-29T07:30:01Z the first slot is 2027-03-29T08:45:00Z | auto (unit) |
| AT-10 | R-03 | `GET /slots` for practitioner 4, `FW-Mon` to `FW-Fri`, `limit=10`: page 1 has 10 items and a `next_cursor`; following cursors until null yields the same list, in the same order and without duplicates, as one request with `limit=500`; the cursor `abc` is 400 | auto |
| AT-11 | R-04 | The race of 13.5: 200 simultaneous holds for one slot give 1 response 201, 199 responses 409 `slot-taken`, 0 other. The query `SELECT conname FROM pg_constraint WHERE conname = 'booking_practitioner_no_overlap'` returns one row | auto |
| AT-12 | R-05 | Given Aoife's token and the clients LC(0501) and LC(0502): hold practitioner 4, `room_id` 6, client LC(0501) at `FW-Tue` 09:00 is 201; hold practitioner 5, `room_id` 6, client LC(0502), same time is 409 `slot-taken`; practitioner 5 without `room_id` (default room 7), client LC(0502), is 201; `room_id` 11 (a Vancouver room) with practitioner 5 is 400 with an error for `room_id` | auto |
| AT-13 | R-06 | Sofia holds practitioner 4 at `FW-Wed` 10:00 (201); Sofia holds practitioner 5 at `FW-Wed` 10:30 is 409 `client-overlap` | auto |
| AT-14 | R-06 | Sofia holds practitioner 4 at `FW-Thu` 10:00 (ends 10:45, 201); Sofia holds practitioner 5 at `FW-Thu` 10:45 is 201 (a buffer does not block the client) | auto |
| AT-15 | R-07 | Sofia holds and confirms a slot, cancels it, then Liam holds the same slot: 201 | auto |
| AT-16 | R-08 | Sofia's hold returns 201, `status` `held` and `hold_expires_at` within 5 seconds of ten minutes after the request | auto |
| AT-17 | R-08 | Given Sofia's hold and the fixture `UPDATE booking SET hold_expires_at = now() - interval '1 second'`: `GET /slots` lists the slot again; `GET /bookings/{id}` shows `status` `expired`; `confirm` is 410 `hold-expired`; afterwards the database row has status `expired`, `hold_expires_at` NULL and one `expire` event | auto |
| AT-18 | R-08 | Same fixture, but without calling `confirm`: Liam's hold for the same slot is 201 and the old row is `expired` in the database | auto |
| AT-19 | R-08 | `confirm` on a cancelled booking is 409 `invalid-transition`; `complete` and `no-show` on a confirmed booking at `FW-Mon` are 409 `too-early`; `GET /bookings?status=held` does not list a hold whose expiry passed. Fixture: two confirmed bookings of `FP` whose `end_at` is 10 minutes in the past: Aoife's `complete` on the first is 200 `completed` with a `complete` event; Aoife's `no-show` on the second is 200 `no_show` with a `no_show` event; `cancel` on the first is then 409 `invalid-transition` | auto |
| AT-20 | R-08 | `confirm` twice: both 200; the table `booking_event` has exactly one `confirm` row for it | auto |
| AT-21 | R-09 | Sofia's confirmed booking at `FW-Mon` 10:00 is rescheduled to `FW-Tue` 10:00: 200 with the new `start_at`; Liam then holds `FW-Mon` 10:00: 201 | auto |
| AT-22 | R-09 | Sofia's confirmed booking A at `FW-Mon` 11:00, Liam's confirmed booking B at `FW-Tue` 11:00 (same practitioner); Sofia reschedules A to `FW-Tue` 11:00: 409 `slot-taken`; A still has its old `start_at` and `updated_at`, and has no `reschedule` event | auto |
| AT-23 | R-09 | Fixture: Sofia's confirmed booking of `FP` starting in 10 hours; Sofia's reschedule is 409 `too-late`; Aoife's reschedule of the same booking to a valid `FP` slot at least 2 hours ahead is 200 | auto |
| AT-24 | R-10 | Fixture: Sofia's confirmed booking of `FP` starting in 23 hours; Sofia cancels: 200, `status` `cancelled`, `late` true | auto |
| AT-25 | R-10 | Unit: `late(start 2027-03-29T08:00:00Z, now)` is false at 2027-03-28T07:59:59Z, false at 08:00:00Z, true at 08:00:01Z. API: a booking of practitioner 4 at `FW-Wed` 09:00 cancels with `late` false | auto |
| AT-26 | R-11 | Sofia holds 3 different valid slots (different days): 201, 201, 201; the fourth is 409 `hold-limit`; after cancelling one, the fourth is 201 | auto |
| AT-27 | R-11 | Given an `extra_hours` exception for `FP` today 00:00 to 23:59 (so working hours do not interfere), Sofia's hold with practitioner `FP` and `start_at` 30 minutes from now rounded up to the next 15-minute local mark is 422 `too-soon`. Run this test only when the Dublin local time is before 22:00 (otherwise the start would not fit the window and the answer would be `outside-hours`) | auto |
| AT-28 | R-11 | `start_at` at local 10:07 is 400 with an error for `start_at`; `FW-Mon` 18:00 local is 422 `outside-hours` | auto |
| AT-29 | R-11 | Practitioner 4 with service 3 (not offered) is 400 with an error for `service_id` | auto |
| AT-30 | R-11 | Vera's hold (valid body) is 403 `email-not-verified`; Aoife's hold for Vera's client id is 201 | auto |
| AT-31 | R-12 | Fixture row for practitioner 4, confirmed, `start_at` 2027-03-28T09:00:00Z (10:00 in Dublin on the clock-change day). `GET /bookings/{id}` as Rui returns `start_at` `2027-03-28T09:00:00Z`, `start_local` `2027-03-28T10:00:00+01:00`; with `tz=America/Vancouver` it returns `start_local` `2027-03-28T02:00:00-07:00` and `local_time_zone` `America/Vancouver`; `tz=Mars/Olympus` is 400. The column type of `booking.start_at` is `timestamp with time zone` | auto |
| AT-32 | R-12 | `start_at` without offset (`2027-03-29T09:00:00`) is 400. The same free instant sent once as `...Z` (201, then cancelled) and once with the offset `+05:30` gives the same `start_at` in the response | auto |
| AT-33 | R-13 | The four vectors V-DST-1 to V-DST-4 of 9.1 give exactly the listed instants | auto (unit) |
| AT-34 | R-14 | Given an empty `reminder` table and an empty `sink` folder (the test clears both with the owner account), `docker compose up -d --scale worker=2` and 100 seeded future confirmed bookings (the 100 earliest rows with `status = 'confirmed'` and `start_at > now()`) each with one `24h` and one `2h` reminder inserted with `due_at = now() - 1 second`: within 30 seconds `SELECT status, count(*) FROM reminder GROUP BY status` shows `sent` 200 and nothing else; the `sink` folder holds exactly 200 files whose names are the 200 reminder ids | auto |
| AT-35 | R-14 | 100 pending reminders with `due_at = now() + 10 seconds`: after 70 seconds all are `sent` and `sent_at - due_at` is between 0 and 60 seconds for every row (N-04) | auto |
| AT-36 | R-14 | Given a pending reminder R and a pre-created file `sink/<R>.json` containing `{"marker":"old"}`: after the worker runs, R is `sent` and the file still contains `"marker":"old"` | auto |
| AT-37 | R-14 | Fixture `held` bookings of `FP` with `hold_expires_at` in 10 minutes. Start 12:00 Dublin local two local days ahead: `confirm` creates `24h` due exactly `start_at - 24 hours` and `2h` due `start_at - 2 hours`, both `pending`. Start 10 hours ahead: only `2h`. Start 90 minutes ahead: none. Cancelling the first booking turns both rows into `cancelled`. Rescheduling a confirmed booking turns its pending rows into `cancelled` and adds new pending rows with recomputed `due_at`; rescheduling it back to the first start turns the first rows to `pending` again | auto |
| AT-38 | R-15 | The nine vectors V-REM-1 to V-REM-9 of 9.6 give exactly the listed `due_at` values or the stated absence | auto (unit) |
| AT-39 | R-16 | Given 20 confirmed bookings of practitioner 5 in `FW3` Monday to Friday at 09:00, 10:00, 11:00, 12:00 local (4 per day; created by Aoife with the clients LC(0301) to LC(0320); `RATE_LIMIT_HOLD_PER_10S=1000`): `GET /calendar?view=week&date=<FW3 Wednesday>&practitioner_id=5` as Aoife returns 7 days, 4 items on each of Monday to Friday with the local hours above, empty Saturday and Sunday, 20 items in total. As Daniel the same call is 404; with `location_id=2` it is 403; as Sofia it is 403 | auto |
| AT-40 | R-17 | (a) no header: 401 `unauthenticated` with `WWW-Authenticate: Bearer`; (b) `Bearer abc`: 401; (c) a valid token with its last character changed: 401; (d) a token from the `master` realm (client `admin-cli`, user `kcadmin`, password `kcadmin_local_only` at `http://localhost:8180/realms/master/protocol/openid-connect/token`): 401; (e) a token signed with HS256 and any secret: 401; (f) a valid token: 200 on `GET /api/v1/me`; (g) a valid token used 6 minutes after issue: 401 (manual) | auto (a to f), manual (g) |
| AT-41 | R-18 | Sofia: `GET` of Liam's booking 404; `POST /locations` 403; `GET /calendar` 403; `complete` of her own booking 403; `POST /bookings` with an extra field `status` 400; with `client_id` 400. Tiago (Lisbon front desk): `GET` of a Dublin booking 404 and a hold for practitioner 4 404 | auto |
| AT-42 | R-18 | Daniel: `GET /calendar?view=week&date=<FW-Mon>&practitioner_id=4` 200, with `practitioner_id=5` 404, with `location_id=2` 403; `GET /practitioners/5/working-hours` 404. Priya `PUT` of a note on Daniel's booking 404 | auto |
| AT-43 | R-19 | Daniel `PUT /bookings/{id}/note` with `TEST-NOTE-SECRET-123` on his own booking: 200 including `practitioner_note`. `GET` of the booking: Sofia, Aoife and Tiago get no `practitioner_note` key; Rui and Daniel get it; Priya gets 404; no sink file contains the text | auto |
| AT-44 | R-20 | With default limits, 12 `POST /bookings` with an empty body by Sofia within one second: the first 10 are 400, the 11th and 12th are 429 with `Retry-After` between 1 and 10; after waiting `Retry-After` plus 1 second the next call is 400. 25 `GET /slots` within one second: the last 5 are 429 | auto |
| AT-45 | R-21 | For each type of 10.3 trigger one response (401, 403, 403 `email-not-verified`, 404, 400, 413 with a 20 KiB body, 409 `duplicate`, `slot-taken`, `client-overlap`, `hold-limit`, `invalid-transition`, `too-late`, `too-early`, 410, 422 `outside-hours`, `too-soon`, 429) and assert: `Content-Type` `application/problem+json`, `type` `urn:lumen:problem:<slug>`, `status` equal to the HTTP status, `trace_id` equal to the `X-Request-Id` header. 500 `internal-error`: run `docker compose stop db`, call `GET /api/v1/locations`: the body has `type` `urn:lumen:problem:internal-error` and contains neither `postgres` nor `Exception` nor `Traceback`; then `docker compose start db` | auto (500 manual) |
| AT-46 | R-22 | Aoife `POST /clients` with `{"full_name":"Walk In One","phone":"+351 910 000 001"}`: 201. `GET /clients?q=walk` includes it. A hold with its `client_id` is 201. Sofia `GET /clients?q=walk` is 403. `GET /clients?q=x'; DROP TABLE booking; --` as Aoife is 200 with an empty list, and `SELECT count(*) FROM booking` still succeeds afterwards | auto |
| AT-47 | R-23 | Given a confirmed booking of practitioner 4 on `FW3` Friday at 14:00 local (made by Aoife for LC(0321)): Daniel `POST /practitioners/4/exceptions` `{"local_date":"<FW3 Friday>","kind":"time_off","start_local":"13:00","end_local":"17:00"}` is 201 and `conflicts` equals that booking id; the same call for `FW3` Thursday (no bookings) returns `"conflicts": []` | auto |
| AT-48 | R-24 | After hold, confirm, reschedule, cancel by Sofia: `SELECT action, to_status, actor_role FROM booking_event WHERE booking_id = '<id>' ORDER BY id` returns `hold/held/client`, `confirm/confirmed/client`, `reschedule/confirmed/client`, `cancel/cancelled/client`. Connected as `lumen_app`, `UPDATE booking_event SET detail = 'x'` fails with `permission denied` | auto |
| AT-49 | R-25 | On a machine with the images already pulled and built: `docker compose up -d --build --wait` then polling `/health` reaches `"status":"ok"` within 60 seconds; after `docker compose down -v --remove-orphans` the three filter commands of 6.8 step 7 print only their header | manual |
| AT-50 | R-26 | `OPTIONS /api/v1/bookings` with `Origin: http://localhost:5173` and `Access-Control-Request-Method: POST` is a 2xx response with `Access-Control-Allow-Origin: http://localhost:5173` and no authentication needed; with `Origin: http://evil.example` the response has no `Access-Control-Allow-Origin`. Every response of A-03 has `Cache-Control: no-store` and `X-Content-Type-Options: nosniff` | auto |

### 13.2 Traceability matrix

| Req | Stories | Operations | Entities | Tests | Week |
|-----|---------|------------|----------|-------|------|
| R-01 | S-09 | A-03 to A-12 | `location`, `room`, `service`, `practitioner`, `practitioner_service` | AT-01, AT-02, AT-03 | 1 (AT-03: 3) |
| R-02 | S-07 | A-13 to A-17 | `working_hours`, `availability_exception` | AT-04, AT-05, AT-06 | 2 |
| R-03 | S-01 | A-18 | `practitioner`, `working_hours`, `availability_exception`, `booking` | AT-07, AT-08, AT-09, AT-10 | 2 |
| R-04 | S-02, S-05 | A-19 | `booking` | AT-11 | 3 |
| R-05 | S-05 | A-19 | `booking`, `room` | AT-12 | 3 |
| R-06 | S-02 | A-19 | `booking`, `client` | AT-13, AT-14 | 3 |
| R-07 | S-03 | A-19, A-23 | `booking` | AT-15 | 3 |
| R-08 | S-02 | A-19, A-22, A-23, A-25, A-26 | `booking`, `booking_event` | AT-16 to AT-20 | 3 |
| R-09 | S-03 | A-24 | `booking` | AT-21, AT-22, AT-23 | 3 |
| R-10 | S-03 | A-23 | `booking` | AT-24, AT-25 | 3 |
| R-11 | S-01, S-02 | A-19 | `booking`, `practitioner_service`, `working_hours`, `client` | AT-26 to AT-30 | 3 |
| R-12 | S-01 | A-18, A-19, A-21 | every `timestamptz` column | AT-31, AT-32 | 2 and 3 |
| R-13 | S-01, S-08 | none (pure functions) | none | AT-33 | 2 |
| R-14 | S-08 | A-22, A-23, A-24, A-31 | `reminder`, `booking` | AT-34 to AT-37 | 4 |
| R-15 | S-08 | none (pure function) | `reminder` | AT-38 | 4 |
| R-16 | S-06 | A-28 | `booking`, `practitioner`, `room`, `location` | AT-39 | 4 |
| R-17 | S-01 to S-10 | all | none | AT-40 | 1 |
| R-18 | S-04, S-05, S-10 | all | `client`, `practitioner`, `frontdesk_assignment` | AT-41, AT-42 | 1 and 3 |
| R-19 | S-10 | A-21, A-27 | `booking` | AT-43 | 3 |
| R-20 | S-02 | A-18, A-19 | none | AT-44 | 3 |
| R-21 | S-01 to S-10 | all | none | AT-45 | 1 and 3 |
| R-22 | S-05 | A-19, A-29, A-30 | `client` | AT-46 | 3 |
| R-23 | S-04 | A-16 | `availability_exception`, `booking` | AT-47 | 4 |
| R-24 | S-02, S-03 | A-19, A-22 to A-27 | `booking_event` | AT-48 | 3 |
| R-25 | S-01 to S-10 | A-01 | none | AT-49 | 1 |
| R-26 | S-01 to S-10 | all | none | AT-50 | 4 |

Story coverage: S-01 R-03, R-12, R-13; S-02 R-04, R-06, R-08, R-11, R-20; S-03 R-07, R-09, R-10; S-04 R-23; S-05 R-04, R-05, R-22; S-06 R-16; S-07 R-02; S-08 R-14, R-15; S-09 R-01; S-10 R-19.

### 13.3 Demo script

Prepare once: week 4 finished; `.env` as in 6.4; `docker compose up -d --build --wait`; run `db/seed_load.sql` (8.6). Create the helper script that gets a token for a user and sends one request.

`scripts/call.ps1` (Windows PowerShell; usage `.\scripts\call.ps1 sofia GET "/api/v1/me"` or with a body file `.\scripts\call.ps1 sofia POST "/api/v1/bookings" body.json`):

```powershell
param([string]$User, [string]$Method, [string]$Path, [string]$BodyFile = "")
$tokenUrl = "http://localhost:8180/realms/lumen/protocol/openid-connect/token"
$form = "grant_type=password&client_id=lumen-smoke&username=$User&password=$User-local-fake"
$token = (curl.exe -s -d $form $tokenUrl | ConvertFrom-Json).access_token
$curlArgs = @("-s", "-i", "-X", $Method, "-H", "Authorization: Bearer $token", "http://127.0.0.1:8120$Path")
if ($BodyFile) { $curlArgs += @("-H", "Content-Type: application/json", "--data-binary", "@$BodyFile") }
& curl.exe @curlArgs
```

`scripts/call.sh` (macOS and Linux; usage `bash scripts/call.sh sofia GET "/api/v1/me"`):

```bash
#!/usr/bin/env bash
set -euo pipefail
user="$1"; method="$2"; path="$3"; body_file="${4:-}"
token=$(curl -s -d "grant_type=password&client_id=lumen-smoke&username=${user}&password=${user}-local-fake" \
  http://localhost:8180/realms/lumen/protocol/openid-connect/token | python3 -c "import sys,json; print(json.load(sys.stdin)['access_token'])")
args=(-s -i -X "$method" -H "Authorization: Bearer ${token}" "http://127.0.0.1:8120${path}")
if [ -n "$body_file" ]; then args+=(-H "Content-Type: application/json" --data-binary "@${body_file}"); fi
curl "${args[@]}"
```

For steps with a body, save the JSON in `scripts/body.json` and pass `scripts/body.json`. `<MON>` is `FW-Mon` of 13.1 (the first Monday on or after today + 700 days, Dublin date `YYYY-MM-DD`): that week has no seeded bookings, so every slot is free and the expected results below are exact. The demo takes under 10 minutes when you copy values from the previous responses.

| Step | Story | Action (user, request) | Expected result |
|------|-------|------------------------|-----------------|
| 1 | | no token: `GET http://127.0.0.1:8120/health` | 200 `{"status":"ok","db":"up"}` |
| 2 | S-01 | sofia `GET /api/v1/slots?service_id=2&practitioner_id=4&date_from=<MON>&date_to=<MON>` | 200; 30 items from 09:00 to 16:15 local on the 15-minute grid; every `start_local` carries the Dublin offset (`+00:00` in winter, `+01:00` in summer). Note the first `start_at` (09:00 local) as S1 |
| 3 | S-01 | sofia the same request plus `&tz=America/Vancouver` | The same `start_at` values; `start_local` is 7 or 8 hours earlier and `local_time_zone` is `America/Vancouver` |
| 4 | S-02 | sofia `POST /api/v1/bookings` `{"service_id":2,"practitioner_id":4,"start_at":"<S1>"}` | 201, `status` `held`, `hold_expires_at` within 5 seconds of ten minutes ahead. Note the `id` as B1 |
| 5 | S-05 | liam the same request | 409, `type` `urn:lumen:problem:slot-taken` |
| 6 | S-02 | sofia `POST /api/v1/bookings/<B1>/confirm`, then repeat step 2 | 200 `confirmed`; the slot S1 and the three starts after it (15, 30, 45 minutes later) are gone |
| 7 | S-03 | sofia `POST /api/v1/bookings/<B1>/reschedule` `{"start_at":"<another slot at least one day later>"}`, then repeat step 2 | 200 with the new `start_at`; S1 is free again |
| 8 | S-03 | sofia `POST /api/v1/bookings/<B1>/cancel` | 200, `status` `cancelled`, `late` false |
| 9 | S-05 | aoife `POST /api/v1/clients` `{"full_name":"Walk In Demo","phone":"+351 910 000 002"}`, then `POST /api/v1/bookings` for practitioner 4 at the 14:00 local slot of `<MON>` with that `client_id`, then `confirm` | 201, 201 `held`, 200 `confirmed`. Note the booking id as B2 |
| 10 | S-06 | aoife `GET /api/v1/calendar?view=week&date=<MON>&location_id=2` | 200 with 7 days; B2 appears under `<MON>` with `start_local` ending `T14:00:00` plus the Dublin offset |
| 11 | S-04 | daniel `POST /api/v1/practitioners/4/exceptions` `{"local_date":"<MON>","kind":"time_off","start_local":"13:00","end_local":"17:00"}` | 201; `conflicts` contains B2 |
| 12 | S-10 | daniel `PUT /api/v1/bookings/<B2>/note` `{"note":"Knee check"}`; then aoife `GET /api/v1/bookings/<B2>`; then rui `GET /api/v1/bookings/<B2>` | 200 with the note; aoife's response has no `practitioner_note`; rui's response has it |
| 13 | S-07 | rui `GET /api/v1/practitioners/4/working-hours` | 200, 5 items (weekdays 1 to 5, 09:00 to 17:00) |
| 14 | S-08 | In the project folder run the SQL command shown below this table | `INSERT 0 1`; within 10 seconds one new file `<reminder id>.json` appears in `sink/`; `SELECT status FROM reminder WHERE dedupe_key LIKE '%:demo'` shows `sent` |
| 15 | S-08 | Clear the demo reminder: `docker compose exec db psql -U lumen_admin -d lumen -c "DELETE FROM reminder;"` and delete the files in `sink/` (6.8 step 7, the `Remove-Item` or `rm` command). Then `docker compose up -d --scale worker=2` and run the AT-34 fixture | 200 `sent` rows and 200 files, no duplicates |
| 16 | S-02 | Run the race script (13.5) | prints `1 success, 199 conflicts, 0 errors` |
| 17 | S-01, S-08 | Run the unit tests (7.3 commands) | all DST and reminder vectors pass |
| 18 | | `docker compose down -v --remove-orphans` and `docker image rm lumen-api:local` | the three filter commands of 6.8 step 7 print only their header |

Step 14 command (project folder, any shell; the two vertical bars are the SQL string concatenation operator):

```text
docker compose exec db psql -U lumen_admin -d lumen -c "INSERT INTO reminder (booking_id, kind, due_at, dedupe_key) SELECT id, '2h', now(), id::text || ':2h:demo' FROM booking WHERE status = 'confirmed' AND start_at > now() ORDER BY start_at LIMIT 1;"
```

### 13.4 Test data

The seed is in 8.5 and 8.6; the generator is deterministic. Test fixtures never depend on random values: every id, instant and name in section 13 is fixed or computed from today's date as stated.

### 13.5 Measuring the non-functional requirements

Common rules: Docker stack running with the load data and `ANALYZE` done; `.env` with `RATE_LIMIT_SEARCH_PER_10S=1000` and `RATE_LIMIT_HOLD_PER_10S=1000` for the measurements (run `docker compose up -d api` after changing it; set both back to 20 and 10 afterwards); the client runs on the same computer; the duration of one request is the time from sending it until the whole response body is read, in milliseconds; **p95** = sort the 200 durations ascending and take the 190th value (nearest rank). Run each measurement 3 times and report the worst p95. Fetch a new token every 100 requests (tokens live 300 seconds).

| Id | Tool and procedure | Data | Pass threshold |
|----|--------------------|------|----------------|
| N-01 | Your own script `scripts/measure_slots` (any language): 20 warm-up requests, then 200 sequential `GET /api/v1/slots?service_id=2&practitioner_id=4&date_from=<today>&date_to=<today + 6 days>` as Sofia | 60,000 bookings (the range is inside the seeded period, so at most 7 of 8 hours per day are taken) | p95 below 300 ms |
| N-02 | Same script: Rui sends 200 sequential `POST /api/v1/bookings` and then 200 `confirm` calls. Slots: hourly starts 09:00 to 16:00 on the five days of `FW2`, practitioners 1 to 9 (360 slots available, use the first 200 in the order day, practitioner, hour); clients: `Load Client 0201` to `Load Client 0400` | as above | p95 below 150 ms for the holds and below 150 ms for the confirms |
| N-03 | Race script (below) | one free slot of practitioner 4 in `FW-Mon` | `1 success, 199 conflicts, 0 errors` |
| N-04 | AT-35 | 100 reminders due in 10 seconds | all `sent_at - due_at` between 0 and 60 seconds |
| N-05 | Run your test command (7.3); the summary line | all tests | at least 20 passed, 0 failed, and every AT marked auto has a test |
| N-06 | `git ls-files` must not list `.env`; `git check-ignore .env` must print `.env` | repository | both true |
| N-07 | After the full test run, search the logs for the four forbidden strings with the command below this table | all logs | no output |

**N-07 command** (project folder): Windows (PowerShell)

```powershell
docker compose logs api worker | Select-String -Pattern "TEST-NOTE-SECRET-123|@lumen.test|Bearer|eyJ"
```

macOS and Linux (bash)

```bash
docker compose logs api worker | grep -E "TEST-NOTE-SECRET-123|@lumen.test|Bearer|eyJ"
```

Both print nothing when the requirement is met (`grep` also exits with code 1).

**Race script** (`scripts/race`, any language; it is test tooling, not part of the product): (1) set `RATE_LIMIT_HOLD_PER_10S=1000` in `.env` and run `docker compose up -d api`; (2) get Aoife's token; (3) `GET /api/v1/slots?service_id=2&practitioner_id=4&date_from=<FW-Mon>&date_to=<FW-Mon>&limit=1` and take the first slot; (4) read 200 client ids: `docker compose exec -T db psql -U lumen_admin -d lumen -At -c "SELECT id FROM client WHERE full_name LIKE 'Load Client %' ORDER BY full_name LIMIT 200"`; (5) prepare 200 requests `POST /api/v1/bookings` with that slot and one client id each, and release them all at the same moment (a start gate: all 200 connections are open and waiting before any request is sent); (6) count responses: 201 is a success, 409 with `type` `urn:lumen:problem:slot-taken` is a conflict, anything else is an error; (7) print `<s> success, <c> conflicts, <e> errors`; (8) set the variable back to 10 and run `docker compose up -d api`.

## 14. Grading rubric

Score = sum of weight x level / 5, where level is 1, 3 or 5 as described, or 2 or 4 when the work sits between two descriptions. Pass at 60 points. A reproducible double booking (any run of AT-11 with more than one 201) caps criterion 1 at level 1.

| Criterion | Weight | Level 1 | Level 3 | Level 5 |
|-----------|--------|---------|---------|---------|
| Double-booking prevention (R-04 to R-09) | 20 | `booking_practitioner_no_overlap` missing or AT-11 shows more than one 201 | All three constraints exist; AT-11 to AT-15 pass; AT-17 or AT-18 fails | AT-11 to AT-23 pass in 3 consecutive runs and the race run has 0 responses of 5xx |
| Time zone correctness (R-12, R-13, R-15) | 15 | A local time is stored without zone, or AT-31 fails | AT-31 and AT-32 pass; V-DST-1 or V-DST-2 fails | All V-DST and V-REM vectors pass and no conversion exists outside `time_zones` |
| Availability engine (R-02, R-03) | 10 | Hours hard-coded, or AT-04 fails | AT-04 to AT-09 pass | AT-04 to AT-10 pass, N-01 under 300 ms and the engine has no database or clock access |
| Security and identity (R-17 to R-19, R-26) | 15 | AT-40 fails on (c), (d) or (e) | AT-40 and AT-41 pass; AT-42, AT-43 or AT-50 fails | AT-40 to AT-43 and AT-50 pass, N-07 is clean and each row of the threat table has its proof filled in |
| Reminders and worker (R-14, R-15, R-08 reaper) | 10 | A loop sends without claim and mark | AT-34 passes with two workers; AT-35 or AT-36 fails | AT-34 to AT-38 pass and the failure window and retry limit are explained in `docs/as-built.md` |
| API contract and errors (R-20, R-21, R-22) | 10 | Error bodies differ between operations | AT-45 passes except one row | AT-44, AT-45, AT-46 pass and `docs/openapi.yaml` matches the running API |
| Tests (N-05) | 10 | Fewer than 20 tests or any AT of 13.1 marked auto without a test | At least 20 tests, all AT marked auto exist | All pass in one run, with one saved run output, and the unit tests need no Docker |
| Docs and operations (R-25, N-06) | 10 | README without start and stop steps | README, `docs/as-built.md` with measured N-01 to N-04, cleanup proof | All of that plus the 7 diagrams copied to `docs/diagrams` and updated for every deviation, and a saved console output of the demo of 13.3 |

## 15. Stretch goals

Optional, ranked easiest to hardest. Each has a finish line you can check.

1. iCalendar export: `GET /api/v1/bookings/{id}/ics` (same access as A-21) returns `text/calendar` with one `VEVENT` whose `DTSTART` and `DTEND` are UTC (`DTSTART:20270329T080000Z`), a `UID` equal to the booking id and the location name in `SUMMARY`; it imports into a calendar application (RFC 5545).
2. A calendar web page for the front desk using the realm client `lumen-web` (authorization code flow with PKCE, redirect `http://localhost:5173/*`); it shows the week of A-28 in local time.
3. Waitlist: a client joins the waitlist of a slot that is taken; when the booking is cancelled, the first waiting client gets a 10-minute hold automatically; test: cancel, then the waiting client's hold exists.
4. Group classes: a service with capacity 8 where bookings share a practitioner and room range; a counter that never goes below 0 under 200 concurrent attempts (the exclusion constraints need redesign; write the decision down).
5. Recurring bookings ("every Tuesday for 6 weeks") created in one transaction, with a report that lists the weeks that conflicted and creates none when any week fails.
6. Multi-resource bookings: practitioner plus a machine, with a fourth exclusion constraint, all taken in one transaction.
7. A reminder channel interface with two implementations (sink file, a local SMTP sink such as MailHog or Mailpit) and a dead-letter table after 5 failed attempts.
8. Load test with a ramp to 200 concurrent users, a measured bottleneck report and one fix with before and after numbers.

## 16. Hints and references

**Common traps**
- Checking "is it free" and then inserting: two requests both see free. Let the constraint reject the loser and translate SQLSTATE `23P01`.
- Adding 24 hours to an instant to mean "same time tomorrow" in local time: use the wall-clock rules of 9.1 and 9.6.
- Treating the end of one booking and the start of the next as overlapping: ranges are half-open `[start, end)`.
- Counting stale holds as blocking: expire them in the booking transaction (9.3 step 7.2) and ignore them in slot search.
- Letting reminders compute "now" from the server's local zone: use UTC instants.
- Testing daylight saving on one date only: use all four vectors, including the half-hour zone.
- Offering slots whose buffer collides with the next booking: step 5 of 9.1 uses the blocked range.
- Using the Keycloak port inside the container for the issuer: tokens carry `http://localhost:8180/realms/lumen`; only the key fetch uses `http://keycloak:8080`.

**Code101 lessons to keep open**
- Databases: [06 keys and relationships](../../../tutorials/databases/101-zero-to-hero/phase-2-shaping-data/06-keys-and-relationships.md), [09 good design](../../../tutorials/databases/101-zero-to-hero/phase-3-designing/09-good-design.md), [10 transactions](../../../tutorials/databases/101-zero-to-hero/phase-3-designing/10-transactions.md), [11 indexes and explain](../../../tutorials/databases/101-zero-to-hero/phase-3-designing/11-indexes-and-explain.md), [201 lesson 02 constraints](../../../tutorials/databases/201-hero-to-super-hero/phase-1-schema-design/02-constraints-domains-and-types.md), [201 lesson 03 plain SQL migrations](../../../tutorials/databases/201-hero-to-super-hero/phase-1-schema-design/03-plain-sql-migrations.md), [201 lesson 11 roles](../../../tutorials/databases/201-hero-to-super-hero/phase-4-operations-and-security/11-roles-rls-backup-and-pooling.md).
- Docker: [05 environment and secrets](../../../tutorials/docker/101-zero-to-hero/phase-2-compose/05-environment-and-secrets.md), [06 networks and Compose](../../../tutorials/docker/101-zero-to-hero/phase-2-compose/06-networks-and-compose.md), [07 healthchecks and cleanup](../../../tutorials/docker/101-zero-to-hero/phase-2-compose/07-healthchecks-and-cleanup.md), [08 two-service project](../../../tutorials/docker/101-zero-to-hero/phase-2-compose/08-two-service-project.md), [201 lesson 01 multi-stage builds](../../../tutorials/docker/201-hero-to-super-hero/phase-1-better-images/01-multi-stage-builds.md), [201 lesson 03 non-root](../../../tutorials/docker/201-hero-to-super-hero/phase-1-better-images/03-non-root-and-hardening.md).
- Stack A: C# 201 [05 first API](../../../tutorials/csharp/201-hero-to-super-hero/phase-2-web-apis/05-first-aspnet-core-api.md), [06 DTOs and ProblemDetails](../../../tutorials/csharp/201-hero-to-super-hero/phase-2-web-apis/06-dtos-validation-result-problemdetails.md), [08 EF Core and Postgres](../../../tutorials/csharp/201-hero-to-super-hero/phase-3-data/08-ef-core-and-postgres.md), [09 raw SQL](../../../tutorials/csharp/201-hero-to-super-hero/phase-3-data/09-stored-procedures-and-raw-sql.md), [10 JWT](../../../tutorials/csharp/201-hero-to-super-hero/phase-4-security-and-quality/10-jwt-authentication-and-authorization.md), [11 testing](../../../tutorials/csharp/201-hero-to-super-hero/phase-4-security-and-quality/11-testing-and-notes-api.md); the verified token setup is in [backend-dotnet chapter 3](../../backend-dotnet/tutorials/phase-3-identity/03-identity.md).
- Stack B: Python 201 [05 asyncio](../../../tutorials/python/201-hero-to-super-hero/phase-2-concurrency-and-packaging/05-async-and-asyncio.md), [07 logging and secrets](../../../tutorials/python/201-hero-to-super-hero/phase-2-concurrency-and-packaging/07-logging-configuration-and-secrets.md), [08 first FastAPI service](../../../tutorials/python/201-hero-to-super-hero/phase-3-apis-and-data/08-your-first-fastapi-service.md), [09 SQLAlchemy](../../../tutorials/python/201-hero-to-super-hero/phase-3-apis-and-data/09-sqlalchemy-and-stored-procedures.md), [10 authentication](../../../tutorials/python/201-hero-to-super-hero/phase-3-apis-and-data/10-authentication-basics.md), [11 testing](../../../tutorials/python/201-hero-to-super-hero/phase-4-quality/11-testing-and-notes-api.md); the verified token setup is in [backend-python chapter 3](../../backend-python/tutorials/phase-3-identity/03-identity.md).
- Stack C: Go 201 [02 goroutines](../../../tutorials/go/201-hero-to-super-hero/phase-1-core-skills/02-goroutines-and-channels.md), [03 sync and context](../../../tutorials/go/201-hero-to-super-hero/phase-1-core-skills/03-sync-context-cancellation.md), [05 net/http](../../../tutorials/go/201-hero-to-super-hero/phase-2-http-and-json/05-net-http-server.md), [06 JSON and problems](../../../tutorials/go/201-hero-to-super-hero/phase-2-http-and-json/06-json-dtos-and-problems.md), [08 pgx](../../../tutorials/go/201-hero-to-super-hero/phase-3-data-and-security/08-postgres-with-pgx.md), [09 JWT middleware](../../../tutorials/go/201-hero-to-super-hero/phase-3-data-and-security/09-auth-middleware-jwt.md), [10 testing](../../../tutorials/go/201-hero-to-super-hero/phase-4-quality-and-ship/10-testing-and-notes-api.md); the verified JWKS handling is in [backend-go chapter 5](../../backend-go/tutorials/phase-3-identity/05-jwt-and-roles.md).

**Official references**
- PostgreSQL: [range types](https://www.postgresql.org/docs/current/rangetypes.html), [exclusion constraints](https://www.postgresql.org/docs/current/ddl-constraints.html), [btree_gist](https://www.postgresql.org/docs/current/btree-gist.html), [date and time types](https://www.postgresql.org/docs/current/datatype-datetime.html), [explicit locking](https://www.postgresql.org/docs/current/explicit-locking.html), [SELECT with SKIP LOCKED](https://www.postgresql.org/docs/current/sql-select.html), [CREATE INDEX](https://www.postgresql.org/docs/current/sql-createindex.html).
- Time: [IANA time zone database](https://www.iana.org/time-zones); [Python zoneinfo](https://docs.python.org/3/library/zoneinfo.html); [Go time/tzdata](https://pkg.go.dev/time/tzdata); [.NET TimeZoneInfo](https://learn.microsoft.com/en-us/dotnet/api/system.timezoneinfo).
- Web: [RFC 9457 problem details](https://www.rfc-editor.org/info/rfc9457); [RFC 6585 (status 429)](https://www.rfc-editor.org/info/rfc6585); [RFC 5545 iCalendar](https://www.rfc-editor.org/info/rfc5545) (stretch goal 1).
- Security: [RFC 7636 PKCE](https://www.rfc-editor.org/info/rfc7636); [RFC 9700 OAuth security best current practice](https://www.rfc-editor.org/info/rfc9700); [OWASP API Security Top 10 (2023)](https://api-security.owasp.org/editions/2023/en/0x11-t10/); Keycloak [securing applications](https://www.keycloak.org/securing-apps/overview), [realm import](https://www.keycloak.org/server/importExport), [containers](https://www.keycloak.org/server/containers).
- Docker: [Compose file reference](https://docs.docker.com/reference/compose-file/); [Docker install](https://docs.docker.com/engine/install/).

## 17. Deliverables checklist

- [ ] Git repository with `README.md`: purpose, tools, `.env` creation, start command, stop and cleanup command, smoke steps of 6.8
- [ ] `docs/openapi.yaml` (OpenAPI 3.1) describing A-01 to A-31 as built, with the problem types of 10.3
- [ ] `db/schema.sql`, `db/seed.sql`, `db/seed_load.sql`; `docker-compose.yml`, `api/Dockerfile`, `.env.example`; `keycloak/realm-lumen.json`
- [ ] `docs/diagrams/`: the seven diagrams of this folder copied and updated for every deviation
- [ ] At least 20 automated tests (unit and integration) with one saved run output (`docs/test-run.txt`), including the DST and reminder vectors and the race test
- [ ] `docs/as-built.md`: every deviation from this TDD with the reason; measured N-01 to N-04; the Proof column of the threat table (11.4) with your real test names; the failure-window explanation for reminders
- [ ] Saved console output of the demo of 13.3 (`docs/demo-output.txt`)
- [ ] Cleanup proof: the output of the three filter commands of 6.8 step 7 after `down -v --remove-orphans`
