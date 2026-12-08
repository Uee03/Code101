# Practice capstone: Team Chat and Notifications

| Field | Value |
|-------|-------|
| Id | P03-team-chat-and-notifications |
| Level | 201 to 301 (a 201 core in weeks 1 to 4, 301 topics in weeks 5 and 6) |
| Sprint length | 6 weeks, 12 hours per week, 72 hours in total |
| Prerequisites | Databases 101 (all), Docker 101 (all), Web 101 lessons 08 to 11, one backend language 101 (Go, C# or Python), and the concurrency lesson of that language at 201 (links in section 19) |
| Stacks (pick one) | **A:** Go 1.27.4 + chi + coder/websocket + pgx + PostgreSQL + React. **B:** ASP.NET Core 11 (raw WebSockets, not SignalR) + Npgsql + PostgreSQL + Angular. **C:** Python 3.14 + FastAPI + psycopg + PostgreSQL + React. Exact versions: section 14 |
| Last updated | 2026-12-08 |

No source code ships with this capstone. This document is the whole specification: every table, route, frame, rule, number and
config file is decided here. Your work is to write the code, the tests and the notes, and to demo the result.

## Contents

1. The brief
2. Goals and non-goals
3. Decisions
4. Users and stories
5. Requirements and traceability
6. Setup
7. Architecture
8. Project files and configuration
9. Data model
10. REST API
11. Live protocol
12. Rules and algorithms
13. Security
14. Stack guides and web client
15. Sprint plan
16. Verification
17. Grading rubric
18. Stretch goals
19. Hints and references
20. Deliverables checklist
21. Glossary

## 1. The brief

**Client:** Brightwater Studios, a fictional 120-person design and animation company spread over four time zones. They pay for a hosted
chat product and want an internal one: private data, no per-seat fees, and notifications that do not bury people. Their rules: public and
private channels, direct messages, history that loads in under 100 ms per page, unread counts that are right, mentions that notify, and a system that keeps
working when a second server is added.

**Your job:** build the chat backend and a small web client. Messages appear on other people's screens within 300 ms,
survive reconnects without gaps or duplicates, and old history loads page by page. Abusive clients are slowed down, and you write the
notes that explain how the system scales across more than one server.

**At the end you can demo:** two browsers chatting live; one browser goes offline, comes back and receives exactly the messages it missed;
unread badges and mention notifications update; history scrolls back through 1,000,000 seeded messages smoothly; a flood script is
throttled; and users connected to two different backend instances behind a reverse proxy exchange messages.

## 2. Goals and non-goals

**Learning goals**
- Defend the choice of WebSockets over Server-Sent Events (SSE) with trade-offs (decision D-01).
- Authenticate a long-lived connection when browsers cannot set headers on a WebSocket (one-time ticket, decision D-02).
- Assign a gapless per-channel sequence under concurrency, deduplicate by client id, and resume after a reconnect.
- Paginate history with a keyset cursor at 1,000,000 rows and prove it with `EXPLAIN`.
- Maintain unread counts without scanning messages.
- Implement presence with heartbeats and a timeout.
- Rate-limit and cap connections, then explain what changes with two instances.

**Non-goals**
- No voice, video, screen sharing or file storage (a message is text only).
- No end-to-end encryption (stretch goal 9 asks for a design note).
- No mobile push; "notification" means an in-app event plus a fake e-mail digest stored in the database.
- No federation, bots, threads, reactions, edits or full-text search (stretch goals).
- No TLS locally; production would use `https` and `wss` only (section 13).

## 3. Decisions

Every decision that was open in earlier drafts is made here. You record your own reasoning for D-01 to D-06 in `docs/decisions.md` (section 20);
you do not change the choices.

| Id | Decision | Choice | Why |
|----|----------|--------|-----|
| D-01 | Live transport | WebSocket (RFC 6455) with JSON text frames, one endpoint `/live`, raw (no SignalR) | Two-way: posts, heartbeats and subscriptions share one connection. SSE is one-way, so posts and heartbeats would need REST, `EventSource` cannot send headers, and its resume (`Last-Event-ID`) covers one stream, not 50 channels. SignalR has its own wire protocol, which would replace the protocol specified in section 11 |
| D-02 | Authenticating the socket | One-time ticket: `POST /live/tickets` with the bearer token returns a random ticket valid 30 s and usable once; the socket is opened with `?ticket=` | The access token never appears in a URL or proxy log; a stolen ticket is useless after one use or 30 s |
| D-03 | Per-channel sequence | Counter column `channel.last_seq`, incremented with `UPDATE ... RETURNING` inside the insert transaction | The row lock serialises inserts per channel, a rollback undoes the increment (no gaps), and one lock per transaction cannot deadlock (lock order in section 12.1) |
| D-04 | Fan-out between instances | PostgreSQL `NOTIFY` on channel `chat_events` sent inside the transaction; every instance `LISTEN`s; payload carries ids only (under 200 bytes) | `NOTIFY` is delivered after commit, so nothing is announced that can still roll back. The posting instance receives its own event, so one code path serves local and remote clients |
| D-05 | Lost bus events | Per connection and channel the server remembers `last_sent_seq`, fills any gap from the database, drops duplicates, and sweeps every 15 s | A listener that was disconnected misses events; the database is the source of truth |
| D-06 | Unread counts | `channel_member.last_read_seq`; unread = `channel.last_seq - last_read_seq`; deleted messages (tombstones) count until read | Constant time, no scan. A badge can be one higher than the visible messages after a delete; accepted because deletes are rare and moderator-only or author-only |
| D-07 | Presence storage | Table `presence` in PostgreSQL, written at most once per 5 s per user per instance; a reaper on every instance marks users offline | A crashed instance leaves no stale state: the user's reconnect on the other instance refreshes the row, and silence turns into offline after 30 s |
| D-08 | Rate-limit state | In memory per instance, sliding-window log; limit values in table `app_setting`, re-read every 5 s | Cheap: no network call per check. With two instances the real limit can be up to 2 times higher; the scaling note says so |
| D-09 | History cursor | The message `seq` itself: `before=<seq>`, newest first | Stable under inserts and served by one unique index |
| D-10 | Direct channels | One `channel` row of kind `direct` per user pair, found by `direct_key` (the two user ids, sorted, joined by `:`) | A unique column guarantees exactly one channel per pair even under concurrent creation |
| D-11 | Delete | Tombstone: `body` becomes null, `deleted_at` is set, the row and its `seq` stay | Sequence numbers never have holes, so resume and unread arithmetic stay simple |
| D-12 | Web client delivery | Static single-page app built to `web/dist` and served by the proxy at `http://localhost:8080` | Same origin as the API (`/api`) and the socket (`/live`): no CORS needed |
| D-13 | Migrations | Plain numbered SQL files in `db/migrations`, applied by the database container on first start and by one `psql` command afterwards | One mechanism for all three stacks, no tool to install |
| D-14 | Tests | Black-box tests in Python (pytest 9.2.0) that call the running stack over HTTP and WebSocket, identical for all stacks | One test specification (section 16.1) works whichever backend you build |
| D-15 | 403 versus 404 | Private and direct channels the caller is not in: 404 `channel_not_found`. Public channels the caller has not joined: 403 `not_a_member` | A private channel's existence is not leaked |
| D-16 | Who may delete | The author, or a user with role `moderator` who is a member of that channel | Moderators join public channels to moderate; private channels stay private |
| D-17 | Notification kinds | Only `mention`. Direct messages use the unread badge, not notifications | Keeps the notification rules testable |
| D-18 | Role model | Roles are independent: `admin` does not imply `moderator`. Every user also has `member` | Deny by default; a clear role-by-operation matrix (section 13.2) |
| D-19 | Digest timing | One setting `digest_offline_seconds` (default 900) is both the offline threshold and the minimum gap between two digests for one user | One number, one rule |

## 4. Users and stories

| Persona | Keycloak realm roles | Needs |
|---------|----------------------|-------|
| Lena Voss, designer (`lena`) | `member` | Joins channels, chats, reads history, mutes a noisy channel |
| Omar Haddad, team lead (`omar`) | `member`; owner of the channels he creates | Creates private channels, adds and removes members |
| Yuki Tanaka, office manager (`yuki`) | `member`, `moderator` | Deletes abusive messages in channels she is a member of, reads the moderation log |
| Priya Nair, platform admin (`priya`) | `member`, `admin` | Changes limits, reads connection metrics |
| Nora Lund (`nora`) | `member` | Test user who belongs to no channel; proves that outsiders are kept out |
| Load Tester (`load`) | `member` | Opens the 1,100 connections of the load test |

| Story | As a ..., I want ..., so that ... | Requirements |
|-------|-----------------------------------|--------------|
| S-1 | As Lena, I want to post in `renders` and see it appear instantly for everyone online, so that the chat feels live | R-02, R-03, R-04, R-16 |
| S-2 | As Lena, I want to lose Wi-Fi for 2 minutes and then see the messages I missed, in order, with no duplicates, so that I can trust the chat | R-05, R-06, R-18 |
| S-3 | As Lena, I want older messages to load 50 at a time while I scroll up, without jumping, so that I can find last week's decision | R-08 |
| S-4 | As Lena, I want a badge with the unread count per channel and a mark for mentions, so that I know what needs me | R-09, R-10 |
| S-5 | As Omar, I want a private channel that only invited members can see or read, so that HR topics stay private | R-01, R-22 |
| S-6 | As Lena, I want to see who is online, away or offline, so that I know whether to expect an answer | R-13 |
| S-7 | As Yuki, I want to delete a message and have it vanish for everyone live, with a log entry, so that harassment is removed in one action | R-14, R-22 |
| S-8 | As Priya, I want a flood script to be throttled and the throttling to be visible in metrics, so that one bug cannot take the chat down | R-15, R-21, R-22 |
| S-9 | As Lena, I want to mute a noisy channel and, when I am away for 15 minutes, get one e-mail digest of my mentions, so that I am not buried | R-11, R-12 |
| S-10 | As Priya, I want one command to start the whole stack, a second backend instance that shares all traffic, and only our own web page allowed to open connections, so that the chat survives one server stopping | R-07, R-17, R-20 |
| S-11 | As a front-end developer, I want every REST error in the same machine-readable shape, so that the client handles errors in one place | R-19 |

## 5. Requirements and traceability

### 5.1 Functional requirements

Priority: Must or Should (MoSCoW). Test ids (T-nn) are defined in section 16.1 and each is a Given/When/Then with real data.

| Id | Requirement | Priority | Acceptance (test) |
|----|-------------|----------|-------------------|
| R-01 | Channels of kind `public`, `private` and `direct`; membership list; D-15 policy for outsiders | Must | T-05, T-06, T-30 |
| R-02 | Post a message over REST or the live socket; the server assigns `seq`, author and time; sequence is gapless per channel | Must | T-01, T-02 |
| R-03 | Live delivery of new messages to every subscribed member | Must | T-07; latency number: N-02 |
| R-04 | `client_message_id` makes posting idempotent | Must | T-03, T-04 |
| R-05 | Resume: after reconnecting, the client sends `after_seq` per channel and receives every later message exactly once, in order | Must | T-08, T-09 |
| R-06 | A connection ends at the expiry of the access token it was created from (close 4001); tickets are single-use and last 30 s | Must | T-10, T-29 |
| R-07 | The `Origin` header of a WebSocket handshake must equal an entry of `ALLOWED_ORIGINS` | Must | T-11 |
| R-08 | History: keyset pagination, default 50, maximum 100, newest first, stable under inserts | Must | T-13, T-14 |
| R-09 | Read markers; unread count without scanning messages | Must | T-15 |
| R-10 | `@username` mentions create one notification per mentioned channel member | Must | T-16 |
| R-11 | Notifications are pushed live to online users; offline users get one digest | Should | T-16 (live push), T-18 (digest) |
| R-12 | Per-channel mute and per-user do-not-disturb | Should | T-17 |
| R-13 | Presence `online`, `away` (idle 300 s or more), `offline` (no heartbeat for 30 s, shown to others within 36 s) | Must | T-19, T-20 |
| R-14 | Delete by author or moderator: tombstone, live `deleted` event, moderation log entry | Must | T-21 |
| R-15 | Rate limits: 20 messages per 10 s per user; 5 tickets per minute per user; 5 concurrent connections per user per instance; 10 channel creations per hour per user; 429 with `Retry-After` (REST) or an `error` frame (live); a flood of 100 post frames in 2 s uses under 50 percent of one CPU core of the instance | Must | T-22, T-23, T-24, T-33; CPU samples of 16.2 |
| R-16 | Message body rules (1 to 4000 code points, control characters stripped); the client renders text only | Must | T-12, demo step 9 |
| R-17 | Messages posted on one instance reach clients on the other | Must | T-26 |
| R-18 | Graceful shutdown: close 1001, clients reconnect to the other instance within 10 s | Should | T-27 |
| R-19 | Every REST 4xx and 5xx is `application/problem+json` (RFC 9457) | Must | T-25 |
| R-20 | One command starts proxy, two instances, PostgreSQL and Keycloak; one command removes them | Must | T-31, demo steps 1 and 18, proof 16.5 |
| R-21 | Admin routes read and change settings (limits, digest timing) and read per-instance metrics | Should | T-32 |
| R-22 | Role and membership checks on every route (matrix in section 13.2), deny by default | Must | T-28 |

### 5.2 Non-functional requirements

| Id | Requirement | How it is measured (details in section 16.2) |
|----|-------------|-----------------------------------------------|
| N-01 | One instance holds 1,000 idle and 100 active connections; memory growth under 300 MB over 10 minutes | `scripts/load_connections.py` plus `docker stats` |
| N-02 | Delivery latency p95 under 300 ms on one instance and under 500 ms across two instances | `scripts/latency.py`, 200 messages |
| N-03 | History page p95 under 100 ms on 1,000,000 messages; `EXPLAIN` shows an index scan on `message_channel_seq_uq` | `scripts/history_bench.py` and `EXPLAIN (ANALYZE, BUFFERS)` |
| N-04 | `GET /unread` p95 under 50 ms for a user in 50 channels | `scripts/unread_bench.py` |
| N-05 | 33 automated tests (T-01 to T-33) pass in one `pytest` run that finishes in under 15 minutes | `pytest` |
| N-06 | No secret in git: only `.env.example` is committed | `git ls-files` shows no `.env` |
| N-07 | No message body, token or ticket in logs | the grep in section 16.2 finds nothing |

### 5.3 Traceability matrix

| Requirement | Stories | Operations (section 10) | Tables | Tests | Sprint week |
|-------------|---------|--------------------------|--------|-------|-------------|
| R-01 | S-5 | O-05 to O-15, O-24 | channel, channel_member | T-05, T-06, T-30 | 1 (live part 2) |
| R-02 | S-1 | O-16, O-24 | message, channel | T-01, T-02 | 1 |
| R-03 | S-1 | O-24 | message | T-07 | 2 |
| R-04 | S-1 | O-16, O-24 | message | T-03, T-04 | 1 |
| R-05 | S-2 | O-24 | message | T-08, T-09 | 2 |
| R-06 | S-2 | O-23, O-24 | live_ticket | T-10, T-29 | 2 |
| R-07 | S-10 | O-24 | none | T-11 | 2 |
| R-08 | S-3 | O-15 | message | T-13, T-14 | 3 (endpoint in 1) |
| R-09 | S-4 | O-18, O-19 | channel_member, channel, notification | T-15 | 3 |
| R-10 | S-4 | O-16, O-21, O-22 | notification | T-16 | 4 |
| R-11 | S-9 | O-04, O-21 | notification, digest_record, presence, app_setting | T-16, T-18 | 4 |
| R-12 | S-9 | O-03, O-13 | channel_member, app_user, notification | T-17 | 4 |
| R-13 | S-6 | O-20, O-24 | presence | T-19, T-20 | 4 |
| R-14 | S-7 | O-17, O-28 | message, moderation_entry, notification | T-21 | 4 |
| R-15 | S-8 | O-07, O-16, O-23, O-24 | app_setting, channel | T-22, T-23, T-24, T-33, CPU samples | 5 |
| R-16 | S-1 | O-16, O-24 | message | T-12 | 1 (server), 2 (client) |
| R-17 | S-10 | O-24 | all | T-26 | 6 (code in 2) |
| R-18 | S-2 | O-24 | none | T-27 | 6 |
| R-19 | S-11 | every REST operation | none | T-25 | 1 |
| R-20 | S-10 | O-01 | none | T-31, demo steps 1 and 18 | 1 (start), 6 (proof) |
| R-21 | S-8 | O-25, O-26, O-27 | app_setting | T-32 | 4 (settings), 5 (metrics, test) |
| R-22 | S-5, S-7, S-8 | every operation | none | T-28 | 1 to 5 (checked in 5) |
| N-01 | S-8 | O-24 | none | `load_connections.py` | 5 |
| N-02 | S-1 | O-24 | none | `latency.py` | 2 (single), 6 (cross) |
| N-03 | S-3 | O-15 | message | `history_bench.py`, EXPLAIN | 3 |
| N-04 | S-4 | O-19 | channel_member | `unread_bench.py` | 3 |
| N-05 | all | all | all | `pytest` | 1 to 6 |
| N-06 | S-10 | none | none | `git ls-files` | 1 |
| N-07 | S-8 | none | none | log grep | 5 |

## 6. Setup

Follow this section top to bottom on a clean machine. No account, API key or paid service is needed.

### 6.1 What to install

| Tool | Version | Why | Check command | Expected output |
|------|---------|-----|---------------|-----------------|
| Docker Desktop (Windows, macOS) or Docker Engine with the Compose plugin (Linux) | Engine 27 or newer (the repository lessons use 29.9.3) | Runs PostgreSQL, Keycloak, nginx and your two backend instances | `docker --version` then `docker compose version` | `Docker version 27` or higher; `Docker Compose version v` followed by 2.20 or higher |
| Git | any 2.x | Version control; N-06 check | `git --version` | `git version 2.` and more digits |
| Python | 3.12 or newer | Test, seed and load scripts (`websockets` 17.4 needs 3.11 or newer) | `python --version` (Linux: `python3 --version`) | `Python 3.12.` or higher |
| Node.js with npm | Node 26.13.1, npm 11.20.0 | Builds the web client | `node --version` and `npm --version` | `v26.13.1` and `11.20.0` |
| Stack A only: Go | 1.27.4 | Compiles the backend and writes `go.sum` before Docker builds | `go version` | `go version go1.27.4` followed by your OS |
| Stack B only: .NET SDK | 11.0.100 | Compiles the backend and restores packages | `dotnet --version` | `11.0.100` |
| Stack C only | nothing more on the host | The container carries Python 3.14.10 | none | none |
| curl | any | Calls the API in the steps below | Windows: `curl.exe --version`; others: `curl --version` | `curl 8.` or higher |
| VS Code with the Draw.io Integration extension | any | Opens the `.drawio` diagrams (alternative: drag a file onto https://app.diagrams.net) | `code --list-extensions` | the list contains `hediet.vscode-drawio` |

Docker needs at least 6 GB of memory for the whole stack (Docker Desktop: Settings, Resources, Memory).

### 6.2 Install commands

| Tool | Windows (PowerShell) | macOS (Terminal, Homebrew) | Linux (Debian or Ubuntu) | Official page |
|------|----------------------|----------------------------|--------------------------|---------------|
| Docker | `winget install -e --id Docker.DockerDesktop`, restart, open Docker Desktop once (needs WSL 2, see [Docker 101 lesson 01](../../../tutorials/docker/101-zero-to-hero/phase-1-containers/01-what-is-a-container.md)) | `brew install --cask docker`, then open the Docker app once | Follow https://docs.docker.com/engine/install/ubuntu/ (Debian: `.../debian/`), then `sudo usermod -aG docker $USER` and log in again | https://docs.docker.com/get-docker/ |
| Git | `winget install --id Git.Git -e --source winget` | `brew install git` | `sudo apt install git` | https://git-scm.com/downloads |
| Python | `winget install --id Python.PythonInstallManager -e` | `brew install python` | `sudo apt install python3 python3-venv` | https://www.python.org/downloads/ |
| Node.js | `.msi` from https://nodejs.org/en/download/archive/v26.13.1 (keep the npm and Add to PATH features) | `.pkg` from the same page | tarball or package from the same page | https://nodejs.org/en/download |
| Go | `winget install --id GoLang.Go --exact` | `brew install go` | tarball from https://go.dev/dl/ (steps: https://go.dev/doc/install) | https://go.dev/dl/ |
| .NET SDK | `winget install Microsoft.DotNet.SDK.11 --version 11.0.100` | `.pkg` from https://dotnet.microsoft.com/en-us/download/dotnet/11.0 | `./dotnet-install.sh --version 11.0.100` with the script from https://dot.net/v1/dotnet-install.sh | https://dotnet.microsoft.com/en-us/download/dotnet/11.0 |
| curl | included in Windows 10 and later as `curl.exe` | included | `sudo apt install curl` | https://curl.se/download.html |
| Draw.io extension | `code --install-extension hediet.vscode-drawio` | same | same | https://github.com/hediet/vscode-drawio |

After each install open a new terminal, then run the check command from 6.1. In PowerShell always type `curl.exe`, because plain `curl` is an alias of
another command.

### 6.3 Environment variables

All variables live in `.env` (copied from `.env.example`, section 8.3). Never commit `.env`. The values are disposable local ones.

| Variable | Used by | Value in `.env.example` | Meaning | May you change it? |
|----------|---------|-------------------------|---------|--------------------|
| `POSTGRES_DB` | db, backends | `chat` | Database name | Yes, nothing else depends on it |
| `POSTGRES_USER` | db | `chat_owner` | Owner role: creates tables, runs migrations | Yes |
| `POSTGRES_PASSWORD` | db | `chat_owner_local_only` | Password of the owner role | Yes |
| `CHAT_APP_PASSWORD` | db, backends | `chat_app_local_only` | Password of the runtime role `chat_app` (no DDL rights) | Yes; use only letters, digits and `_`, because compose places it inside `DATABASE_URL` |
| `POSTGRES_PORT` | compose | `5432` | Host port of PostgreSQL | Yes, if the port is taken |
| `KEYCLOAK_ADMIN`, `KEYCLOAK_ADMIN_PASSWORD` | keycloak | `kcadmin`, `kcadmin_local_only` | Keycloak bootstrap admin (console at http://localhost:8180) | Yes |
| `CHAT1_PORT`, `CHAT2_PORT` | compose | `8101`, `8102` | Host ports of the two instances | Yes, if the port is taken |
| `WEB_DIST_DIR` | compose | `./web/dist` | Folder with the built web client, mounted into the proxy | Stack B must set `./web/dist/chat-web/browser` |
| `ALLOWED_ORIGINS` | backends | `http://localhost:8080` | Comma-separated exact origins allowed to open a WebSocket (R-07) | No |
| `OIDC_ISSUER` | backends | `http://localhost:8180/realms/chat` | Value the token claim `iss` must equal | No |
| `OIDC_AUDIENCE` | backends | `chat-api` | Value the token claim `aud` must contain | No |
| `OIDC_JWKS_URL` | stacks A and C | `http://keycloak:8080/realms/chat/protocol/openid-connect/certs` | Where backends fetch signing keys (inside the Docker network) | No |
| `OIDC_METADATA_URL` | stack B | `http://keycloak:8080/realms/chat/.well-known/openid-configuration` | Discovery document for the JwtBearer middleware | No |
| `LOG_LEVEL` | backends | `info` | One of `debug`, `info`, `warn`, `error` | Yes |

Variables that `docker-compose.yml` (8.4) and the Dockerfiles (14.2) set inside the backend containers, not in `.env`:

| Variable | Value | Meaning |
|----------|-------|---------|
| `INSTANCE_ID` | `chat-1` or `chat-2` | Name of the instance; returned in `X-Instance`, `hello` and the logs |
| `DATABASE_URL` | `postgres://chat_app:<CHAT_APP_PASSWORD>@db:5432/<POSTGRES_DB>` | Runtime connection of the backend (never the owner role) |
| `DB_POOL_MAX` | `20` | Largest number of pooled database connections per instance (the `LISTEN` connection is extra) |
| `LISTEN_ADDR` | `0.0.0.0:8000` (Dockerfile of stack A) | Address stack A listens on. Stack B reads `Urls` (`http://0.0.0.0:8000`); stack C passes `--host 0.0.0.0 --port 8000` to uvicorn |

### 6.4 Ports

| Host port | Service | Reached by | Change it? |
|-----------|---------|------------|------------|
| 8080 | proxy (nginx): web client, `/api`, `/live`, `/health` | the browser | No: the realm, `ALLOWED_ORIGINS` and the proxy CSP use it |
| 8180 | keycloak | the browser (sign-in), scripts (tokens) | No: the realm and `OIDC_ISSUER` use it |
| 8101 | chat-1 | scripts and tests | Yes, `CHAT1_PORT` |
| 8102 | chat-2 | scripts and tests | Yes, `CHAT2_PORT` |
| 5432 | db (PostgreSQL) | nothing in this project (you may use `psql` on the host) | Yes, `POSTGRES_PORT` |

All ports are bound to `127.0.0.1` only. If `docker compose up` prints `port is already allocated` or `address already in use`, find the owner and stop it:

- Windows: `Get-NetTCPConnection -LocalPort 5432 -State Listen | Select-Object LocalPort, OwningProcess`, then `Get-Process -Id <OwningProcess>`.
- macOS and Linux: `lsof -nP -iTCP:5432 -sTCP:LISTEN`.
- Other Code101 capstones use 5432 and 8180 too: run `docker compose down -v --remove-orphans` in that project first.

## 7. Architecture

**Diagram 1: System context.** Open [diagrams/01-context.drawio](diagrams/01-context.drawio) (VS Code extension "Draw.io Integration", id `hediet.vscode-drawio`, or drag the file onto https://app.diagrams.net).

How to read it:
- Four dashed boxes on the left are the personas; each has one arrow to **Team Chat** labelled with what the persona does there.
- **Team Chat** (blue) is everything you build and run: web client, proxy, two backend instances and PostgreSQL.
- **Keycloak** (yellow, dashed) signs everyone in and issues the tokens; the system only validates them.
- **Fake mail sink** (grey, dashed) stands for the e-mail the digest would send; in this project it is the table `digest_record` plus a log line.

**Diagram 2: Containers.** Open [diagrams/02-containers.drawio](diagrams/02-containers.drawio) (VS Code extension "Draw.io Integration", id `hediet.vscode-drawio`, or drag the file onto https://app.diagrams.net).

How to read it:
- The browser talks only to the **proxy** (HTTP and WebSocket) and to **keycloak** (sign-in).
- The proxy forwards by round robin to **chat-1** and **chat-2**, which are the same image with different `INSTANCE_ID`.
- Both instances use **db** for SQL and for `LISTEN` and `NOTIFY` (the bus), and fetch signing keys from **keycloak**.
- Colours: blue = your code or the proxy, green = data store, yellow = identity provider.

**Diagram 4: Deployment on your machine.** Open [diagrams/04-deployment.drawio](diagrams/04-deployment.drawio) (VS Code extension "Draw.io Integration", id `hediet.vscode-drawio`, or drag the file onto https://app.diagrams.net).

How to read it:
- The big grey box is your computer; the inner box is the Docker network `p03chat_default` (compose project name `p03chat`).
- Arrow labels such as "published 8101" are host ports that reach a container; the browser uses 8080 for the page and 8180 (`sign-in, 8180`) for Keycloak, scripts and tests use 8101, 8102 and 8180; arrows inside the network use container ports. The database port 5432 is published too (6.4) but no arrow is drawn because nothing in the project uses it from the host.
- `web/dist` is a folder on your disk mounted read-only into the proxy; `pg_data` is the named volume that `down -v` deletes.

### 7.1 Components

| Component | Responsibility | Talks to |
|-----------|----------------|----------|
| HTTP API | Routes of section 10, request ids, problem details, JSON logging | Auth, Message service, Store |
| Auth | Validates the bearer token (signature via JWKS, `iss`, `aud`, `exp`), reads roles, upserts `app_user` on first sight | Keycloak (JWKS) |
| Live gateway | Handshake (origin, ticket, connection cap), frames of section 11, subscriptions, outgoing queues, close codes | Message service, Dispatcher, Presence |
| Message service | The transaction of section 12.1 (insert, sequence, mentions, `NOTIFY`) and delete | PostgreSQL |
| Bus listener | One dedicated `LISTEN chat_events` connection per instance, reconnect with backoff, readiness flag | PostgreSQL |
| Dispatcher | Turns a bus event into frames for local subscribers with the gap rule of section 12.2 | Bus listener, Gateway |
| Presence tracker | Heartbeat upsert (throttled), reaper every 5 s, presence events | PostgreSQL, Dispatcher |
| Notification service | Mention parsing, notification rows, live push, read marking | PostgreSQL, Dispatcher |
| Digest worker | The pass of section 12.5 | PostgreSQL |
| Rate limiter | Sliding-window logs of section 12.6 and the settings loader (5 s refresh) | `app_setting` |
| Metrics | Counters of O-27 (section 10.3) | none |

### 7.2 Key sequences

```mermaid
sequenceDiagram
    participant A as Browser A on chat-1
    participant S1 as Instance chat-1
    participant DB as PostgreSQL
    participant S2 as Instance chat-2
    participant B as Browser B on chat-2
    A->>S1: post frame with client_message_id
    S1->>DB: BEGIN, take next seq, insert message, pg_notify, COMMIT
    DB-->>S1: committed with seq
    S1-->>A: ack frame with seq
    DB-->>S1: NOTIFY chat_events (own event)
    DB-->>S2: NOTIFY chat_events
    S1-->>A: message frame seq (client drops duplicate)
    S2->>DB: load message by channel and seq
    S2-->>B: message frame seq
    B->>S2: heartbeat frame every 10 s
```

```mermaid
sequenceDiagram
    participant U as Browser
    participant KC as Keycloak
    participant P as Proxy
    participant S as Instance
    participant DB as PostgreSQL
    U->>KC: authorization code flow with PKCE
    KC-->>U: access token (aud chat-api, roles) and refresh token
    U->>P: POST /api/live/tickets with bearer token
    P->>S: POST /live/tickets
    S->>DB: insert live_ticket (hash, token_exp, expires in 30 s)
    S-->>U: 201 ticket
    U->>P: GET /live?ticket=T&v=1 with Origin header
    P->>S: upgrade request
    S->>DB: mark ticket used (single use)
    S-->>U: 101 switching protocols, then hello frame
    U->>S: subscribe frame with after_seq per channel
    S-->>U: replayed message frames, then subscribed frame
```

```mermaid
sequenceDiagram
    participant C as Client
    participant S as Instance
    participant DB as PostgreSQL
    Note over C: connection lost, last seen seq 40 in channel X
    C->>S: new ticket, new connection, hello
    C->>S: subscribe X after_seq 40
    S->>DB: select messages with seq above 40 up to 1000
    DB-->>S: seq 41 to 90
    S-->>C: message 41 ... message 90 in order
    S-->>C: subscribed status ok, replayed 50
    Note over S: live events at or below 90 are dropped, 91 is sent next
```

## 8. Project files and configuration

### 8.1 Folder layout

Create the project folder `p03-chat` anywhere outside this repository (for example `code101/p03-chat`) and run `git init` in it. Every path below is relative to it.

```text
p03-chat/
  .env.example            committed; section 8.3
  .env                    never committed; copy of .env.example
  .gitignore              section 8.2
  .gitattributes          section 8.2
  docker-compose.yml      section 8.4
  README.md               section 20
  backend/                one stack: section 14
  web/                    the web client: section 14.4
    dist/                 build output, mounted into the proxy
  proxy/nginx.conf        section 8.6
  keycloak/realm-chat.json  section 8.7
  db/
    init/00-roles.sh      section 8.5
    init/01-migrate.sh    section 8.5
    migrations/0001_schema.sql   section 9
    migrations/0002_seed_base.sql  section 9.4
  scripts/                Python helper scripts: section 16
    requirements.txt
    seed_messages.sql, seed.py, smoke.py, latency.py, history_bench.py,
    unread_bench.py, flood.py, load_connections.py, failover.py
  tests/                  pytest tests T-01 to T-33: section 16.1
    conftest.py
  pytest.ini
  docs/                   decisions.md, openapi.yaml, live-protocol.md, owasp.md, performance.md,
                          explain-history.txt, scaling-notes.md, as-built.md, diagrams/ (copies of the .drawio files)
```

### 8.2 `.gitignore`, `.gitattributes`, `.dockerignore`

`.gitignore`:

```gitignore
.env
.venv/
__pycache__/
.pytest_cache/
web/node_modules/
web/dist/
backend/bin/
backend/obj/
backend/chat
*.log
```

`.gitattributes` (shell scripts must keep Unix line endings, or the database container fails with `/bin/sh: ... not found` on Windows):

```gitattributes
*.sh text eol=lf
*.sql text eol=lf
*.yml text eol=lf
*.conf text eol=lf
```

`backend/.dockerignore`:

```text
bin/
obj/
.venv/
__pycache__/
*.log
```

### 8.3 `.env.example`

Copy it: Windows PowerShell `Copy-Item .env.example .env`; macOS and Linux `cp .env.example .env`. Keys are explained in 6.3.

```dotenv
# Disposable local practice only. Never reuse these values for a real system.
POSTGRES_DB=chat
POSTGRES_USER=chat_owner
POSTGRES_PASSWORD=chat_owner_local_only
CHAT_APP_PASSWORD=chat_app_local_only
POSTGRES_PORT=5432
KEYCLOAK_ADMIN=kcadmin
KEYCLOAK_ADMIN_PASSWORD=kcadmin_local_only
CHAT1_PORT=8101
CHAT2_PORT=8102
# Stack B: ./web/dist/chat-web/browser
WEB_DIST_DIR=./web/dist
ALLOWED_ORIGINS=http://localhost:8080
OIDC_ISSUER=http://localhost:8180/realms/chat
OIDC_AUDIENCE=chat-api
OIDC_JWKS_URL=http://keycloak:8080/realms/chat/protocol/openid-connect/certs
OIDC_METADATA_URL=http://keycloak:8080/realms/chat/.well-known/openid-configuration
LOG_LEVEL=info
```

### 8.4 `docker-compose.yml`

```yaml
name: p03chat

services:
  db:
    image: postgres:17-alpine
    environment:
      POSTGRES_DB: ${POSTGRES_DB}
      POSTGRES_USER: ${POSTGRES_USER}
      POSTGRES_PASSWORD: ${POSTGRES_PASSWORD}
      CHAT_APP_PASSWORD: ${CHAT_APP_PASSWORD}
    ports:
      - "127.0.0.1:${POSTGRES_PORT:-5432}:5432"
    volumes:
      - pg_data:/var/lib/postgresql/data
      - ./db/init:/docker-entrypoint-initdb.d:ro
      - ./db/migrations:/migrations:ro
    healthcheck:
      test: ["CMD-SHELL", "pg_isready -h 127.0.0.1 -U $$POSTGRES_USER -d $$POSTGRES_DB"]
      interval: 3s
      timeout: 3s
      retries: 30
      start_period: 5s

  keycloak:
    image: quay.io/keycloak/keycloak:26.8.2
    command: ["start-dev", "--import-realm"]
    environment:
      KC_BOOTSTRAP_ADMIN_USERNAME: ${KEYCLOAK_ADMIN}
      KC_BOOTSTRAP_ADMIN_PASSWORD: ${KEYCLOAK_ADMIN_PASSWORD}
      KC_HOSTNAME: http://localhost:8180
      KC_HOSTNAME_BACKCHANNEL_DYNAMIC: "true"
      KC_HEALTH_ENABLED: "true"
    ports:
      - "127.0.0.1:8180:8080"
    volumes:
      - ./keycloak/realm-chat.json:/opt/keycloak/data/import/realm-chat.json:ro
    healthcheck:
      test: ["CMD", "bash", "-c", "exec 3<>/dev/tcp/127.0.0.1/9000 && printf 'GET /health/ready HTTP/1.1\\r\\nHost: localhost\\r\\nConnection: close\\r\\n\\r\\n' >&3 && read -r status <&3 && [[ $$status == *' 200 '* ]]"]
      interval: 5s
      timeout: 5s
      retries: 60
      start_period: 30s

  chat-1:
    build: ./backend
    depends_on:
      db:
        condition: service_healthy
    environment:
      INSTANCE_ID: chat-1
      DATABASE_URL: postgres://chat_app:${CHAT_APP_PASSWORD}@db:5432/${POSTGRES_DB}
      DB_POOL_MAX: "20"
      ALLOWED_ORIGINS: ${ALLOWED_ORIGINS}
      OIDC_ISSUER: ${OIDC_ISSUER}
      OIDC_AUDIENCE: ${OIDC_AUDIENCE}
      OIDC_JWKS_URL: ${OIDC_JWKS_URL}
      OIDC_METADATA_URL: ${OIDC_METADATA_URL}
      LOG_LEVEL: ${LOG_LEVEL:-info}
    ports:
      - "127.0.0.1:${CHAT1_PORT:-8101}:8000"
    stop_grace_period: 15s

  chat-2:
    build: ./backend
    depends_on:
      db:
        condition: service_healthy
    environment:
      INSTANCE_ID: chat-2
      DATABASE_URL: postgres://chat_app:${CHAT_APP_PASSWORD}@db:5432/${POSTGRES_DB}
      DB_POOL_MAX: "20"
      ALLOWED_ORIGINS: ${ALLOWED_ORIGINS}
      OIDC_ISSUER: ${OIDC_ISSUER}
      OIDC_AUDIENCE: ${OIDC_AUDIENCE}
      OIDC_JWKS_URL: ${OIDC_JWKS_URL}
      OIDC_METADATA_URL: ${OIDC_METADATA_URL}
      LOG_LEVEL: ${LOG_LEVEL:-info}
    ports:
      - "127.0.0.1:${CHAT2_PORT:-8102}:8000"
    stop_grace_period: 15s

  proxy:
    image: nginx:1.30.8-alpine
    depends_on:
      - chat-1
      - chat-2
    ports:
      - "127.0.0.1:8080:80"
    volumes:
      - ./proxy/nginx.conf:/etc/nginx/nginx.conf:ro
      - ${WEB_DIST_DIR:-./web/dist}:/usr/share/nginx/html:ro

volumes:
  pg_data:
```

Key by key:
- `name: p03chat` fixes the compose project name, so containers, the network (`p03chat_default`) and the volume (`p03chat_pg_data`) carry this prefix and cleanup can find them.
- `db`: `pg_isready` is the readiness probe; `./db/init` runs once, on an empty `pg_data` volume (section 8.5); `./db/migrations` is mounted so the init script and later `psql` commands read the same files.
- `keycloak`: `start-dev --import-realm` loads `realm-chat.json` at start; `KC_HOSTNAME` makes the token `iss` equal `http://localhost:8180/realms/chat` for every caller, while `KC_HOSTNAME_BACKCHANNEL_DYNAMIC` lets the backends reach it as `keycloak:8080` inside the network. The health check reads the first line of the answer of `/health/ready` on the management port 9000 (not published) using only `bash`, because the image has no `curl`; `$$` stops compose from expanding `$status`. Development mode is for local practice only.
- `chat-1` and `chat-2` are identical except `INSTANCE_ID` and the published host port. `DATABASE_URL` uses the runtime role `chat_app`, never the owner. `stop_grace_period: 15s` gives the graceful shutdown of R-18 time to finish.
- `proxy`: nginx 1.30.8 (stable branch); the config and the web client are mounted read-only.

### 8.5 Database init scripts

`db/init/00-roles.sh` creates the runtime role (the password comes from the environment, so no secret is in git):

```sh
#!/bin/sh
set -eu
psql -v ON_ERROR_STOP=1 -v app_password="$CHAT_APP_PASSWORD" \
  --username "$POSTGRES_USER" --dbname "$POSTGRES_DB" <<'SQL'
CREATE ROLE chat_app LOGIN PASSWORD :'app_password';
SQL
```

`db/init/01-migrate.sh` applies every migration in file-name order:

```sh
#!/bin/sh
set -eu
for f in /migrations/*.sql; do
  echo "applying $f"
  psql -v ON_ERROR_STOP=1 --username "$POSTGRES_USER" --dbname "$POSTGRES_DB" -f "$f"
done
```

Both run only when the `pg_data` volume is empty (decision D-13). On macOS and Linux make them executable once, because the database image runs a non-executable `.sh` file by sourcing it into its own shell, where `set -eu` can stop the start-up: `chmod +x db/init/00-roles.sh db/init/01-migrate.sh`, then `git update-index --chmod=+x db/init/00-roles.sh db/init/01-migrate.sh` after the first `git add`. On Windows nothing is needed (Docker Desktop mounts the files as executable). To apply a migration you added later without losing data (run in the project folder):

```text
docker compose exec -T db sh -c 'psql -v ON_ERROR_STOP=1 -U "$POSTGRES_USER" -d "$POSTGRES_DB" -f /migrations/0003_name.sql'
```

To start again from empty: `docker compose down -v --remove-orphans`, then `docker compose up -d --build`.
The last statements of `0001_schema.sql` must grant `chat_app` `SELECT, INSERT, UPDATE, DELETE` on all tables and `USAGE` on all sequences in schema `public`, and nothing else. A later migration that creates a table repeats the grant for that table.

### 8.6 `proxy/nginx.conf`

```nginx
worker_processes auto;

events {
  worker_connections 4096;
}

http {
  include /etc/nginx/mime.types;
  default_type application/octet-stream;
  server_tokens off;

  map $http_upgrade $connection_upgrade {
    default upgrade;
    ''      close;
  }

  upstream chat_backend {
    server chat-1:8000 max_fails=1 fail_timeout=5s;
    server chat-2:8000 max_fails=1 fail_timeout=5s;
  }

  server {
    listen 80;
    client_max_body_size 64k;

    add_header X-Content-Type-Options "nosniff" always;
    add_header Referrer-Policy "no-referrer" always;
    add_header Content-Security-Policy "default-src 'self'; connect-src 'self' ws://localhost:8080 http://localhost:8180; style-src 'self' 'unsafe-inline'; frame-ancestors 'none'; base-uri 'self'; form-action 'self'" always;

    location /api/ {
      proxy_pass http://chat_backend/;
      proxy_http_version 1.1;
      proxy_set_header Host $host;
      proxy_set_header X-Forwarded-For $proxy_add_x_forwarded_for;
      proxy_set_header X-Forwarded-Proto $scheme;
      proxy_connect_timeout 2s;
    }

    location = /health {
      proxy_pass http://chat_backend;
      proxy_connect_timeout 2s;
    }

    location = /live {
      proxy_pass http://chat_backend;
      proxy_http_version 1.1;
      proxy_set_header Upgrade $http_upgrade;
      proxy_set_header Connection $connection_upgrade;
      proxy_set_header Host $host;
      proxy_set_header X-Forwarded-For $proxy_add_x_forwarded_for;
      proxy_read_timeout 75s;
      proxy_send_timeout 75s;
      proxy_buffering off;
      proxy_connect_timeout 2s;
    }

    location / {
      root /usr/share/nginx/html;
      try_files $uri /index.html;
    }
  }
}
```

Key by key:
- `map` sets the `Connection` header to `upgrade` only when the browser asked for an upgrade (WebSocket handshake).
- `upstream`: two servers, round robin; `max_fails=1 fail_timeout=5s` skips a stopped instance for 5 s after one failed connect (R-18). nginx resolves the names `chat-1` and `chat-2` once at start: after `docker compose start chat-1` run `docker compose restart proxy` if requests return 502.
- `/api/` strips the prefix: `/api/channels` reaches the backend as `/channels` (the trailing `/` in `proxy_pass` does this).
- `/live` keeps the query string (the ticket). `proxy_read_timeout 75s` closes a connection that is silent for 75 s; the client heartbeat every 10 s keeps it open (heartbeat timeout of the server is 45 s, section 11.4).
- `proxy_buffering off` sends frames immediately.
- The CSP allows scripts, images and fonts only from the same origin, and connections to the same origin, the WebSocket and Keycloak. `style-src 'unsafe-inline'` is there because Angular injects component styles; scripts stay locked.
- `location /` serves the built client (decision D-12); unknown paths return `index.html`.

### 8.7 `keycloak/realm-chat.json`

Realm `chat` with realm roles `member`, `moderator`, `admin`, the client scopes Keycloak 26 needs, four clients and six users. All passwords are fake and for local use only.

```json
{
  "realm": "chat",
  "displayName": "Brightwater Chat",
  "enabled": true,
  "sslRequired": "external",
  "registrationAllowed": false,
  "resetPasswordAllowed": false,
  "editUsernameAllowed": false,
  "loginWithEmailAllowed": true,
  "duplicateEmailsAllowed": false,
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
  "roles": {
    "realm": [
      { "name": "member", "description": "Uses the chat" },
      { "name": "moderator", "description": "Deletes messages in channels they belong to and reads the moderation log" },
      { "name": "admin", "description": "Changes settings and reads metrics" }
    ]
  },
  "clientScopes": [
    {
      "name": "basic",
      "protocol": "openid-connect",
      "attributes": { "include.in.token.scope": "false", "display.on.consent.screen": "false" },
      "protocolMappers": [
        { "name": "sub", "protocol": "openid-connect", "protocolMapper": "oidc-sub-mapper", "consentRequired": false,
          "config": { "access.token.claim": "true", "introspection.token.claim": "true" } }
      ]
    },
    {
      "name": "profile",
      "protocol": "openid-connect",
      "attributes": { "include.in.token.scope": "true", "display.on.consent.screen": "true" },
      "protocolMappers": [
        { "name": "full name", "protocol": "openid-connect", "protocolMapper": "oidc-full-name-mapper", "consentRequired": false,
          "config": { "access.token.claim": "true", "id.token.claim": "true", "userinfo.token.claim": "true", "introspection.token.claim": "true" } },
        { "name": "username", "protocol": "openid-connect", "protocolMapper": "oidc-usermodel-attribute-mapper", "consentRequired": false,
          "config": { "user.attribute": "username", "claim.name": "preferred_username", "jsonType.label": "String",
                      "access.token.claim": "true", "id.token.claim": "true", "userinfo.token.claim": "true", "introspection.token.claim": "true" } }
      ]
    },
    {
      "name": "email",
      "protocol": "openid-connect",
      "attributes": { "include.in.token.scope": "true", "display.on.consent.screen": "true" },
      "protocolMappers": [
        { "name": "email", "protocol": "openid-connect", "protocolMapper": "oidc-usermodel-attribute-mapper", "consentRequired": false,
          "config": { "user.attribute": "email", "claim.name": "email", "jsonType.label": "String",
                      "access.token.claim": "true", "id.token.claim": "true", "userinfo.token.claim": "true", "introspection.token.claim": "true" } }
      ]
    },
    {
      "name": "roles",
      "protocol": "openid-connect",
      "attributes": { "include.in.token.scope": "false", "display.on.consent.screen": "false" },
      "protocolMappers": [
        { "name": "realm roles", "protocol": "openid-connect", "protocolMapper": "oidc-usermodel-realm-role-mapper", "consentRequired": false,
          "config": { "claim.name": "realm_access.roles", "jsonType.label": "String", "multivalued": "true",
                      "access.token.claim": "true", "introspection.token.claim": "true" } }
      ]
    },
    {
      "name": "web-origins",
      "protocol": "openid-connect",
      "attributes": { "include.in.token.scope": "false", "display.on.consent.screen": "false" },
      "protocolMappers": [
        { "name": "allowed web origins", "protocol": "openid-connect", "protocolMapper": "oidc-allowed-origins-mapper", "consentRequired": false,
          "config": { "access.token.claim": "true", "introspection.token.claim": "true" } }
      ]
    },
    {
      "name": "chat-api-audience",
      "protocol": "openid-connect",
      "attributes": { "include.in.token.scope": "false", "display.on.consent.screen": "false" },
      "protocolMappers": [
        { "name": "chat-api-audience", "protocol": "openid-connect", "protocolMapper": "oidc-audience-mapper", "consentRequired": false,
          "config": { "included.client.audience": "chat-api", "id.token.claim": "false", "access.token.claim": "true", "introspection.token.claim": "true" } }
      ]
    }
  ],
  "clients": [
    {
      "clientId": "chat-web",
      "name": "Chat web client",
      "enabled": true,
      "protocol": "openid-connect",
      "publicClient": true,
      "standardFlowEnabled": true,
      "implicitFlowEnabled": false,
      "directAccessGrantsEnabled": false,
      "serviceAccountsEnabled": false,
      "fullScopeAllowed": true,
      "redirectUris": ["http://localhost:8080/*"],
      "webOrigins": ["http://localhost:8080"],
      "attributes": {
        "pkce.code.challenge.method": "S256",
        "post.logout.redirect.uris": "http://localhost:8080/*"
      },
      "defaultClientScopes": ["basic", "profile", "email", "roles", "web-origins", "chat-api-audience"],
      "optionalClientScopes": []
    },
    {
      "clientId": "chat-smoke",
      "name": "Scripts and tests (password grant, 1 hour tokens)",
      "description": "Used only by scripts/ and tests/. Never use the password grant in an app.",
      "enabled": true,
      "protocol": "openid-connect",
      "publicClient": true,
      "standardFlowEnabled": false,
      "implicitFlowEnabled": false,
      "directAccessGrantsEnabled": true,
      "serviceAccountsEnabled": false,
      "fullScopeAllowed": true,
      "attributes": { "access.token.lifespan": "3600" },
      "defaultClientScopes": ["basic", "profile", "email", "roles", "chat-api-audience"],
      "optionalClientScopes": []
    },
    {
      "clientId": "chat-smoke-short",
      "name": "Expiry test only (password grant, 60 second tokens)",
      "enabled": true,
      "protocol": "openid-connect",
      "publicClient": true,
      "standardFlowEnabled": false,
      "implicitFlowEnabled": false,
      "directAccessGrantsEnabled": true,
      "serviceAccountsEnabled": false,
      "fullScopeAllowed": true,
      "attributes": { "access.token.lifespan": "60" },
      "defaultClientScopes": ["basic", "profile", "email", "roles", "chat-api-audience"],
      "optionalClientScopes": []
    },
    {
      "clientId": "chat-api",
      "name": "Chat API (resource server)",
      "description": "Only the audience of access tokens. Backends validate tokens; they never sign in with this client.",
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
    }
  ],
  "users": [
    { "id": "a0000000-0000-4000-8000-000000000001", "username": "lena", "email": "lena@brightwater.test", "emailVerified": true,
      "firstName": "Lena", "lastName": "Voss", "enabled": true,
      "credentials": [{ "type": "password", "value": "lena-local-fake", "temporary": false }], "realmRoles": ["member"] },
    { "id": "a0000000-0000-4000-8000-000000000002", "username": "omar", "email": "omar@brightwater.test", "emailVerified": true,
      "firstName": "Omar", "lastName": "Haddad", "enabled": true,
      "credentials": [{ "type": "password", "value": "omar-local-fake", "temporary": false }], "realmRoles": ["member"] },
    { "id": "a0000000-0000-4000-8000-000000000003", "username": "yuki", "email": "yuki@brightwater.test", "emailVerified": true,
      "firstName": "Yuki", "lastName": "Tanaka", "enabled": true,
      "credentials": [{ "type": "password", "value": "yuki-local-fake", "temporary": false }], "realmRoles": ["member", "moderator"] },
    { "id": "a0000000-0000-4000-8000-000000000004", "username": "priya", "email": "priya@brightwater.test", "emailVerified": true,
      "firstName": "Priya", "lastName": "Nair", "enabled": true,
      "credentials": [{ "type": "password", "value": "priya-local-fake", "temporary": false }], "realmRoles": ["member", "admin"] },
    { "id": "a0000000-0000-4000-8000-000000000005", "username": "nora", "email": "nora@brightwater.test", "emailVerified": true,
      "firstName": "Nora", "lastName": "Lund", "enabled": true,
      "credentials": [{ "type": "password", "value": "nora-local-fake", "temporary": false }], "realmRoles": ["member"] },
    { "id": "a0000000-0000-4000-8000-000000000006", "username": "load", "email": "load@brightwater.test", "emailVerified": true,
      "firstName": "Load", "lastName": "Tester", "enabled": true,
      "credentials": [{ "type": "password", "value": "load-local-fake", "temporary": false }], "realmRoles": ["member"] }
  ]
}
```

What each block does:
- Realm keys: sign-in by e-mail or user name; brute-force protection locks a user for 60 s after 5 wrong passwords (a script that guesses passwords is slowed); `accessTokenLifespan` 300 s is the lifetime of web tokens; refresh tokens rotate (`revokeRefreshToken`).
- Client scopes: `basic` adds `sub` (the user id, which equals `app_user.id`); `profile` adds `name` (display name) and `preferred_username`; `email` adds `email`; `roles` adds `realm_access.roles`; `web-origins` allows browser calls from the client origin; `chat-api-audience` adds `chat-api` to `aud`.
- `chat-web`: public client, authorization code flow with PKCE (`S256`), redirect only to `http://localhost:8080/`.
- `chat-smoke`: password grant for scripts, 3,600 s tokens, so the 10-minute load test needs no refresh. `chat-smoke-short`: 60 s tokens, used only by T-10.
- `chat-api`: never signs in; it exists so tokens can carry its name in `aud`.
- Users: the ids are fixed so `0002_seed_base.sql` can insert the same ids into `app_user`. Display name = first and last name.

| Username | Password | Realm roles |
|----------|----------|-------------|
| `lena` | `lena-local-fake` | member |
| `omar` | `omar-local-fake` | member |
| `yuki` | `yuki-local-fake` | member, moderator |
| `priya` | `priya-local-fake` | member, admin |
| `nora` | `nora-local-fake` | member |
| `load` | `load-local-fake` | member |

**Get a token** (the first thing to try once Keycloak runs). Windows PowerShell:

```powershell
$resp = curl.exe -s -X POST http://localhost:8180/realms/chat/protocol/openid-connect/token -d grant_type=password -d client_id=chat-smoke -d username=lena -d password=lena-local-fake | ConvertFrom-Json
$env:TOKEN = $resp.access_token
$resp.expires_in
```

macOS and Linux:

```sh
export TOKEN=$(curl -s -X POST http://localhost:8180/realms/chat/protocol/openid-connect/token -d grant_type=password -d client_id=chat-smoke -d username=lena -d password=lena-local-fake | python3 -c "import sys, json; print(json.load(sys.stdin)['access_token'])")
```

You see `3600` (Windows) or no output (macOS and Linux). Typical failure: `invalid_grant` means the realm was not imported (run `docker compose logs keycloak` and look for a line that mentions importing realm `chat`; typical message: `Realm 'chat' imported`); `Connection refused` means Keycloak is still starting (wait for `docker compose ps` to show `healthy`).

### 8.8 Start, stop, clean up

| Action | Command (project folder, any shell) | What you see |
|--------|--------------------------------------|--------------|
| Start everything | `docker compose up -d --build` | Builds `chat-1` and `chat-2`, starts five containers; `docker compose ps` lists `db` and `keycloak` as `healthy` (Keycloak takes up to 90 s) and `chat-1`, `chat-2`, `proxy` as `running` |
| Watch logs | `docker compose logs -f chat-1` | JSON log lines of section 12.9 |
| Stop one instance | `docker compose stop chat-1` | `Container p03chat-chat-1-1 Stopped` |
| Start it again | `docker compose start chat-1` then `docker compose restart proxy` | Both `Started` |
| Stop and remove everything | `docker compose down -v --remove-orphans --rmi local` | Containers, network `p03chat_default`, volume `p03chat_pg_data` and the two locally built images are removed; pulled images (`postgres`, `keycloak`, `nginx`) stay as a cache |

## 9. Data model

**Diagram 3: Data model.** Open [diagrams/03-data-model.drawio](diagrams/03-data-model.drawio) (VS Code extension "Draw.io Integration", id `hediet.vscode-drawio`, or drag the file onto https://app.diagrams.net).

How to read it:
- One box per table (10 tables); the first lines are keys: PK primary key, FK foreign key, UQ unique.
- Blue boxes are the core chat tables, grey boxes are supporting tables.
- A line ends in a crow's foot on the "many" side; the label names the relationship (for example `message` "contains" belongs to one `channel`).
- Foreign keys not drawn (to keep the picture readable) are listed in the tables below: `channel.created_by`, `message.deleted_by`, `notification.channel_id`, `moderation_entry.channel_id`, `app_setting.updated_by`.

Rules for every table: names are `snake_case`; ids are `uuid` (generated with `gen_random_uuid()`) unless stated; times are `timestamptz` and
always UTC; text is UTF-8; PostgreSQL 17. Write the schema in `db/migrations/0001_schema.sql` from the tables below, creating the tables in this order (a table must exist before another references it): `app_user`, `channel`, `channel_member`, `message`, `digest_record`, `notification`, `moderation_entry`, `live_ticket`, `presence`, `app_setting`.

### 9.1 Tables

**`app_user`**: mirror of the Keycloak user.

| Column | Type | Null | Default | Constraint and note |
|--------|------|------|---------|---------------------|
| `id` | uuid | no | none | Primary key; equals the token claim `sub` |
| `username` | text | no | none | Unique; check matches `^[a-z0-9][a-z0-9._-]{1,30}[a-z0-9]$` (3 to 32 characters, lower case); from claim `preferred_username` |
| `display_name` | text | no | none | Check length 1 to 80; from claim `name`, or `username` if the claim is missing |
| `do_not_disturb` | boolean | no | `false` | Changed by `PATCH /me` |
| `created_at` | timestamptz | no | `now()` | |

**`channel`**

| Column | Type | Null | Default | Constraint and note |
|--------|------|------|---------|---------------------|
| `id` | uuid | no | `gen_random_uuid()` | Primary key |
| `kind` | text | no | none | Check in (`public`, `private`, `direct`) |
| `name` | text | yes | none | Unique (index `channel_name_uq`); check matches `^[a-z0-9][a-z0-9-]{1,39}$`; null for `direct` |
| `direct_key` | text | yes | none | Unique (index `channel_direct_key_uq`); only for `direct`: the two user ids as lower-case text, sorted ascending, joined by `:` |
| `topic` | text | no | `''` | Check length at most 200 |
| `last_seq` | bigint | no | `0` | Check at least 0; highest sequence number handed out |
| `created_by` | uuid | no | none | Foreign key `app_user(id)` ON DELETE RESTRICT |
| `created_at` | timestamptz | no | `now()` | |

Table check: (`kind = 'direct'` and `name` is null and `direct_key` is not null) or (`kind <> 'direct'` and `name` is not null and `direct_key` is null).

**`channel_member`**: primary key (`channel_id`, `user_id`).

| Column | Type | Null | Default | Constraint and note |
|--------|------|------|---------|---------------------|
| `channel_id` | uuid | no | none | Foreign key `channel(id)` ON DELETE CASCADE |
| `user_id` | uuid | no | none | Foreign key `app_user(id)` ON DELETE CASCADE |
| `role` | text | no | `'member'` | Check in (`owner`, `member`) |
| `muted` | boolean | no | `false` | |
| `last_read_seq` | bigint | no | `0` | Check at least 0; the read marker (decision D-06) |
| `joined_at` | timestamptz | no | `now()` | |

**`message`**

| Column | Type | Null | Default | Constraint and note |
|--------|------|------|---------|---------------------|
| `id` | uuid | no | `gen_random_uuid()` | Primary key |
| `channel_id` | uuid | no | none | Foreign key `channel(id)` ON DELETE CASCADE |
| `seq` | bigint | no | none | Check at least 1; unique with `channel_id` (index `message_channel_seq_uq`) |
| `author_id` | uuid | no | none | Foreign key `app_user(id)` ON DELETE RESTRICT |
| `client_message_id` | uuid | no | none | Unique with `author_id` (index `message_author_client_uq`) |
| `body` | text | yes | none | Null only when deleted |
| `created_at` | timestamptz | no | `now()` | |
| `deleted_at` | timestamptz | yes | none | Set by delete |
| `deleted_by` | uuid | yes | none | Foreign key `app_user(id)` ON DELETE RESTRICT |

Table check: (`deleted_at` is null and `body` is not null and `char_length(body)` between 1 and 4000) or (`deleted_at` is not null and `body` is null).

**`notification`**

| Column | Type | Null | Default | Constraint and note |
|--------|------|------|---------|---------------------|
| `id` | bigint | no | identity (generated always) | Primary key; also the pagination cursor |
| `user_id` | uuid | no | none | Recipient; foreign key `app_user(id)` ON DELETE CASCADE |
| `message_id` | uuid | no | none | Foreign key `message(id)` ON DELETE CASCADE |
| `channel_id` | uuid | no | none | Foreign key `channel(id)` ON DELETE CASCADE (copied from the message for fast unread counts) |
| `kind` | text | no | `'mention'` | Check equals `mention` (D-17) |
| `created_at` | timestamptz | no | `now()` | |
| `delivered_live_at` | timestamptz | yes | none | Set when pushed to a live connection |
| `read_at` | timestamptz | yes | none | |
| `suppressed` | boolean | no | `false` | True when the recipient had do-not-disturb on |
| `digest_id` | uuid | yes | none | Foreign key `digest_record(id)` ON DELETE SET NULL |

Unique (`user_id`, `message_id`, `kind`).

**`digest_record`**: the fake e-mail sink.

| Column | Type | Null | Default | Constraint and note |
|--------|------|------|---------|---------------------|
| `id` | uuid | no | `gen_random_uuid()` | Primary key |
| `user_id` | uuid | no | none | Foreign key `app_user(id)` ON DELETE CASCADE |
| `created_at` | timestamptz | no | `now()` | |
| `subject` | text | no | none | Format in section 12.5 |
| `body` | text | no | none | Format in section 12.5 |
| `notification_count` | integer | no | none | Check at least 1 |

**`moderation_entry`**: audit log of deletes.

| Column | Type | Null | Default | Constraint and note |
|--------|------|------|---------|---------------------|
| `id` | bigint | no | identity (generated always) | Primary key; pagination cursor |
| `actor_id` | uuid | no | none | Foreign key `app_user(id)` ON DELETE RESTRICT |
| `actor_role` | text | no | none | Check in (`author`, `moderator`) |
| `action` | text | no | none | Check equals `delete_message` |
| `channel_id` | uuid | no | none | Foreign key `channel(id)` ON DELETE CASCADE |
| `message_id` | uuid | no | none | Foreign key `message(id)` ON DELETE CASCADE |
| `seq` | bigint | no | none | Sequence of the deleted message |
| `reason` | text | yes | none | Check length at most 200 |
| `created_at` | timestamptz | no | `now()` | |

**`live_ticket`**: one-time connection tickets (D-02).

| Column | Type | Null | Default | Constraint and note |
|--------|------|------|---------|---------------------|
| `ticket_hash` | bytea | no | none | Primary key; SHA-256 of the ticket (32 bytes, check `octet_length = 32`); the ticket itself is never stored |
| `user_id` | uuid | no | none | Foreign key `app_user(id)` ON DELETE CASCADE |
| `token_exp` | timestamptz | no | none | The `exp` of the access token that requested the ticket |
| `expires_at` | timestamptz | no | none | `now()` plus 30 s at insert |
| `used_at` | timestamptz | yes | none | Set on first use |

**`presence`**

| Column | Type | Null | Default | Constraint and note |
|--------|------|------|---------|---------------------|
| `user_id` | uuid | no | none | Primary key; foreign key `app_user(id)` ON DELETE CASCADE |
| `state` | text | no | none | Check in (`online`, `away`, `offline`) |
| `last_heartbeat_at` | timestamptz | no | none | |
| `instance_id` | text | no | none | Instance that wrote the row last |

**`app_setting`**: limits and timings (section 9.3).

| Column | Type | Null | Default | Constraint and note |
|--------|------|------|---------|---------------------|
| `key` | text | no | none | Primary key |
| `value` | integer | no | none | Range per key in section 9.3, enforced by the API |
| `updated_at` | timestamptz | no | `now()` | |
| `updated_by` | uuid | yes | none | Foreign key `app_user(id)` ON DELETE SET NULL |

### 9.2 Indexes

| Index | Table and columns | Kind | The query it serves |
|-------|-------------------|------|---------------------|
| `message_channel_seq_uq` | `message (channel_id, seq)` | unique | History page, replay, gap fill, sequence lookup (`WHERE channel_id = $1 AND seq < $2 ORDER BY seq DESC LIMIT 51`) |
| `message_author_client_uq` | `message (author_id, client_message_id)` | unique | Idempotent post lookup |
| `channel_name_uq` | `channel (name)` | unique | Name uniqueness, public channel list |
| `channel_direct_key_uq` | `channel (direct_key)` | unique | Find or create a direct channel |
| `channel_created_by_idx` | `channel (created_by, created_at)` | b-tree | Channels created in the last hour (limit R-15) |
| `channel_member_user_idx` | `channel_member (user_id)` | b-tree | "My channels", `GET /unread`, shared-channel lookup for presence |
| `notification_user_idx` | `notification (user_id, id DESC)` | b-tree | `GET /notifications` keyset page |
| `notification_unread_idx` | `notification (user_id, channel_id)` where `read_at is null` | partial | Mention counts in `GET /unread` |
| `notification_digest_idx` | `notification (user_id)` where `read_at is null and suppressed = false and delivered_live_at is null and digest_id is null` | partial | Digest pass |
| `notification_message_idx` | `notification (message_id)` | b-tree | Remove notifications of a deleted message |
| `digest_record_user_idx` | `digest_record (user_id, created_at DESC)` | b-tree | Last digest of a user, `GET /me/digests` |
| `presence_reaper_idx` | `presence (last_heartbeat_at)` where `state <> 'offline'` | partial | Reaper |
| `app_user_username_pattern_idx` | `app_user (username text_pattern_ops)` | b-tree | `GET /users?q=` prefix search |
| `live_ticket_expires_idx` | `live_ticket (expires_at)` | b-tree | Cleanup of old tickets |

### 9.3 Settings (`app_setting` rows)

Seeded by `0002_seed_base.sql`. Every instance re-reads the table every 5 s. `PUT /admin/settings` accepts only these keys and ranges.

| Key | Default | Allowed range | Unit | Used by |
|-----|---------|---------------|------|---------|
| `messages_per_window` | 20 | 1 to 100000 | messages | R-15 message limit |
| `messages_window_seconds` | 10 | 1 to 3600 | seconds | R-15 message limit window |
| `tickets_per_minute` | 5 | 1 to 100000 | tickets per 60 s | R-15 connection attempts |
| `connections_per_user` | 5 | 1 to 100000 | connections per instance | R-15 concurrent connections |
| `channels_per_hour` | 10 | 1 to 100000 | channels per 3600 s | R-15 channel creation |
| `mentions_per_message` | 10 | 1 to 50 | distinct mentions | Section 12.4 |
| `digest_offline_seconds` | 900 | 1 to 86400 | seconds | R-11 (D-19) |
| `digest_interval_seconds` | 60 | 1 to 3600 | seconds | Minimum time between two digest passes |

### 9.4 Base seed (`db/migrations/0002_seed_base.sql`)

- `app_user`: six rows with the ids, usernames and display names of section 8.7 (`a0000000-0000-4000-8000-00000000000N`, N = 1 to 6: `lena` Lena Voss, `omar` Omar Haddad, `yuki` Yuki Tanaka, `priya` Priya Nair, `nora` Nora Lund, `load` Load Tester), `do_not_disturb` false.
- `app_setting`: the eight rows of 9.3 with their defaults.
- Nothing else: channels and messages are created through the API (tests) or by the message seed (9.5).

### 9.5 Message seed (`scripts/seed_messages.sql`, run by `scripts/seed.py`)

Generated, never committed as data. Run it once on an empty database after migrations. Command (project folder; `seed.py` runs this and prints the counts):

```text
docker compose exec -T db sh -c 'psql -v ON_ERROR_STOP=1 -U "$POSTGRES_USER" -d "$POSTGRES_DB"' < scripts/seed_messages.sql
```

In PowerShell the `<` redirection is not supported: use `Get-Content scripts\seed_messages.sql -Raw | docker compose exec -T db sh -c 'psql -v ON_ERROR_STOP=1 -U "$POSTGRES_USER" -d "$POSTGRES_DB"'`.

The script must create exactly:

| Item | Count and rule |
|------|----------------|
| Extra users | 120 rows `user001` to `user120`, display name `User 001` to `User 120`, ids generated with `gen_random_uuid()`. They have no Keycloak account and never sign in |
| Channels | 50 public channels: `renders` and `team-01` to `team-49`, created by `omar`; `created_at` = (now at seed time) minus 91 days, so Omar has no channel created in the last hour (R-15); `last_seq` set to the message count at the end |
| Members | Every one of the 126 users (6 personas plus 120) is a member of all 50 channels. `omar` is `owner` of all 50; the others are `member`. `muted` false |
| Messages | `renders`: 608,000. Each `team-NN`: 8,000. Total 1,000,000 |
| Sequence | In every channel `seq` runs 1 to N with no holes |
| Author | Chosen uniformly at random from the 126 members, with `setseed(0.42)` called first so reruns give the same distribution |
| `created_at` | For message `seq` of N: (now at seed time minus 90 days) plus (`seq` / N) times 90 days, so time increases with `seq` |
| `body` | `'Seed message ' \|\| seq \|\| ' in ' \|\| channel name \|\| ' ' \|\| repeat('lorem ', 1 + (seq % 20))` (32 to 151 characters) |
| `client_message_id` | `gen_random_uuid()` |
| Read markers | `lena` in `renders`: `last_read_seq = 608000 - 17` (so unread is 17); `lena` in `team-NN`: `last_read_seq = 8000 - (NN % 10)`. Everyone else: `last_read_seq = last_seq` |
| After loading | `ANALYZE message;` so the planner knows the table size |

Check (run it): `docker compose exec -T db sh -c 'psql -U "$POSTGRES_USER" -d "$POSTGRES_DB" -tAc "select count(*) from message"'` prints `1000000`
(on a database with no other messages). Loading takes from under a minute to a few minutes depending on the machine. If it fails with `canceling statement due to ...` or a memory error, insert channel by channel instead of in one statement.

### 9.6 The queries that must be fast

| Query | Expected plan (from `EXPLAIN (ANALYZE, BUFFERS)`) |
|-------|---------------------------------------------------|
| History page: `SELECT ... FROM message m JOIN app_user u ON u.id = m.author_id WHERE m.channel_id = $1 AND m.seq < $2 ORDER BY m.seq DESC LIMIT 51` | An `Index Scan Backward using message_channel_seq_uq on message`; no `Seq Scan`, no `Sort` node; execution time well under 10 ms |
| Unread: join `channel_member` to `channel` for one user | `Index Scan` or `Bitmap Index Scan` on `channel_member_user_idx` (or the primary key); no scan of `message` |

## 10. REST API

The contract you write in `docs/openapi.yaml` (OpenAPI 3.1) is exactly this section.

### 10.1 Conventions

- **Base URLs:** browser and demos use `http://localhost:8080/api` (the proxy strips `/api`); scripts and tests also use `http://localhost:8101` and `http://localhost:8102` directly. Paths below are the backend paths (without `/api`).
- **Format:** JSON, UTF-8. Requests with a body must send `Content-Type: application/json` (else 415 `unsupported_media_type`). Maximum request body 64 KiB (else 413 `payload_too_large`). Unknown JSON fields are ignored; unknown fields never set server-owned values (API3).
- **Auth:** every route except `GET /health` and `GET /live` needs `Authorization: Bearer <access token>` (validation in section 13.1); `GET /live` is authenticated by its one-time ticket (section 11.1). Missing, malformed, expired or wrongly signed token: 401 `unauthenticated` with header `WWW-Authenticate: Bearer`. A valid token without realm role `member`: 403 `forbidden`.
- **Ids:** UUIDs, lower case. A malformed id in a path is 404 `not_found`.
- **Times:** ISO 8601 UTC with milliseconds and `Z`, for example `2026-12-08T06:48:13.349Z`.
- **Response headers on every response, including the 101 of `GET /live`:** `X-Instance` (the `INSTANCE_ID`) and `X-Request-Id` (the request's `X-Request-Id` if it is a UUID, else a new UUID).
- **Check order** (decides which error wins): 415, 413, 401, 403 role, 404 or 403 object and membership (D-15), then the 403 rules of the operation (`direct_channel_fixed` before `forbidden`), 400 or 422 validation, 429 rate limit, 409 business rule.
- **Pagination:** keyset only, no offsets. A cursor is a number (`seq` for messages, `id` for notifications and the moderation log).
- **Retries:** `GET` and `POST /channels/{id}/messages` (idempotent through `client_message_id`) may be retried; other writes may not be retried blindly.

**Shared objects**

| Object | Fields |
|--------|--------|
| UserRef | `id` (uuid), `username`, `display_name` |
| Message | `id`, `channel_id`, `seq` (integer), `author` (UserRef), `client_message_id`, `body` (string, or null when deleted), `created_at`, `deleted_at` (string or null) |
| Channel | `id`, `kind`, `name` (null for direct), `topic`, `last_seq`, `member_count`, `created_at`, `my_role` (`owner`, `member` or null when not a member), `muted` (boolean or null when not a member), `peer` (UserRef for `direct`, else null) |
| Member | `user_id`, `username`, `display_name`, `role`, `joined_at`, `muted` (boolean for yourself, null for others) |
| Notification | `id` (integer), `kind` (`mention`), `channel_id`, `message_id`, `seq`, `author` (UserRef), `excerpt`, `created_at`, `read_at` (or null), `suppressed` |

`excerpt`: the first 80 code points of the body with every line break replaced by a space, followed by `…` (U+2026) if the body was longer.

**Error body** (RFC 9457, content type `application/problem+json`), example for a rejected body:

```json
{
  "type": "urn:p03:problem:validation_failed",
  "title": "Validation failed",
  "status": 422,
  "code": "validation_failed",
  "detail": "1 field is invalid",
  "request_id": "7d9f0a52-1c6e-4f0e-9a58-2f6c7d5e2b11",
  "errors": [{ "field": "body", "message": "body must be 1 to 4000 characters" }]
}
```

`errors` appears only for 422. `retry_after_seconds` (integer) appears only for 429. `detail` never contains internals, SQL, stack traces or message bodies.

| Status | `code` | `title` | When |
|--------|--------|---------|------|
| 400 | `bad_request` | Bad request | Body is not valid JSON; for `GET /live`: handshake is malformed |
| 400 | `unsupported_protocol` | Unsupported protocol version | `GET /live` with `v` other than `1` |
| 401 | `unauthenticated` | Authentication required | Token problem |
| 401 | `invalid_ticket` | Invalid ticket | Ticket unknown, used or expired |
| 403 | `forbidden` | Forbidden | Missing role, or channel role too low |
| 403 | `not_a_member` | Not a member | Public channel the caller has not joined (messages, read marker, post, members, presence) |
| 403 | `origin_not_allowed` | Origin not allowed | WebSocket handshake with an `Origin` not in `ALLOWED_ORIGINS` (also when the header is missing) |
| 403 | `direct_channel_fixed` | Direct channels cannot change | Add, remove or patch a direct channel |
| 404 | `not_found` | Not found | Unknown route or malformed id |
| 404 | `channel_not_found` | Channel not found | Unknown channel, or a private or direct channel the caller is not in |
| 404 | `message_not_found` | Message not found | Unknown message, or one in a private or direct channel the caller is not in |
| 404 | `user_not_found` | User not found | Unknown `user_id` |
| 405 | `method_not_allowed` | Method not allowed | Wrong method; header `Allow` lists the right ones |
| 409 | `channel_name_taken` | Channel name taken | Name already used |
| 409 | `client_message_id_reused` | Client message id reused | Same `client_message_id` by the same author in a different channel |
| 409 | `last_owner` | Last owner | Removing or demoting the only owner |
| 409 | `channel_full` | Channel full | Channel already has 200 members |
| 409 | `membership_limit` | Membership limit | User already belongs to 100 channels |
| 413 | `payload_too_large` | Payload too large | Body over 64 KiB |
| 415 | `unsupported_media_type` | Unsupported media type | Not `application/json` |
| 422 | `validation_failed` | Validation failed | Any field rule broken |
| 429 | `rate_limited` | Rate limit exceeded | Message, ticket or channel-creation limit; header `Retry-After` |
| 429 | `connection_limit` | Too many connections | The user already has `connections_per_user` sockets on this instance; header `Retry-After: 5` |
| 500 | `internal_error` | Internal error | Anything unexpected; logged with `request_id` |
| 503 | `unavailable` | Service unavailable | `GET /health` when the database or the bus is down; any route when the signing keys cannot be fetched and none are cached (13.1) |

### 10.2 Operations

| Id | Method and path | Who | Success |
|----|-----------------|-----|---------|
| O-01 | `GET /health` | public | 200 |
| O-02 | `GET /me` | member | 200 |
| O-03 | `PATCH /me` | member | 200 |
| O-04 | `GET /me/digests` | member (own records) | 200 |
| O-05 | `GET /users` | member | 200 |
| O-06 | `GET /channels` | member | 200 |
| O-07 | `POST /channels` | member | 201 |
| O-08 | `POST /direct-channels` | member | 201 new, 200 existing |
| O-09 | `GET /channels/{channelId}` | member (private and direct: channel members only) | 200 |
| O-10 | `PATCH /channels/{channelId}` | channel owner | 200 |
| O-11 | `GET /channels/{channelId}/members` | channel member | 200 |
| O-12 | `POST /channels/{channelId}/members` | see below | 201 new, 200 already a member |
| O-13 | `PATCH /channels/{channelId}/members/{userId}` | see below | 200 |
| O-14 | `DELETE /channels/{channelId}/members/{userId}` | self or channel owner | 204 |
| O-15 | `GET /channels/{channelId}/messages` | channel member | 200 |
| O-16 | `POST /channels/{channelId}/messages` | channel member | 201 new, 200 duplicate |
| O-17 | `DELETE /messages/{messageId}` | author, or moderator in the channel | 204 |
| O-18 | `PUT /channels/{channelId}/read` | channel member | 200 |
| O-19 | `GET /unread` | member | 200 |
| O-20 | `GET /channels/{channelId}/presence` | channel member | 200 |
| O-21 | `GET /notifications` | member (own) | 200 |
| O-22 | `POST /notifications/read` | member (own) | 200 |
| O-23 | `POST /live/tickets` | member | 201 |
| O-24 | `GET /live` (WebSocket upgrade) | ticket holder | 101 |
| O-25 | `GET /admin/settings` | admin | 200 |
| O-26 | `PUT /admin/settings` | admin | 200 |
| O-27 | `GET /admin/metrics` | admin | 200 |
| O-28 | `GET /moderation/log` | moderator or admin | 200 |

In paths, `{userId}` may be the literal `me` meaning the caller (O-13, O-14).

### 10.3 Operation details

**O-01 `GET /health`.** 200 `{"status":"ok","instance":"chat-1","database":"up","bus":"up"}` (`database` is up when a query `select 1` succeeds within 1 s; `bus` is up while the `LISTEN` connection is established). Otherwise 503 `unavailable` with the extra fields `database` and `bus` set to `up` or `down`.

**O-02 `GET /me`.** 200 `{"id","username","display_name","roles":["member"],"do_not_disturb":false}`; `roles` lists only the realm roles `member`, `moderator` and `admin` that the token contains; other realm roles in the token (Keycloak adds defaults such as `default-roles-chat`) are ignored. First sight of a user creates the `app_user` row from the claims `sub`, `preferred_username`, `name` (section 13.1).

**O-03 `PATCH /me`.** Body `{"do_not_disturb": true}` (boolean, required). 200 as O-02. Other types: 422.

**O-04 `GET /me/digests`.** Query `limit` (integer 1 to 100, default 20). 200 `{"items":[{"id","created_at","subject","body","notification_count"}]}` newest first.

**O-05 `GET /users`.** Query `q` (required, 2 to 32 characters; compared lower-case as a prefix of `username`), `limit` (1 to 50, default 20). 200 `{"items":[UserRef]}` ordered by `username`. Missing or short `q`: 422.

**O-06 `GET /channels`.** Query `scope` (`mine` default, or `public`), `limit` (1 to 200, default 100, only for `public`), `after` (a channel name, only for `public`). `mine`: every channel the caller belongs to (at most 100), ordered public, private, direct, then by name (direct: by the peer's `username`); `{"items":[Channel]}`. `public`: every public channel ordered by name after `after`; `{"items":[Channel],"next_after":"<name>"}` where `next_after` is null when there are no more.

**O-07 `POST /channels`.** Body `{"kind":"public" or "private","name":"renders","topic":"optional, at most 200"}`. `name` must match `^[a-z0-9][a-z0-9-]{1,39}$`. 201 Channel with `my_role` `owner`; the caller becomes a member with role `owner` and `last_read_seq` 0. 409 `channel_name_taken`, 409 `membership_limit`, 422, 429 `rate_limited` when the caller created `channels_per_hour` channels in the last 3600 s (counted from `channel.created_at`).

**O-08 `POST /direct-channels`.** Body `{"user_id":"<uuid>"}`. Finds or creates the `direct` channel of the pair (D-10) and makes both users members with role `member`. 201 when created, 200 when it existed; Channel with `peer` set. 422 when `user_id` equals the caller, 404 `user_not_found`.

**O-09 `GET /channels/{channelId}`.** Channel. A public channel is visible to every `member`-role user (`my_role` null when not joined); a private or direct channel the caller is not in is 404 `channel_not_found`.

**O-10 `PATCH /channels/{channelId}`.** Body with at least one of `name`, `topic` (same rules as O-07). 200 Channel. 403 `forbidden` for a non-owner member; 403 `direct_channel_fixed`; 409 `channel_name_taken`.

**O-11 `GET /channels/{channelId}/members`.** 200 `{"items":[Member]}` ordered by `joined_at`, then `user_id`. Never contains e-mail addresses.

**O-12 `POST /channels/{channelId}/members`.** Body `{"user_id":"<uuid>"}`. Allowed: anyone for themselves in a **public** channel (self-join); the channel owner for anyone in a public or private channel; nobody for a direct channel. New member: role `member`, `last_read_seq` = the channel's current `last_seq`, `muted` false. 201 Member; 200 Member if already a member. 403 `forbidden` (adding someone else without being owner, or joining a private channel yourself), 403 `direct_channel_fixed`, 404 `user_not_found`, 409 `channel_full`, 409 `membership_limit`. Publishes a bus event `member added`.

**O-13 `PATCH /channels/{channelId}/members/{userId}`.** Body with at least one of `{"muted": true}` (only for yourself, else 403 `forbidden`) and `{"role":"owner" or "member"}` (only by an owner, only for another member; demoting the last owner: 409 `last_owner`). 200 Member. 403 `direct_channel_fixed`.

**O-14 `DELETE /channels/{channelId}/members/{userId}`.** A user removes themselves (leave) or an owner removes someone else. 204. 409 `last_owner` when the last owner would leave; 403 `direct_channel_fixed`; 403 `forbidden` (non-owner removing another). Side effects in one transaction: the member row is deleted and that user's unread notifications for the channel are deleted; then a bus event `member removed` makes every instance unsubscribe that user's connections from the channel and send the `membership` frame (section 11.3).

**O-15 `GET /channels/{channelId}/messages`.** Query `before` (integer at least 1; omitted means newest), `limit` (integer 1 to 100, default 50). Returns messages with `seq < before` newest first. 200 `{"items":[Message],"next_before":<integer or null>,"latest_seq":<integer>}`. `next_before` is the `seq` of the last (oldest) item when older messages exist, else null; pass it as `before` for the next page. `latest_seq` is the channel's `last_seq`. Deleted messages appear as tombstones (`body` null, `deleted_at` set). Example: a channel with `last_seq` 100 and `limit=50` returns seq 100 to 51 and `next_before` 51; the next call returns seq 50 to 1 and `next_before` null.

**O-16 `POST /channels/{channelId}/messages`.** Body `{"client_message_id":"<uuid>","body":"<text>"}`; rules in section 12.1. 201 Message when new; 200 with the stored Message when the pair (author, `client_message_id`) already exists in this channel (the new `body` is ignored); 409 `client_message_id_reused` when it exists in another channel; 422; 429 `rate_limited`. The author, `seq` and `created_at` always come from the server.

**O-17 `DELETE /messages/{messageId}`.** Optional query `reason` (at most 200 characters). 204. Rules and effects in section 12.7. Deleting an already deleted message: 204, no second log entry. 403 `forbidden` when the caller is a channel member but neither the author nor a moderator.

**O-18 `PUT /channels/{channelId}/read`.** Body `{"seq": <integer at least 0>}`. Sets `last_read_seq` to `min(max(old, seq), channel.last_seq)` (never decreases), and marks as read the caller's mention notifications in this channel whose message `seq` is at most the new marker. 200 `{"channel_id","last_read_seq","unread","mentions"}`.

**O-19 `GET /unread`.** 200 `{"items":[{"channel_id","unread","mentions","last_seq","last_read_seq","muted"}]}` for every channel the caller belongs to, including zeros. `unread` = `last_seq - last_read_seq`; `mentions` = the caller's unread notifications in the channel.

**O-20 `GET /channels/{channelId}/presence`.** 200 `{"items":[{"user_id","state"}]}` for every member; `offline` when there is no `presence` row.

**O-21 `GET /notifications`.** Query `before` (notification id, exclusive; omitted means newest), `limit` (1 to 100, default 20). 200 `{"items":[Notification],"next_before":<id of the last item or null>}`, newest first, read and unread.

**O-22 `POST /notifications/read`.** Body `{"ids":[<integer>, ...]}` with 1 to 100 ids. Marks the caller's own listed notifications read; ids of other users or unknown ids are ignored. 200 `{"updated": <number actually changed>}`.

**O-23 `POST /live/tickets`.** No body. Creates a ticket (section 12.3) and returns 201 `{"ticket":"<43 characters>","expires_in":30}`. 429 `rate_limited` over `tickets_per_minute`.

**O-24 `GET /live`.** WebSocket upgrade; query `ticket` (required) and `v` (required, `1`). Pre-upgrade failures use the problem body: 403 `origin_not_allowed`, 400 `unsupported_protocol`, 401 `invalid_ticket`, 429 `connection_limit`. On success: 101, then the `hello` frame (section 11).

**O-25 `GET /admin/settings`.** 200 `{"items":[{"key","value","min","max","updated_at"}]}` for the eight keys of section 9.3.

**O-26 `PUT /admin/settings`.** Body: an object with one or more of the eight keys and integer values, for example `{"messages_per_window": 100000}`. Unknown key or value outside its range: 422. 200 as O-25. All instances use the new values within 5 s.

**O-27 `GET /admin/metrics`.** Counters of this instance only (call both ports for both):

```json
{
  "instance": "chat-1",
  "uptime_seconds": 1234,
  "connections_current": 3,
  "connections_total": 17,
  "frames_in_total": 920,
  "frames_out_total": 4410,
  "messages_posted_total": 300,
  "bus_events_received_total": 301,
  "gap_fills_total": 0,
  "resume_replayed_total": 50,
  "slow_consumer_closes_total": 0,
  "rate_limit_hits": { "messages": 80, "tickets": 1, "connections": 0, "channels": 0, "frames": 0 }
}
```

All counters are integers that only increase while the process runs (`connections_current` is a gauge). `rate_limit_hits.messages` counts rejected messages from REST and live together.

**O-28 `GET /moderation/log`.** Query `before` (entry id), `limit` (1 to 100, default 50). 200 `{"items":[{"id","actor":UserRef,"actor_role","action","channel_id","message_id","seq","reason","created_at"}],"next_before":<id or null>}` newest first. Entries never contain message bodies.

## 11. Live protocol

Protocol version 1. Text frames only, each frame one JSON object (RFC 8259), UTF-8. Binary frames: close 4006. You publish this section as `docs/live-protocol.md` with your own examples from real runs.

### 11.1 Handshake

1. The client calls `POST /live/tickets` (O-23) and gets a ticket.
2. The client opens `ws://localhost:8080/live?ticket=<ticket>&v=1` (browser: `new WebSocket(url)`; the browser adds the `Origin` header itself).
3. The server checks, in this order: `Origin` equals an entry of `ALLOWED_ORIGINS` (else 403 `origin_not_allowed`; a missing `Origin` is rejected too); `v` equals `1` (else 400); the ticket exists, is unused and not expired, and is marked used in the same statement (else 401 `invalid_ticket`); the user has fewer than `connections_per_user` sockets on this instance (else 429 `connection_limit`, `Retry-After: 5`; the ticket is already used, so the client requests a new one).
4. The server answers 101 and sends the `hello` frame. From this moment the connection lives until the access token's `exp` (`token_exp` of the ticket) at the latest.

### 11.2 Envelope

Every frame, in both directions:

| Field | Type | Meaning |
|-------|------|---------|
| `v` | integer | Always `1` |
| `type` | string | Frame type (11.3) |
| `id` | string or null | Client frames: a request id chosen by the client (1 to 64 characters), required for `subscribe`, `unsubscribe`, `post`, `heartbeat`. Server replies (`ack`, `subscribed`, `error`) echo it. Server pushes: null |
| `channel_id` | string or null | Channel the frame is about, else null |
| `seq` | integer or null | Message sequence the frame is about, else null |
| `payload` | object | Type-specific content (may be empty `{}`) |

### 11.3 Frame types

**Client to server**

| Type | `channel_id` | Payload | Server behaviour |
|------|--------------|---------|------------------|
| `subscribe` | null | `{"channels":[{"channel_id":"<uuid>","after_seq":<integer or null>}]}` with 1 to 50 entries | For each entry in order: check membership (errors: `channel_not_found` or `not_a_member` as an `error` frame with that `channel_id`); then the resume procedure of section 12.2; reply `subscribed`. More than 100 subscriptions on one connection: `error` `too_many_subscriptions` |
| `unsubscribe` | null | `{"channel_ids":["<uuid>"]}` (1 to 50) | Stops frames for those channels; replies `ack` with `{}` |
| `post` | the channel | `{"client_message_id":"<uuid>","body":"<text>"}` | Same rules as O-16; replies `ack` or `error` |
| `heartbeat` | null | `{"idle_seconds":<integer 0 to 86400>}` | Updates presence (section 12.8); replies `ack` |

**Server to client**

| Type | Payload | Sent when |
|------|---------|-----------|
| `hello` | `{"protocol":1,"instance":"chat-1","user_id":"<uuid>","token_expires_at":"<time>","heartbeat_interval_seconds":10,"max_frame_bytes":32768}` | Right after the upgrade |
| `subscribed` | `{"status":"ok" or "too_far","replayed":<integer>}`; `channel_id` set; `seq` = the channel's `last_seq` | After a `subscribe` entry is processed |
| `message` | `{"message":Message}`; `channel_id` and `seq` set | A message with that `seq` exists (live, or replayed) |
| `deleted` | `{"message_id":"<uuid>"}`; `channel_id` and `seq` set | A message was deleted (not sent for replayed tombstones; those arrive as `message` with `deleted_at` set) |
| `presence` | `{"user_id":"<uuid>","state":"online" or "away" or "offline"}` | A user who shares a channel with you changed state |
| `notification` | `{"notification":Notification}`; `channel_id` and `seq` set | A mention notification for you was created (not for suppressed ones) |
| `membership` | `{"user_id":"<uuid>","action":"added" or "removed"}`; `channel_id` set | Your own membership in a channel changed; for `removed` the server has already unsubscribed you |
| `ack` | for `post`: `{"message":Message,"duplicate":<boolean>}`; for `heartbeat`: `{"server_time":"<time>"}`; for `unsubscribe`: `{}` | Reply to the request with the same `id` |
| `error` | `{"code":"<code>","message":"<short English text>","retry_after_seconds":<integer, only for rate_limited>}`; `id` echoes the request; `channel_id` set when relevant | A request failed. The connection stays open |

`error` codes in frames reuse the REST `code` values: `bad_request` (payload shape wrong), `unknown_type`, `not_a_member`, `channel_not_found`, `validation_failed` (message rules, with `message` naming the field), `rate_limited`, `client_message_id_reused`, `too_many_subscriptions`, `internal_error`.

**Examples** (whitespace added for reading; real frames are single lines)

```json
{"v":1,"type":"subscribe","id":"r1","channel_id":null,"seq":null,
 "payload":{"channels":[{"channel_id":"5b3f6a52-0d1e-4c53-8c1a-7e0f6f5a9b10","after_seq":40}]}}

{"v":1,"type":"message","id":null,"channel_id":"5b3f6a52-0d1e-4c53-8c1a-7e0f6f5a9b10","seq":41,
 "payload":{"message":{"id":"0c2f9d7e-3b5a-4e0a-9d4e-6f1c8a2b7d33","channel_id":"5b3f6a52-0d1e-4c53-8c1a-7e0f6f5a9b10",
  "seq":41,"author":{"id":"a0000000-0000-4000-8000-000000000002","username":"omar","display_name":"Omar Haddad"},
  "client_message_id":"9e1d4c2a-77b0-4f6e-8a31-5d2b0c9f1e44","body":"Render 12 is ready","created_at":"2026-12-08T06:48:13.349Z","deleted_at":null}}}

{"v":1,"type":"post","id":"r7","channel_id":"5b3f6a52-0d1e-4c53-8c1a-7e0f6f5a9b10","seq":null,
 "payload":{"client_message_id":"9e1d4c2a-77b0-4f6e-8a31-5d2b0c9f1e44","body":"Render 12 is ready"}}

{"v":1,"type":"error","id":"r8","channel_id":"5b3f6a52-0d1e-4c53-8c1a-7e0f6f5a9b10","seq":null,
 "payload":{"code":"rate_limited","message":"Too many messages","retry_after_seconds":8}}
```

### 11.4 Limits and timers

| Item | Value | Violation |
|------|-------|-----------|
| Frame size | 32,768 bytes | close 1009 |
| Inbound frames per connection | 200 per 10 s (sliding window, all types) | close 4004 |
| Subscriptions per connection | 100 | `error` `too_many_subscriptions` |
| Outgoing queue per connection | 256 frames | close 4005 (slow consumer) |
| Client heartbeat | every 10 s | none |
| Server silence timeout | no inbound frame for 45 s | close 4008 |
| Ticket life | 30 s, single use | 401 `invalid_ticket` |
| Connection life | until the access token `exp` | close 4001 |
| Proxy silence timeout | 75 s (section 8.6) | proxy closes (never reached while heartbeats flow) |

The server does not use WebSocket ping frames: the application heartbeat is the liveness signal in both directions (the `ack` of every heartbeat proves the server is alive).

### 11.5 Close codes and what the client does

Close reason text is the name in the second column (at most 123 bytes).

| Code | Name | Sent by the server when | Client action |
|------|------|-------------------------|---------------|
| 1000 | normal | Client closed first | none |
| 1001 | `going_away` | The instance is shutting down (R-18) | Reconnect after a random delay of 0 to 2 s (new ticket, resume) |
| 1009 | `message_too_big` | A frame over 32,768 bytes | Do not resend that frame; reconnect with backoff |
| 4001 | `token_expired` | The access token `exp` passed | Silent token refresh, new ticket, reconnect, resume. If the refresh fails: show the sign-in screen |
| 4004 | `rate_limited` | More than 200 inbound frames in 10 s | Wait 30 s, then reconnect |
| 4005 | `slow_consumer` | Outgoing queue overflow | Reconnect immediately, resume |
| 4006 | `protocol_error` | Invalid JSON, binary frame, wrong envelope | Log it; reconnect with backoff; stop after 3 in a row |
| 4008 | `heartbeat_timeout` | No inbound frame for 45 s | Reconnect immediately, resume |

For any other close, or a network error: reconnect with the backoff below.

### 11.6 Client connection state machine

**Diagram 5: Connection states.** Open [diagrams/05-connection-state.drawio](diagrams/05-connection-state.drawio) (VS Code extension "Draw.io Integration", id `hediet.vscode-drawio`, or drag the file onto https://app.diagrams.net).

How to read it:
- Boxes are the states of the client's connection manager; arrows are events. Blue boxes are the connecting steps, green is the steady state, red is waiting, yellow is the identity step, grey boxes are states where the client does not try to connect (`SignedOut`, `Stopped`).
- The loop `Live` to `Backoff` to `GettingTicket` to `Connecting` to `Resuming` to `Live` is the reconnect path; `Live` to `RefreshingToken` is the token-expiry path (close 4001). `Stopped` is entered by the Disconnect button (or after three `4006` closes in a row) and left by the Connect button.
- The header status text maps to the states: `Connected` = `Live`; `Reconnecting` = `GettingTicket`, `Connecting`, `Resuming`, `Backoff`, `RefreshingToken`; `Offline` = `Stopped` and `SignedOut`.

The wait in `Backoff` depends on why the client got there: close 1001: a random 0 to 2 s; close 4004: 30 s; closes 4005 and 4008: no wait; every other cause (network error, refused handshake, 1009, 4006, 429 on the ticket): the schedule 1, 2, 4, 8, 16, then 30 s for every further attempt, each plus a random 0 to 1 s. The schedule counter resets after a connection stayed open for 60 s. A 429 on the ticket waits at least the `Retry-After` value. Ticket 401: go to `RefreshingToken`.

## 12. Rules and algorithms

### 12.1 Posting a message (REST `POST .../messages` and live `post`)

Both entry points call one function `PostMessage(user, channel, client_message_id, raw_body)`. Membership of the caller in the channel was checked before (D-15).

**Body rules (validation, in this order):**
1. `raw_body` must be a JSON string, else 422.
2. Replace `\r\n` and lone `\r` with `\n`.
3. Remove every character in U+0000 to U+0008, U+000B, U+000C, U+000E to U+001F, U+007F to U+009F (so `\n` U+000A and tab U+0009 stay).
4. Trim leading and trailing Unicode whitespace.
5. The result must have 1 to 4000 Unicode code points (not bytes, not UTF-16 units). Else 422 with the error `{"field":"body","message":"body must be 1 to 4000 characters"}`.
6. Parse mentions (12.4); more than `mentions_per_message` distinct mention tokens: 422 `{"field":"body","message":"at most 10 mentions per message"}` (the number is the setting).
7. `client_message_id` must be a UUID string, else 422 with field `client_message_id`.

The stored value is the result of step 4. Markup is never removed or escaped by the server: `<script>alert(1)</script>` is stored and returned as is (T-12); the client renders text (section 14.4).

**Transaction (after the rate-limit check of 12.6 accepted the attempt):**
1. `BEGIN`.
2. Look up the message by (`author_id`, `client_message_id`). Found in this channel: roll back, return it as a duplicate (REST 200, `ack.duplicate` true). Found in another channel: roll back, 409 `client_message_id_reused`.
3. `UPDATE channel SET last_seq = last_seq + 1 WHERE id = $channel RETURNING last_seq`: the result is the new `seq`. This statement locks the channel row until the end of the transaction; concurrent posts to the channel queue behind it (D-03).
4. Insert the message with that `seq`. If the unique index `message_author_client_uq` fails (two identical requests raced), roll back and repeat step 2.
5. Set the author's marker: `last_read_seq = greatest(last_read_seq, seq)` in `channel_member` (the author has seen their own message; posting therefore also marks everything before it as read, as in most chat apps).
6. Create notifications for mentions (12.4).
7. Call `pg_notify('chat_events', ...)` with the `message` event (12.2), and for every non-suppressed notification the `notification` event.
8. `COMMIT`. Only now answer the caller (REST 201, or live `ack` with `duplicate` false).

**Lock order:** every transaction that touches `channel` takes the channel row first, then `channel_member` rows, then `notification` rows. Adding a member reads `channel.last_seq` with `FOR SHARE` for the same reason. With this order no deadlock is possible.

**Worked example:** `last_seq` is 41. Lena and Omar post at the same moment. One transaction gets `seq` 42 and commits; the other waits at step 3, then gets 43. Rolled-back attempts return their number to the counter, so the sequence has no holes.

### 12.2 Fan-out, resume and the gap rule

**Bus events** (payload of `NOTIFY chat_events`, compact JSON, always under 200 bytes, ids only):

| `t` | Fields | Sent after |
|-----|--------|------------|
| `message` | `c` channel id, `s` seq | commit of a post |
| `deleted` | `c`, `s`, `m` message id | commit of a delete |
| `notification` | `u` user id, `n` notification id | commit of a post that created a non-suppressed notification |
| `member` | `c`, `u`, `a` (`added` or `removed`) | commit of a membership change |
| `presence` | `u`, `st` (`online`, `away`, `offline`) | a presence change (12.8) |

**Listener.** Each instance keeps one dedicated database connection (not from the pool, no pooler in between) that runs `LISTEN chat_events`. If it drops: `bus` readiness becomes down, reconnect after 1, 2, 4, then 10 s (maximum) between attempts; after `LISTEN` succeeds again run the sweep below at once.

**Per-connection state.** For every (connection, subscribed channel) the server keeps `last_sent_seq`.

**Dispatch of a `message` event** for each local connection subscribed to channel `c` (the message row is loaded once per event per instance):
- `s <= last_sent_seq`: drop (duplicate).
- `s == last_sent_seq + 1`: enqueue the `message` frame, set `last_sent_seq = s`.
- `s > last_sent_seq + 1` (an event was lost): read from the database every message with `seq > last_sent_seq and seq <= s` in ascending order (at most 1,000), enqueue them all in order, set `last_sent_seq = s`, add 1 to `gap_fills_total`.

Other event types: `deleted` goes to every local connection subscribed to `c`; `notification` goes to every local connection of user `u` (set `delivered_live_at = now()` where it is still null; push even if the update changed no row; clients drop duplicates by id); `member` goes to the local connections of `u` (for `removed`: remove the subscription first); `presence` goes to the local connections of every user who shares at least one channel with `u` (query: the distinct `user_id` of `channel_member` rows whose `channel_id` is in the channels of `u`, excluding `u`).

**Sweep (safety net).** Every 15 s, and after every listener reconnect: select `id, last_seq` for all channels that have a local subscriber; for every connection whose `last_sent_seq` is lower than the channel's `last_seq`, fill the gap as above.

**Subscribe with resume** (per entry `channel_id`, `after_seq`):
1. Membership check; failure becomes an `error` frame for this entry.
2. Register the subscription and start buffering live events for it.
3. Read `L = channel.last_seq`.
4. `after_seq` null, or greater than `L`: set `last_sent_seq = L`, `status` `ok`, `replayed` 0. Otherwise if `L - after_seq > 1000`: set `last_sent_seq = L`, `status` `too_far`, `replayed` 0 (the client must reload with `GET .../messages`). Otherwise: send every message with `after_seq < seq <= L` in ascending order as `message` frames (tombstones included, read in batches of 200 rows), set `last_sent_seq = L`, `status` `ok`, `replayed` = `L - after_seq`.
5. Send the `subscribed` frame, then apply the dispatch rule to the buffered live events in arrival order.

**Guarantee (what T-08 and T-09 test):** for each connection and channel the `seq` values of `message` frames are strictly increasing, never repeat and never skip a number.

### 12.3 Tickets and connection lifetime

- **Create (O-23):** 32 bytes from the language's cryptographically secure random generator, encoded base64url without padding (43 characters). Store `ticket_hash` = SHA-256 of the 43-character text, `user_id`, `token_exp` = the token's `exp`, `expires_at = now() + 30 seconds`. If the token has less than 10 s left, answer 401 `unauthenticated`.
- **Consume (handshake):** one statement: `UPDATE live_ticket SET used_at = now() WHERE ticket_hash = $1 AND used_at IS NULL AND expires_at > now() RETURNING user_id, token_exp`. No row: 401 `invalid_ticket`. If `token_exp` is not in the future: 401 `invalid_ticket`.
- **Lifetime:** the server arms a timer for `token_exp`; when it fires: close 4001.
- **Cleanup:** every instance deletes tickets whose `expires_at` is more than 1 hour old, every 5 minutes.
- **Logging:** the `ticket` query value is replaced by `REDACTED` in every log line.

### 12.4 Mentions and notifications

**Parse** (on the normalised body; no regular-expression look-behind needed): scan for the character `@`. For each one at position i:
1. If the character before it exists and is one of `A-Z a-z 0-9 . _ -`, skip it (that is how `a@b.com` is ignored).
2. Read the following characters while they are in `A-Z a-z 0-9 . _ -`, at most 32.
3. Remove trailing `.`, `_` and `-` from what was read; if fewer than 3 characters remain, or the first is not `A-Z a-z 0-9`, skip it.
4. Lower-case the token. Collect distinct tokens in order of appearance.

Examples: `Hi @Omar, see @yuki.` gives `omar`, `yuki`. `mail me at a@b.com and @Omar.` gives `omar` only. `@ab` gives nothing. `@omar @OMAR` gives `omar` once. `@all` is an ordinary user name lookup; there is no group mention.

**Creation** (inside the post transaction, for each token, in this order of checks):
1. No `app_user` with that `username`: skip.
2. The user is the author: skip.
3. The user is not a member of the channel: skip (R-10).
4. The member row has `muted` true: skip, no row (R-12).
5. The user has `do_not_disturb` true: insert the row with `suppressed` true; no live push, no digest.
6. Otherwise insert the row (`suppressed` false) and publish the `notification` event.

Insert uses `ON CONFLICT (user_id, message_id, kind) DO NOTHING`. Direct messages create no notifications (D-17).

**Worked example (R-10):** Omar posts `@lena and @nora, render ready` in `renders`; Lena is a member, Nora is not. Exactly one notification exists (for Lena).

**Read state:** `PUT /channels/{id}/read` and `POST /notifications/read` set `read_at`. The mention count of `GET /unread` counts rows with `read_at` null in that channel.

**Diagram 7: Notification states.** Open [diagrams/07-notification-state.drawio](diagrams/07-notification-state.drawio) (VS Code extension "Draw.io Integration", id `hediet.vscode-drawio`, or drag the file onto https://app.diagrams.net).

How to read it:
- Start at the oval "Mention parsed". The three arrows leaving it are the checks above: `Not created` (unknown user, the author, not a member, or muted: no row), `Suppressed` (do not disturb), or `Pending`.
- `Pending` becomes `DeliveredLive` (pushed) or `Digested` (a digest pass after the user was offline for `digest_offline_seconds`); every state can become `Read`.
- Every state except `Read` becomes `Removed` (row deleted) when the message is deleted or the user leaves the channel; the four arrows are labelled "deleted or left".
- Colours: blue pending, green delivered, yellow suppressed, red removed, grey neutral.

### 12.5 Digest (fake e-mail)

Every instance runs a worker that wakes every 5 s and runs a pass when at least `digest_interval_seconds` have passed since its previous pass. Let X = `digest_offline_seconds`.

1. **Eligible notification:** `read_at` null, `suppressed` false, `delivered_live_at` null, `digest_id` null.
2. **Candidate users:** users with at least one eligible notification, who have no `presence` row or a row with `state = 'offline'` and `last_heartbeat_at <= now() - X seconds`, and who have no `digest_record` newer than `now() - X seconds`. Select the candidate ids without locking.
3. **Per user, in one transaction:** lock the user with `SELECT id FROM app_user WHERE id = $1 FOR NO KEY UPDATE SKIP LOCKED` (no row returned means another instance is digesting this user: skip; `NO KEY UPDATE` does not block the foreign-key checks of concurrent posts); repeat the two conditions of step 2 (a digest created meanwhile ends the transaction with nothing done); load the eligible notifications (oldest first); insert one `digest_record`; set `digest_id` on those notifications; commit; then write the log line `digest created` with `user_id` and `count`. The lock makes sure two instances never digest the same user.

`subject`: `You have 5 unread mentions` (`1 unread mention` when the count is 1). `body`: one line per notification joined by `\n`: `[<created_at>] #<channel name> @<author username>: <excerpt>`; for a direct channel use `direct message` instead of `#<channel name>`.

**Worked example (R-11):** Lena's last heartbeat is at 10:00:00; Omar mentions her 5 times between 10:01 and 10:05. At 10:15:00 she has been offline for 900 s; the next pass (at most 60 s later) creates one record: subject `You have 5 unread mentions`, `notification_count` 5. At 10:20 two more mentions arrive; the next digest can be created no earlier than 10:30 plus the pass delay (one digest per 900 s).

### 12.6 Rate limiting

**Algorithm (sliding-window log, in memory, per instance; decision D-08):** `Allow(key, limit, window_seconds)` keeps the monotonic timestamps of the accepted events of `key`.
1. Remove timestamps that are at least `window_seconds` old.
2. If fewer than `limit` remain: append now, accept.
3. Otherwise reject; `retry_after` = `ceil(window_seconds - (now - oldest remaining))`, at least 1. A rejected attempt is not recorded.

| Key | Limit and window (from `app_setting`) | On rejection |
|-----|----------------------------------------|--------------|
| `messages:<user_id>` | `messages_per_window` per `messages_window_seconds` (20 per 10 s) | REST 429 `rate_limited` with `Retry-After`; live `error` frame `rate_limited` with `retry_after_seconds`; counter `rate_limit_hits.messages` |
| `tickets:<user_id>` | `tickets_per_minute` per 60 s (5) | REST 429 `rate_limited`; counter `tickets` |
| connections of a user on this instance | `connections_per_user` (5) concurrent: count up on upgrade, down on close | handshake 429 `connection_limit`; counter `connections` |
| `frames:<connection>` | 200 per 10 s (fixed, not a setting) | close 4004; counter `frames` |
| channel creation | database count of `channel` rows with `created_by` = user and `created_at > now() - 1 hour`, compared with `channels_per_hour` (10) | REST 429 `rate_limited`; counter `channels` |

A duplicate post (same `client_message_id`) also uses a message slot. Settings are read from the cached `app_setting` values on every attempt, so a change applies within 5 s.

**Worked example (R-15):** limit 20, window 10 s. A script posts one message every 0.1 s starting at t = 0.0: the 20 posts from 0.0 to 1.9 s are accepted. The post at 2.0 s is rejected with `Retry-After: 8` (10 minus 2.0). All posts until 9.9 s are rejected. At 10.0 s the timestamp 0.0 expires, so one post is accepted. A flood of 100 posts in 2 s therefore gives exactly 20 accepted and 80 rejected (T-22).

**With two instances** the memory state is not shared, so a user who spreads requests over both instances can send up to twice the limit. The scaling note (section 20) must say so and name the fix (a shared counter store).

### 12.7 Deleting a message

One transaction:
1. Load the message `FOR UPDATE`; unknown: 404 `message_not_found`.
2. Check the caller's membership of its channel (D-15): a private or direct channel the caller is not in is 404 `message_not_found`; a public channel the caller has not joined is 403 `not_a_member`.
3. Already deleted: return 204, change nothing.
4. The caller must be the author, or hold the realm role `moderator` (D-16); otherwise 403 `forbidden`.
5. `UPDATE message SET body = NULL, deleted_at = now(), deleted_by = caller`.
6. Delete every `notification` row of that message (read or not).
7. Insert a `moderation_entry` with `actor_role` `author` when the caller is the author (even if also a moderator), else `moderator`, `action` `delete_message`, the channel, message, `seq` and optional `reason`.
8. `pg_notify` the `deleted` event; commit; answer 204.

The sequence number stays (decision D-11); `last_seq` does not change; unread counts do not change (D-06).

### 12.8 Presence

**Diagram 6: Presence states.** Open [diagrams/06-presence-state.drawio](diagrams/06-presence-state.drawio) (VS Code extension "Draw.io Integration", id `hediet.vscode-drawio`, or drag the file onto https://app.diagrams.net).

How to read it:
- Three boxes: `offline` (grey, also the state of a user with no row), `online` (green), `away` (yellow).
- Heartbeat arrows set `online` (`idle_seconds` under 300) or `away` (300 or more); the "silent 30 s" arrows are the reaper's work (last heartbeat older than 30 s).

**On a `heartbeat` frame** (one transaction): read the user's `presence` row `FOR UPDATE` (a missing row counts as `offline`); compute the new state (`away` when `idle_seconds >= 300`, else `online`); if the state is unchanged and the row's `instance_id` is this instance and its `last_heartbeat_at` is less than 5 s old, do nothing (the write throttle of D-07); otherwise upsert (`state`, `last_heartbeat_at = now()`, `instance_id`); if the state changed, publish the `presence` event.

**Reaper** (every instance, every 5 s): `UPDATE presence SET state = 'offline' WHERE state <> 'offline' AND last_heartbeat_at < now() - interval '30 seconds' RETURNING user_id`, and publish one `presence` event (`offline`) per returned user, in the same transaction. Only one instance can flip a row, so each change is published once.

**Timeline (R-13):** last heartbeat at T. The reaper runs every 5 s, so the row flips between T+30 s and T+35 s, and connected clients get the `presence` frame within 1 s more: at most 36 s after the last heartbeat. A closed connection changes nothing by itself; the user turns `offline` through the same timeout.

### 12.9 Logging, time and encoding

- **Log format:** one JSON object per line on stdout. Fields: `ts` (ISO 8601 UTC with milliseconds), `level`, `msg`, `instance`, `request_id` (REST), `conn_id` (live), `user_id` (when known), `route` (the route pattern such as `/channels/{channelId}/messages`, never the raw path), `status`, `duration_ms`, `channel_id`, `message_id`, `body_bytes` (size only).
- **Never log:** message bodies, access tokens, tickets (the `ticket` value is `REDACTED`), `Authorization` headers, passwords.
- **Levels:** `error` for 5xx and unexpected failures; `warn` for rate-limit rejections, slow-consumer closes and bus reconnects; `info` for requests, connects, closes and digest creation; `debug` for frame types.
- **Time:** all stored and transmitted times are UTC; the database clock (`now()`) is the only source of stored times; rate limits and timers use each process's monotonic clock; the web client shows times in the browser's local time zone with `Intl.DateTimeFormat`.
- **Encoding:** UTF-8 everywhere; lengths are counted in code points. There is no money, no rounding and no locale-specific formatting in this project.

### 12.10 Graceful shutdown (R-18)

On `SIGTERM` (sent by `docker compose stop`), in this order:
1. Stop accepting new connections (close the listener); the proxy then sends new requests to the other instance.
2. Send close 1001 `going_away` to every live connection.
3. Wait until all connections are closed, at most 5 s.
4. Stop the workers (digest, reaper, sweep, listener), finish running requests (at most 5 s), close the database pool.
5. Exit with code 0. The whole sequence must end within the 15 s of `stop_grace_period`.

Clients wait 0 to 2 s, request a new ticket, connect through the proxy to the other instance and resume; the whole recovery takes under 10 s (T-27). Presence is not touched by a shutdown.

## 13. Security

**What must be protected:** private channel content, the membership lists, tokens and tickets, the availability of the service, and the integrity of sequence numbers.

### 13.1 Token validation (every REST call and every ticket request)

1. Read `Authorization: Bearer <jwt>`; anything else is 401 `unauthenticated`.
2. The JWT header `alg` must be `RS256` (reject `none` and every `HS*` algorithm).
3. Find the signing key by `kid` in the cached key set fetched from `OIDC_JWKS_URL` (stack B: from `OIDC_METADATA_URL`). Cache for 10 minutes; on an unknown `kid` refetch at most once per 60 s. If the key set cannot be fetched and nothing is cached: 503 `unavailable`.
4. Verify the signature; `iss` equals `OIDC_ISSUER`; `aud` (string or list) contains `OIDC_AUDIENCE`; `exp` is in the future (leeway 5 s); `nbf`, if present, is in the past (leeway 5 s).
5. Roles are the strings in `realm_access.roles` (missing means none). The route needs `member`, plus `moderator` or `admin` where the matrix says so.
6. Principal: `sub` (uuid), `preferred_username`, `name`, roles, `exp`. Upsert `app_user` from the claims (`id` = `sub`) at most once per user per 60 s per instance.

### 13.2 Role by operation matrix (deny by default)

"member" below means a user with realm role `member` only; roles are independent (D-18), so `admin` and `moderator` are separate columns. Channel membership is checked for every channel route (D-15).

| Operation | No token | `member`, not in the channel | Channel member | Channel owner | `moderator` (in the channel) | `admin` |
|-----------|----------|------------------------------|----------------|---------------|------------------------------|---------|
| O-01 health | allowed | allowed | allowed | allowed | allowed | allowed |
| O-02 to O-08 (own profile, users, list and create channels) | 401 | allowed | allowed | allowed | allowed | allowed |
| O-09 get channel | 401 | public: allowed; private or direct: 404 | allowed | allowed | allowed | same as member |
| O-10 patch channel | 401 | public: 403 `forbidden`; private or direct: 404 | 403 `forbidden` | allowed | 403 `forbidden` unless owner | 403 `forbidden` unless owner |
| O-11, O-15, O-16, O-18, O-20 members, history, post, read, presence | 401 | public: 403 `not_a_member`; private or direct: 404 | allowed | allowed | allowed | same as member |
| O-12 add member | 401 | public: only themselves; private: 404 | only themselves in public; 403 `forbidden` otherwise | allowed (not direct) | as member | as member |
| O-13, O-14 member patch or remove | 401 | as O-11 | self only (`muted`, leave) | any member (role, remove) | as member | as member |
| O-17 delete message | 401 | public: 403 `not_a_member`; private: 404 | own messages only | own messages only | any message | own messages only |
| O-19, O-21, O-22 unread and notifications (own data) | 401 | allowed | allowed | allowed | allowed | allowed |
| O-23 ticket | 401 | allowed | allowed | allowed | allowed | allowed |
| O-24 socket (authenticated by the ticket, not by a bearer token) | 401 `invalid_ticket` (no or unknown ticket) | allowed | allowed | allowed | allowed | allowed |
| O-25, O-26, O-27 admin | 401 | 403 `forbidden` | 403 | 403 | 403 | allowed |
| O-28 moderation log | 401 | 403 `forbidden` | 403 | 403 | allowed | allowed |

Note on O-10: a non-owner always gets 403 `forbidden` when the channel is visible to them (public, or they are a member); a private or direct channel they are not in is 404. In a direct channel every member gets 403 `direct_channel_fixed` instead (it wins over `forbidden`).

### 13.3 OWASP API Security Top 10 (2023): controls and evidence

| OWASP item | Where it bites here | Control | Evidence (you fill the last column in `docs/owasp.md`) |
|------------|--------------------|---------|---------------------------------------------------------|
| API1 Broken Object Level Authorization | Reading, subscribing to or deleting in a channel by id | Membership check on every channel route, on `subscribe` and on `post`; closing subscriptions on removal (D-15, 11.3) | T-05, T-06, T-30, T-21 |
| API2 Broken Authentication | Tokens on sockets, ticket replay, expired tokens | D-02 tickets (256 bit, hashed, 30 s, single use), close 4001 at `exp`, 13.1 validation, no tokens in URLs or logs | T-10, T-29, N-07 grep |
| API3 Broken Object Property Level Authorization | Client sets `author`, `seq`, `deleted_at`; leaking e-mails | Server assigns identity, sequence and times; objects are built from allow-lists (section 10.1); no e-mail field exists in any response | T-02 |
| API4 Unrestricted Resource Consumption | Floods, huge frames, many sockets, huge pages | R-15 limits, 4,000-code-point bodies, 32 KiB frames, 64 KiB REST bodies, page limit 100, 100 subscriptions, 256-frame queues, 45 s silence timeout | T-22, T-23, T-24, T-33, N-01 |
| API5 Broken Function Level Authorization | Member calling admin or moderation routes | Role check before any work; matrix 13.2 | T-28 |
| API6 Unrestricted Access to Sensitive Business Flows | Mention spam, mass channel creation | `mentions_per_message` 10, message limit, `channels_per_hour` 10, digest at most once per 900 s per user | T-16, T-33, T-18 |
| API7 Server Side Request Forgery | none: the server never fetches a URL from user input (only the fixed JWKS URL) | none needed; state it in `docs/owasp.md` | review |
| API8 Security Misconfiguration | Missing `Origin` check, permissive CORS, default admin password, proxy headers | `ALLOWED_ORIGINS` exact match, no CORS headers at all (same origin), CSP and `nosniff` from the proxy, secrets from `.env`, least-privilege role `chat_app` | T-11, config review |
| API9 Improper Inventory Management | Old protocol versions, debug routes | `v=1` required, only the 28 operations of section 10 exist, no debug route | T-25 (unknown route 404) |
| API10 Unsafe Consumption of APIs | Trusting Keycloak data | Token claims validated (13.1); `preferred_username` and `name` are length-checked before the upsert | review |

### 13.4 Threats and mitigations

| Threat | Mitigation |
|--------|------------|
| Cross-site WebSocket hijacking (another site opens the socket with the victim's browser) | No cookie authentication exists; the socket needs a ticket that only a bearer-token call can obtain; `Origin` must match (T-11) |
| Stolen or guessed ticket | 256 random bits, only the hash stored, single use, 30 s life |
| Private channel disclosure through search or lists | `/users` returns only id, username and display name; member lists and history require membership |
| Slow consumer holds memory | Bounded outgoing queue of 256 frames, close 4005 |
| XSS through a message body | The client renders text only (no `innerHTML`, `dangerouslySetInnerHTML`, `bypassSecurityTrust*`); CSP `default-src 'self'`; the server stores bodies unchanged (no double escaping) |
| SQL injection | Parameterised statements only; the runtime role cannot create, alter or drop |
| Notification storm | Mention cap, message limit, digest batching |
| Token valid after the user left a channel | Membership is checked per operation in the database, never cached; removal closes subscriptions |
| Secrets in git or logs | `.env` ignored, `.env.example` only, log rules of 12.9 |

**Production differences (not built here):** TLS terminated at the proxy with `https` and `wss`; Keycloak in production mode with a real hostname; the proxy forwarding `X-Forwarded-*` only from itself; secrets from a secret store.

## 14. Stack guides and web client

Pick one backend stack (A, B or C). The REST API, the live protocol, the database and the tests are identical for all three. Versions are pinned: use exactly these.

### 14.1 Versions

| Stack | Language and framework | Libraries (exact versions) | Docker base images |
|-------|------------------------|----------------------------|--------------------|
| A | Go 1.27.4 | `github.com/go-chi/chi/v5` v5.5.0, `github.com/coder/websocket` v1.8.16, `github.com/jackc/pgx/v5` v5.13.0, `github.com/golang-jwt/jwt/v5` v5.3.1; the rest is the standard library (`log/slog`, `net/http`, `crypto/*`) | build `golang:1.27.4-alpine3.24`, run `gcr.io/distroless/static-debian13:nonroot` |
| B | C# on .NET 11 (`net11.0`), ASP.NET Core minimal APIs with raw `System.Net.WebSockets` (not SignalR) | `Npgsql` 11.0.0, `Microsoft.AspNetCore.Authentication.JwtBearer` 11.0.0 | build `mcr.microsoft.com/dotnet/sdk:11.0.100-alpine3.24`, run `mcr.microsoft.com/dotnet/aspnet:11.0.0-alpine3.24` |
| C | Python 3.14.10, FastAPI | `fastapi==0.165.0`, `uvicorn==0.54.0`, `websockets==17.4`, `pydantic==2.14.4`, `pydantic-settings==2.16.3`, `psycopg[binary,pool]==3.3.9`, `psycopg-pool==3.3.3`, `PyJWT[crypto]==2.15.1` | `python:3.14.10-slim-trixie` |
| Web (A, C) | React 19.3.1 + Vite 8.3.8 + TypeScript 5.9.3 | `oidc-client-ts` 3.5.0 | none (built on the host) |
| Web (B) | Angular 22.3.0 + TypeScript 6.0.3 (the version Angular 22.3.0 installs) | `angular-oauth2-oidc` 22.0.2 | none (built on the host) |
| Tests and scripts | Python 3.12 or newer on the host | `pytest==9.2.0`, `pytest-asyncio==1.5.0`, `httpx==0.29.0`, `websockets==17.4` | none |

Library roles (read these pages before week 1 and 2):
- Stack A: chi routing and middleware https://pkg.go.dev/github.com/go-chi/chi/v5; WebSocket server https://pkg.go.dev/github.com/coder/websocket; `LISTEN` with a dedicated `pgx.Conn` and `WaitForNotification` https://pkg.go.dev/github.com/jackc/pgx/v5#Conn.WaitForNotification; Go lessons: [Go 201 goroutines and channels](../../../tutorials/go/201-hero-to-super-hero/phase-1-core-skills/02-goroutines-and-channels.md), [sync and context](../../../tutorials/go/201-hero-to-super-hero/phase-1-core-skills/03-sync-context-cancellation.md).
- Stack B: WebSockets in ASP.NET Core https://learn.microsoft.com/en-us/aspnet/core/fundamentals/websockets (call `UseWebSockets` with `KeepAliveInterval` set to `TimeSpan.Zero`, because the protocol uses no ping frames); Npgsql `LISTEN` and `NOTIFY` https://www.npgsql.org/doc/wait.html; JwtBearer set up with `MetadataAddress` = `OIDC_METADATA_URL`, `RequireHttpsMetadata` false (local only), `MapInboundClaims` false, `ValidIssuer` = `OIDC_ISSUER`, `ValidAudience` = `OIDC_AUDIENCE`, `ValidAlgorithms` = `RS256`, `ClockSkew` 5 s; `realm_access` is a JSON object claim, parse it for the roles. Read `DATABASE_URL` with `System.Uri` and build `Host=<host>;Port=<port>;Database=<db>;Username=<user>;Password=<password>`. Lessons: [C# 201 async and Task](../../../tutorials/csharp/201-hero-to-super-hero/phase-1-core-skills/04-async-await-and-task.md), [JWT authentication](../../../tutorials/csharp/201-hero-to-super-hero/phase-4-security-and-quality/10-jwt-authentication-and-authorization.md).
- Stack C: FastAPI WebSockets https://fastapi.tiangolo.com/advanced/websockets/ (refuse a bad handshake before accepting with `await websocket.send_denial_response(JSONResponse(...))` so the status and body of section 11.1 are exact); psycopg async `LISTEN` https://www.psycopg.org/psycopg3/docs/advanced/async.html (a dedicated autocommit `AsyncConnection` and `async for n in conn.notifies()`); PyJWT `PyJWKClient` for JWKS (run its blocking calls with `asyncio.to_thread`). Lessons: [Python 201 asyncio](../../../tutorials/python/201-hero-to-super-hero/phase-2-concurrency-and-packaging/05-async-and-asyncio.md), [FastAPI service](../../../tutorials/python/201-hero-to-super-hero/phase-3-apis-and-data/08-your-first-fastapi-service.md).
- Handshake rule for every stack: reject a missing `Origin` as well as a wrong one, before upgrading. A library's built-in origin check compares `Origin` with `Host`; scripts call `localhost:8101` with `Origin: http://localhost:8080`, so use your own exact-match check against `ALLOWED_ORIGINS` (stack A: also set `OriginPatterns` to `localhost:8080` so the library does not reject first).

### 14.2 Backend scaffold per stack

Run these from `p03-chat` in a terminal; the commands are the same in PowerShell, macOS and Linux shells unless two forms are shown.

**Stack A (Go)**

Windows PowerShell: `New-Item -ItemType Directory backend, backend\cmd\server | Out-Null`; macOS and Linux: `mkdir -p backend/cmd/server`. Then:

```text
cd backend
go mod init example.com/p03chat
go get github.com/go-chi/chi/v5@v5.5.0 github.com/coder/websocket@v1.8.16 github.com/jackc/pgx/v5@v5.13.0 github.com/golang-jwt/jwt/v5@v5.3.1
```

You see one line `go: added <module> <version>` per library (typical). `go.sum` must exist before `docker compose build`; run `go mod tidy` after you have imports.

`backend/Dockerfile`:

```dockerfile
FROM golang:1.27.4-alpine3.24 AS build
WORKDIR /src
COPY go.mod go.sum ./
RUN go mod download
COPY . .
RUN CGO_ENABLED=0 GOOS=linux go build -trimpath -ldflags="-s -w" -o /out/chat ./cmd/server

FROM gcr.io/distroless/static-debian13:nonroot
COPY --from=build /out/chat /app/chat
USER nonroot:nonroot
EXPOSE 8000
ENV LISTEN_ADDR=0.0.0.0:8000
ENTRYPOINT ["/app/chat"]
```

Layout: `cmd/server/main.go` (wiring, signals); `internal/config` (environment), `internal/auth` (13.1), `internal/httpapi` (routes, middleware, problem details), `internal/store` (SQL), `internal/live` (gateway, protocol, dispatcher), `internal/bus` (listener), `internal/presence`, `internal/limits`, `internal/digest`. The server reads `LISTEN_ADDR` (default `0.0.0.0:8000`).

**Stack B (.NET)**

```text
dotnet new web --name ChatApi --output backend
cd backend
dotnet add package Npgsql --version 11.0.0
dotnet add package Microsoft.AspNetCore.Authentication.JwtBearer --version 11.0.0
```

You see `The template "ASP.NET Core Empty" was created successfully.` and one `info : Adding PackageReference ...` line per package (typical). Make `backend/ChatApi.csproj` exactly:

```xml
<Project Sdk="Microsoft.NET.Sdk.Web">

  <PropertyGroup>
    <TargetFramework>net11.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <InvariantGlobalization>true</InvariantGlobalization>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="Microsoft.AspNetCore.Authentication.JwtBearer" Version="11.0.0" />
    <PackageReference Include="Npgsql" Version="11.0.0" />
  </ItemGroup>

</Project>
```

`backend/global.json`:

```json
{
  "sdk": { "version": "11.0.100", "rollForward": "latestPatch" }
}
```

`backend/Dockerfile`:

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:11.0.100-alpine3.24 AS build
WORKDIR /src
COPY global.json ChatApi.csproj ./
RUN dotnet restore ChatApi.csproj
COPY . .
RUN dotnet publish ChatApi.csproj -c Release --no-restore -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:11.0.0-alpine3.24 AS runtime
WORKDIR /app
COPY --from=build /app/publish ./
ENV Urls=http://0.0.0.0:8000 \
    DOTNET_EnableDiagnostics=0
EXPOSE 8000
USER $APP_UID
ENTRYPOINT ["dotnet", "ChatApi.dll"]
```

Layout: `Program.cs` (wiring), `Auth/`, `Http/` (endpoints, problem details), `Data/` (SQL with `NpgsqlDataSource`, `MaxPoolSize` from `DB_POOL_MAX`), `Live/`, `Bus/`, `Presence/`, `Limits/`, `Digest/`. Add `backend/.dockerignore` as in 8.2.

**Stack C (Python)**

Windows PowerShell: `New-Item -ItemType Directory backend, backend\app | Out-Null`; macOS and Linux: `mkdir -p backend/app`. Create `backend/requirements.txt`:

```text
fastapi==0.165.0
uvicorn==0.54.0
websockets==17.4
pydantic==2.14.4
pydantic-settings==2.16.3
psycopg[binary,pool]==3.3.9
psycopg-pool==3.3.3
PyJWT[crypto]==2.15.1
```

`backend/Dockerfile`:

```dockerfile
FROM python:3.14.10-slim-trixie
ENV PIP_DISABLE_PIP_VERSION_CHECK=1 \
    PIP_NO_CACHE_DIR=1 \
    PYTHONDONTWRITEBYTECODE=1 \
    PYTHONUNBUFFERED=1
WORKDIR /srv
COPY requirements.txt .
RUN pip install --only-binary=:all: -r requirements.txt
COPY app ./app
RUN groupadd --system --gid 10001 chat \
 && useradd --uid 10001 --gid chat --no-create-home --shell /usr/sbin/nologin chat
USER 10001:10001
EXPOSE 8000
CMD ["uvicorn", "app.main:app", "--host", "0.0.0.0", "--port", "8000", "--no-server-header"]
```

Layout: `app/main.py` (application, lifespan, signals), `app/config.py` (pydantic-settings), `app/auth.py` (13.1), `app/api/` (routes), `app/store/` (SQL), `app/live/` (gateway, dispatcher), `app/bus.py`, `app/presence.py`, `app/limits.py`, `app/digest.py`. Run a single worker process (no `--workers`): the in-memory state of sections 11 and 12 lives in one process per instance.

### 14.3 Tests and scripts environment

Create the file `scripts/requirements.txt`:

```text
pytest==9.2.0
pytest-asyncio==1.5.0
httpx==0.29.0
websockets==17.4
```

`pytest.ini` in the project folder:

```ini
[pytest]
asyncio_mode = auto
testpaths = tests
markers =
    slow: waits 30 seconds or longer
```

Create the virtual environment once. Windows PowerShell: `python -m venv .venv`, `.venv\Scripts\Activate.ps1`, `pip install -r scripts/requirements.txt`. macOS and Linux: `python3 -m venv .venv`, `source .venv/bin/activate`, `pip install -r scripts/requirements.txt`. Check: `pytest --version` prints `pytest 9.2.0`. If PowerShell refuses to run the activate script: `Set-ExecutionPolicy -Scope CurrentUser RemoteSigned` and open a new terminal.

### 14.4 Web client

The client is the part of the product that people see; it is built with the stack's front end (React for A and C, Angular for B) into static files that the proxy serves (decision D-12).

**Scaffold, React (stacks A and C).** In `p03-chat`: Windows PowerShell `New-Item -ItemType Directory web, web\src | Out-Null`; macOS and Linux `mkdir -p web/src`. In `web/` create these files in full, then run `npm install` (it writes `package-lock.json` and `node_modules`; you see `added NNN packages`).

`web/package.json`:

```json
{
  "name": "chat-web",
  "private": true,
  "version": "1.0.0",
  "type": "module",
  "scripts": {
    "build": "tsc -b && vite build",
    "watch": "vite build --watch"
  },
  "dependencies": {
    "oidc-client-ts": "3.5.0",
    "react": "19.3.1",
    "react-dom": "19.3.1"
  },
  "devDependencies": {
    "@types/node": "26.6.6",
    "@types/react": "19.3.0",
    "@types/react-dom": "19.3.0",
    "@vitejs/plugin-react": "6.3.0",
    "typescript": "5.9.3",
    "vite": "8.3.8"
  }
}
```

`web/tsconfig.json`:

```json
{
  "files": [],
  "references": [
    { "path": "./tsconfig.app.json" },
    { "path": "./tsconfig.node.json" }
  ]
}
```

`web/tsconfig.app.json`:

```json
{
  "compilerOptions": {
    "target": "ES2022",
    "lib": ["ES2022", "DOM", "DOM.Iterable"],
    "module": "ESNext",
    "moduleResolution": "Bundler",
    "allowImportingTsExtensions": true,
    "resolveJsonModule": true,
    "isolatedModules": true,
    "verbatimModuleSyntax": true,
    "noEmit": true,
    "strict": true,
    "noUncheckedIndexedAccess": true,
    "skipLibCheck": true,
    "jsx": "react-jsx",
    "types": ["vite/client"],
    "tsBuildInfoFile": "./node_modules/.tmp/tsconfig.app.tsbuildinfo"
  },
  "include": ["src"]
}
```

`web/tsconfig.node.json`:

```json
{
  "compilerOptions": {
    "target": "ES2022",
    "lib": ["ES2022"],
    "module": "ESNext",
    "moduleResolution": "Bundler",
    "allowImportingTsExtensions": true,
    "isolatedModules": true,
    "verbatimModuleSyntax": true,
    "noEmit": true,
    "strict": true,
    "skipLibCheck": true,
    "types": ["node"],
    "tsBuildInfoFile": "./node_modules/.tmp/tsconfig.node.tsbuildinfo"
  },
  "include": ["vite.config.ts"]
}
```

`web/vite.config.ts`:

```ts
import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';

export default defineConfig({
  plugins: [react()],
});
```

`web/index.html`:

```html
<!doctype html>
<html lang="en">
  <head>
    <meta charset="UTF-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
    <title>Brightwater Chat</title>
  </head>
  <body>
    <div id="root"></div>
    <script type="module" src="/src/main.tsx"></script>
  </body>
</html>
```

Build: `npm run build` in `web/` writes `web/dist` (you see `built in` and a list of files under `dist/`). While developing: `npm run watch` rebuilds on every save; reload the page at http://localhost:8080 to see the change. `WEB_DIST_DIR` stays `./web/dist`. Source files you write: `src/main.tsx`, `src/App.tsx`, `src/auth.ts`, `src/api.ts`, `src/live.ts`, `src/store.ts`, `src/styles.css`.

**Scaffold, Angular (stack B).** In `p03-chat`:

```text
npx --yes -p @angular/cli@22.3.0 ng new chat-web --directory web --routing=false --style=css --ssr=false --skip-git --skip-tests --ai-config=none --package-manager=npm --defaults
cd web
npm install --save-exact angular-oauth2-oidc@22.0.2
```

(the same `ng new` flags as the [Angular 101 lesson 01](../../../tutorials/angular/101-zero-to-hero/phase-1-first-app/01-install-node-and-first-app.md)). Build with `npx ng build` (production) or `npx ng build --watch --configuration development`; the output folder is `web/dist/chat-web/browser`, so set `WEB_DIST_DIR=./web/dist/chat-web/browser` in `.env`. Use Angular interpolation (`{{ message.body }}`) for bodies; never `[innerHTML]`.

**Sign-in settings** (both frameworks):

| Setting | Value |
|---------|-------|
| Authority (issuer) | `http://localhost:8180/realms/chat` |
| Client id | `chat-web` |
| Redirect URI | `http://localhost:8080/` |
| Post-logout redirect URI | `http://localhost:8080/` |
| Response type and flow | `code` with PKCE (S256, done by the library) |
| Scope | `openid profile email` |
| Silent renew | on, with the refresh token. React: `oidc-client-ts` `automaticSilentRenew` (default on). Angular: call `setupAutomaticSilentRefresh()` of `angular-oauth2-oidc`. Nothing in this project depends on the exact moment of the renewal |
| Token storage | `sessionStorage` (the default of both libraries, cleared when the tab closes); never `localStorage` |

**Screens and behaviour** (everything the client must do; nothing else is required):

| Area | Behaviour |
|------|-----------|
| Header | App name; connection status text `Connected`, `Reconnecting` or `Offline` (from the state machine of 11.6); a Disconnect button while connected and a Connect button while offline (a testing aid for the demo: Disconnect closes the socket with code 1000 and stops reconnecting, Connect starts the state machine at `GettingTicket`); my display name; a Do not disturb toggle (`PATCH /me`); a bell with the count of unread notifications; a Sign out button |
| Sidebar | Two lists: Channels (public and private) and Direct messages (`GET /channels?scope=mine`). Each entry shows the name (direct: the peer's display name and a presence dot: green online, yellow away, grey offline), an unread badge with the number (hidden at 0, `aria-label` `3 unread`), and next to it an `@` mark with the mention count when `mentions > 0`; muted channels show the word `muted`. A Browse button lists public channels (`scope=public`) with a Join button. A New channel form (name, public or private). A New direct message search box (`GET /users?q=`) |
| Channel view | Title, topic, a Mute toggle (`PATCH` member `me`), a Members button (list), and for owners an Add member search. The message list shows oldest at the top, newest at the bottom |
| Message rows | Author display name, local time, body as plain text with line breaks kept (`white-space: pre-wrap`); a deleted message shows the italic text `Message deleted`; a Delete button on my own messages and, for a user with role `moderator`, on every message |
| Loading older | When the list is scrolled within 100 px of the top and `next_before` is not null, request the next page (`before=next_before`, limit 50), insert the messages above, and keep the visible message in place by adding the height of the inserted rows to `scrollTop` |
| Composer | Multi-line box; Enter sends, Shift+Enter inserts a line break; a counter `n/4000` (code points); Send is disabled for 0 or more than 4000. Each new message gets `crypto.randomUUID()` as `client_message_id`; a retry after an error reuses it. A pending message shows `sending` until its `ack` or `message` frame arrives. On `rate_limited` show `Too many messages, wait N s` using `retry_after_seconds` |
| Notifications | The bell opens a list (`GET /notifications`, newest first) with author, channel, excerpt and time; clicking an entry opens its channel; a Mark all read button calls `POST /notifications/read` |
| Reading | When the message list is scrolled to the bottom and the browser tab is visible, send `PUT /channels/{id}/read` with the highest `seq` shown (at most once per second); the badge becomes 0 from the response |
| Heartbeat | Send `heartbeat` right after the `hello` frame, then every 10 s, with `idle_seconds` = seconds since the last mouse, key, touch or scroll event (at most 86400) |

**Client data rules**
1. Messages per channel are kept by `seq`; a frame whose `seq` is already present is ignored (the sender receives both the `ack` and the `message` frame).
2. First connection order: open the socket, send `subscribe` for every channel with `after_seq` null, wait for each `subscribed` (its `seq` is the channel's latest), then load the visible channel's history. Frames and history overlap at most by `seq`, never leave a gap.
3. Reconnect: `subscribe` every channel with `after_seq` = the highest `seq` received for it; `status` `too_far` means discard that channel's messages and reload its history. After a reconnect also reload `GET /unread` and `GET /notifications`.
4. A channel that is not on screen: on a `message` frame by someone else add 1 to its unread count; on a `notification` frame add 1 to its mention count.
5. Rendering: text only, never HTML (React: render the string as a child; Angular: interpolation). The demo step 9 checks it.
6. Accessibility: the message list has `role="log"` and `aria-live="polite"`; every button has visible text; after sending, focus returns to the composer; everything works with the keyboard.
7. Errors from REST are shown with the problem `detail` text; a 401 triggers one silent token refresh and one retry, then the sign-in screen.

There is no admin or moderation screen: use the API with `curl` (demo steps 14 and 15).

## 15. Sprint plan

Six weeks, 12 hours each (72 hours). Every week ends with a demo against its exit checks. A step is done only when its "You see" column is true. Items marked with a requirement id finish that requirement for the week shown in 5.3. If you fall behind: cut stretch goals first, then R-12, then R-11. Never cut R-05 or R-17.

The shell commands below assume the project folder `p03-chat` as current folder and the virtual environment of 14.3 active. Use `curl.exe` in PowerShell and `curl` elsewhere.

### Week 1: Walking skeleton (R-01, R-02, R-04, R-16 server side, R-19, R-20 start, N-06)

| Step | Hours | Do | You see |
|------|-------|----|---------|
| 1.1 | 1.5 | Create `p03-chat`, run `git init`. Create `.gitignore`, `.gitattributes` (8.2), `.env.example` (8.3). Copy it to `.env` (8.3). Create the folders of 8.1. Commit | `git check-ignore .env` prints `.env`; `git status` does not list `.env` |
| 1.2 | 2.0 | Create `docker-compose.yml` (8.4), `proxy/nginx.conf` (8.6), `keycloak/realm-chat.json` (8.7), `db/init/00-roles.sh` and `01-migrate.sh` (8.5), `db/migrations/0001_schema.sql` containing only the line `select 1;`, and `web/dist/index.html` containing `<!doctype html><title>Brightwater Chat</title><p>client goes here</p>`. Start the data services: `docker compose up -d db keycloak` | `docker compose ps` shows `db` and `keycloak` `healthy` (Keycloak up to 90 s). `docker compose exec -T db psql -U chat_owner -d chat -c "\du"` lists `chat_app` and `chat_owner`. `curl.exe -s http://localhost:8180/realms/chat/.well-known/openid-configuration` starts with `{"issuer":"http://localhost:8180/realms/chat"`. The token command of 8.7 prints `3600` (or a token variable on macOS and Linux) |
| 1.3 | 1.5 | Write `0001_schema.sql` (all 10 tables, constraints and indexes of 9.1 and 9.2, and the grants of 8.5) and `0002_seed_base.sql` (9.4). Recreate from empty: `docker compose down -v`, then `docker compose up -d db keycloak` | `docker compose exec -T db psql -U chat_owner -d chat -c "\dt"` lists 10 tables; `select count(*) from app_user` gives 6 and `select count(*) from app_setting` gives 8. Typical failure: `ERROR:  syntax error at or near ...` in `docker compose logs db`: fix the file and run `down -v` again (init scripts run only on an empty volume) |
| 1.4 | 2.0 | Scaffold the backend (14.2) with: environment loading, JSON logging (12.9), request id and `X-Instance` headers, problem details for every error and for 404 and 405 (10.1), the database pool, the dedicated `LISTEN chat_events` connection with its readiness flag (no dispatching yet), `GET /health` (O-01) and the Dockerfile. Run `docker compose up -d --build` | `docker compose ps` shows 5 services running. `curl.exe -s http://localhost:8101/health` prints `{"status":"ok","instance":"chat-1","database":"up","bus":"up"}`; port 8102 says `chat-2`; `curl.exe -s http://localhost:8080/health` answers from either. `curl.exe -si http://localhost:8101/nope` shows `404`, `application/problem+json` and `"code":"not_found"` |
| 1.5 | 1.5 | Token validation (13.1), the role check, the `app_user` upsert, `GET /me` (O-02), `PATCH /me` (O-03). Obtain a token (8.7) | With the token: `curl.exe -s -H "Authorization: Bearer $env:TOKEN" http://localhost:8101/me` prints `{"id":"a0000000-0000-4000-8000-000000000001","username":"lena","display_name":"Lena Voss","roles":["member"],"do_not_disturb":false}`. Without the header: 401 with `"code":"unauthenticated"` |
| 1.6 | 2.5 | Implement O-05 to O-16 (users, channels, direct channels, members, history with the keyset cursor, posting with 12.1 including the `pg_notify` of step 7). No rate limits, no mentions yet | The tests of step 1.7 pass |
| 1.7 | 1.0 | Write `pytest.ini`, `tests/conftest.py` (fixtures of 16.1) and tests T-01 to T-06 (T-05 without the `subscribe` part), T-12, T-25 (the status types that exist now: 401, 403, 404, 405, 413, 415, 422) | `pytest -k "T01 or T02 or T03 or T04 or T05 or T06 or T12 or T25"` prints `8 passed` |

**Exit checks (Week 1):** the five containers run; both `/health` calls are 200; the eight tests pass; `git ls-files` lists no `.env`. Demo: create a private channel as Omar, add Lena, post 3 messages as Lena and Omar, read them back newest first, and show that Nora gets 404 `channel_not_found`.

### Week 2: Live delivery and resume (R-03, R-05, R-06, R-07, R-16 client, R-17 code, N-02 single instance)

| Step | Hours | Do | You see |
|------|-------|----|---------|
| 2.1 | 1.5 | `live_ticket` use: `POST /live/tickets` (O-23, 12.3); handshake of 11.1 (origin, version, ticket, connection cap not yet), `hello` frame, the 4001 timer, the 4008 silence timeout, 1009 and 4006 | A Python snippet or `scripts/` helper connecting with a ticket and `Origin: http://localhost:8080` prints the `hello` frame; with `Origin: https://evil.example` the handshake fails with status 403 |
| 2.2 | 2.5 | The dispatcher of 12.2: listener events to frames, gap rule, sweep every 15 s, listener reconnect with resync, bounded queues (the close at overflow can wait for week 5) | Two connections to different instances both receive a message posted over REST on one of them |
| 2.3 | 2.0 | `subscribe` with the resume procedure, `unsubscribe`, `post` over the socket with `ack` and `error`, `heartbeat` answered with `ack` (no presence yet), bus event `member` and the unsubscribe on removal | T-08 and T-09 scenarios work in a manual Python session |
| 2.4 | 3.0 | Web client (14.4): sign-in, header status and Disconnect/Connect, sidebar with channels and Join, channel view, composer, message list with live frames, connection state machine of 11.6 with resume, text-only rendering. Build with `npm run build` (React) or `npx ng build` (Angular) | http://localhost:8080 shows the sign-in; after signing in as `lena` the header says `Connected` |
| 2.5 | 1.5 | `scripts/latency.py` (16.2); tests T-07, T-08, T-09, T-10, T-11, T-29, T-30, and the `subscribe` part of T-05 | `pytest -k "T05 or T07 or T08 or T09 or T10 or T11 or T29 or T30"` prints `8 passed` (takes about 3 minutes) |
| 2.6 | 1.5 | Add the 5-minute cleanup of old tickets; run the whole suite so far; commit | `pytest` prints `15 passed` |

**Exit checks (Week 2):** `python scripts/latency.py --sender-port 8101 --receiver-port 8101 --count 200 --interval-ms 600` prints a last line `latency p50_ms=<n> p95_ms=<n> max_ms=<n> count=200` with `p95_ms` below 300; demo steps 3, 4, 5 (the live post), 7 (Disconnect, 5 posts, Connect: exactly 5 messages appear once) and 9 of 16.3 work.

### Week 3: History and unread (R-08, R-09, N-03, N-04)

| Step | Hours | Do | You see |
|------|-------|----|---------|
| 3.1 | 2.0 | Write `scripts/seed_messages.sql` and `scripts/seed.py` (9.5). Run `python scripts/seed.py` on a database with no messages (`docker compose down -v`, `up -d --build`) | The script prints `users 126`, `channels 50`, `messages 1000000` |
| 3.2 | 2.0 | Run the history query of 9.6 under `EXPLAIN (ANALYZE, BUFFERS)` from `psql`; save the output in `docs/explain-history.txt`. Write `scripts/history_bench.py` (16.2) | The file contains `Index Scan Backward using message_channel_seq_uq`; no `Seq Scan` |
| 3.3 | 2.0 | `PUT /channels/{id}/read` (O-18), `GET /unread` (O-19), `scripts/unread_bench.py` | `GET /unread` for Lena returns 50 items; the `renders` item has `unread` 17 |
| 3.4 | 3.5 | Client: infinite scroll upwards with the cursor, unread badges, reading rule of 14.4, mention mark placeholder (shown from week 4) | Scrolling up in `renders` loads 50 messages per step with the view not jumping |
| 3.5 | 1.5 | Tests T-13, T-14, T-15 | `pytest -k "T13 or T14 or T15"` prints `3 passed` |
| 3.6 | 1.0 | Start `docs/decisions.md`: for D-01 to D-03, one paragraph each with the trade-off in your words and the measured or observed evidence | The file has three headed paragraphs |

**Exit checks (Week 3):** `python scripts/history_bench.py` last line `history p95_ms=<n> requests=200` with n below 100; `python scripts/unread_bench.py` last line `unread p95_ms=<n> requests=200` with n below 50; `docs/explain-history.txt` as above; demo step 6 and step 12 of 16.3.

### Week 4: Presence and notifications (R-10 to R-14)

| Step | Hours | Do | You see |
|------|-------|----|---------|
| 4.1 | 1.5 | Presence (12.8): heartbeat handling with the 5 s write throttle, the reaper, `presence` events, `GET /channels/{id}/presence` (O-20); client presence dots | In demo step 8 the dot turns grey within 36 s after Disconnect |
| 4.2 | 2.0 | Mentions and notifications (12.4): parse, rows, `notification` events and frames, O-21, O-22; client bell and mention marks | Demo step 5: the mention mark and the bell show 1, then 0 after reading |
| 4.3 | 1.5 | Mute and do-not-disturb: O-13 `muted`, O-03 `do_not_disturb`, rules in 12.4; client toggles | Demo step 10 |
| 4.4 | 3.5 | The settings loader (re-reads `app_setting` every 5 s), `GET` and `PUT /admin/settings` (O-25, O-26), then the digest worker (12.5) and `GET /me/digests` (O-04) | `PUT /admin/settings` with `{"digest_offline_seconds": 20}` as Priya returns 200 with that value; the T-18 scenario by hand gives one digest in `GET /me/digests` |
| 4.5 | 2.0 | Delete (12.7), O-17, O-28; client Delete button and `Message deleted` rendering | Demo step 11 |
| 4.6 | 1.5 | Tests T-16 to T-21 | `pytest -k "T16 or T17 or T18 or T19 or T20 or T21"` prints `6 passed` |

**Exit checks (Week 4):** the six tests pass (T-18 takes 65 to 100 s, T-19 about 50 s); demo steps 5, 8, 10, 11 and 15 of 16.3.

### Week 5: Protection (R-15, R-21, R-22, N-01, N-05 partly, N-07)

| Step | Hours | Do | You see |
|------|-------|----|---------|
| 5.1 | 2.0 | Rate limiter (12.6): message, ticket, connection, channel and frame limits read from the settings loader; 429 with `Retry-After`; the 429 case of T-25 | T-22, T-23, T-24, T-33 scenarios work by hand |
| 5.2 | 1.5 | Close codes 4004 and 4005 with the 256-frame queue; the `rate_limit_hits` and other counters; `GET /admin/metrics` (O-27) | `curl.exe` with Priya's token (demo step 14) prints the JSON of O-27 |
| 5.3 | 2.5 | `scripts/flood.py` and `scripts/load_connections.py` (16.2); run the N-01 load test and the CPU samples of 16.2 during a flood; record the numbers in `docs/performance.md` | Flood prints `accepted=20 rejected=80` with every CPU sample under `50.00%`; the load test completes with memory growth under 300 MB |
| 5.4 | 2.0 | Tests T-22, T-23, T-24, T-28, T-32, T-33 and the finished T-25 | `pytest -k "T22 or T23 or T24 or T25 or T28 or T32 or T33"` prints `7 passed` |
| 5.5 | 2.0 | Fill `docs/owasp.md`: the table of 13.3 with a link or output as evidence per row; run the log check of 16.2 (N-07) | Every row has evidence; the grep prints nothing |
| 5.6 | 2.0 | Check the unit of every limit in your code against 9.3; run the full suite; fix failures; commit | `pytest` prints `30 passed` (T-26, T-27 and T-31 are written in week 6) |

**Exit checks (Week 5):** `python scripts/flood.py --url ws://localhost:8101/live --user lena --channel renders --count 100 --seconds 2` prints `accepted=20 rejected=80`; demo steps 13 and 14; `docs/owasp.md` complete.

### Week 6: Scale out and demo (R-17, R-18, N-02 across instances, N-05, N-03 to N-04 final numbers)

| Step | Hours | Do | You see |
|------|-------|----|---------|
| 6.1 | 2.0 | Graceful shutdown (12.10); `scripts/failover.py` (16.2) | `docker compose stop chat-1` takes under 15 s and the clients of the demo reconnect (demo step 17) |
| 6.2 | 2.0 | Cross-instance checks: test T-26; run the latency script with `--sender-port 8101 --receiver-port 8102` | Last line `latency ... p95_ms=<n>` with n below 500 |
| 6.3 | 1.5 | Finish `docs/decisions.md` (D-04 to D-06) and `docs/as-built.md` (every deviation from this TDD, with the reason) | Both files exist and name every deviation or say `none` |
| 6.4 | 1.5 | Write `docs/scaling-notes.md` with the four headings of section 20 | One page |
| 6.5 | 2.0 | Finish `docs/openapi.yaml` (OpenAPI 3.1, every operation of section 10) and `docs/live-protocol.md` (section 11 with your real examples) | A validator accepts the OpenAPI file (`npx --yes @redocly/cli@2.87.0 lint docs/openapi.yaml` ends without error lines; typical final message: `Your API description is valid`) |
| 6.6 | 1.5 | `scripts/smoke.py` (16.4) and the README | `python scripts/smoke.py` ends with `ALL 10 PASSED` |
| 6.7 | 1.5 | Run the whole suite, the demo script of 16.3 once with a recording or screenshots, then the cleanup of 8.8 and the proof of 16.5 | `pytest` prints `33 passed`; the cleanup proof prints nothing |

**Exit checks (Week 6):** all 33 tests pass; N-01 to N-04 have measured numbers in `docs/performance.md`; the demo runs top to bottom; the cleanup proof is empty.

## 16. Verification

### 16.1 Automated tests (T-01 to T-33)

All tests are black-box (decision D-14): they call the running stack. Put them in `tests/` as pytest functions named `test_T01_...` to `test_T33_...` (so `pytest -k T07` selects one).
Every `Given` creates its own data (channel names `t-` plus 8 random hexadecimal characters; client message ids are fresh UUIDs), so tests can run in any order and the database is never reset.

`tests/conftest.py` provides these fixtures:

| Fixture | Behaviour |
|---------|-----------|
| `token(user, client="chat-smoke")` | Password grant against `http://localhost:8180/realms/chat/protocol/openid-connect/token`; caches each token for 50 minutes (the short-lived client `chat-smoke-short` is never cached) |
| `api(user, port=8101)` | An `httpx.Client` with base URL `http://localhost:<port>` and the user's bearer token |
| `live(user, port=8101, origin="http://localhost:8080")` | Async context manager: requests a ticket, opens `ws://localhost:<port>/live?ticket=...&v=1` with the `Origin` header, reads `hello`, and offers `send(type, channel_id, payload)` and `recv(type, timeout)` (returns the next frame of that type, raises on timeout or on close with the code) |
| `new_channel(kind, owner, members)` | Creates a channel through the API and joins the members; returns its id |
| `settings` (session scope, automatic) | If `GET /admin/settings` exists (week 4 onward, step 4.4): before the session sets `tickets_per_minute` 100000, `messages_per_window` 100000, `connections_per_user` 100, `channels_per_hour` 100000, waits 6 s; after the session restores 5, 20, 5, 10 and the digest keys to 900 and 60. Tests T-18, T-22, T-23, T-24, T-32 and T-33 set their own values with the helper `with_settings(**values)` (sets, waits 6 s, restores the session values) |
| `purge_test_channels()` and session cleanup | Runs `docker compose exec -T db psql -U chat_owner -d chat -c "DELETE FROM channel WHERE name LIKE 't-%' OR name LIKE 'smoke-%'" -c "UPDATE channel SET created_at = created_at - interval '2 hours' WHERE created_by IN ('a0000000-0000-4000-8000-000000000001', 'a0000000-0000-4000-8000-000000000002') AND created_at > now() - interval '1 hour'"` (the cascade removes members, messages and notifications of every test channel; the second statement ages any channel that Lena or Omar created by hand in the last hour, so the channel-creation count of R-15 starts at 0). It runs automatically after the session, so a test run never leaves Lena or Omar near the 100-channel limit (`membership_limit`); T-33 calls it explicitly first. A test that changes a user setting (`do_not_disturb`, mute) restores it in a `finally` block |

| Id | Req | Given | When | Then |
|----|-----|-------|------|------|
| T-01 | R-02 | A public channel with members `lena`, `omar`, `yuki`, `priya`, `nora` | The five users together post 1,000 messages (200 each, bodies `msg <user> <n>`, unique client ids, 20 requests in flight, alternating ports 8101 and 8102) | All 1,000 responses are 201; reading history in pages of 100 gives `seq` 1 to 1000 with no duplicate and no gap; `last_seq` is 1000 |
| T-02 | R-02 | Lena is a member of a new channel | She posts `{"client_message_id":"<uuid>","body":"hi","author":{"id":"<Omar's id>"},"seq":999,"created_at":"2001-01-01T00:00:00Z","deleted_at":"2001-01-01T00:00:00Z"}` | 201; `author.id` is Lena's id, `seq` is 1, `created_at` is within 5 s of now, `deleted_at` is null |
| T-03 | R-04 | Lena posts id C with body `one` | She posts id C again with body `two` | First answer 201, second 200; both have the same `id` and `seq` 1 and body `one`; history has 1 message |
| T-04 | R-04 | Lena, new channel | 10 identical requests (same C) arrive in parallel | Exactly one 201 and nine 200; history has 1 message; `last_seq` is 1 |
| T-05 | R-01 | Private channel (Omar owner, Lena member), Nora is not a member | Nora calls `GET .../messages`, `POST .../messages`, `GET /channels/{id}` and (from week 2) sends `subscribe` over the socket | Each REST call is 404 `channel_not_found`; the subscribe gives an `error` frame `channel_not_found`; Nora never receives a `message` frame of that channel |
| T-06 | R-01 | Public channel, Nora has not joined | Nora calls `GET .../messages` and `POST .../messages`, then `GET /channels/{id}` | First two: 403 `not_a_member`; the last: 200 with `my_role` null |
| T-07 | R-03 | Lena and Omar connected and subscribed to one channel | Omar posts `ping` | Lena receives a `message` frame with `seq` 1 and body `ping` within 2 s (latency is measured by `latency.py`) |
| T-08 | R-05 | Lena subscribed and has seen `seq` 3; she closes the socket (code 1000) | Omar posts 50 messages, 60 s pass, Lena reconnects with a new ticket and subscribes with `after_seq` 3 | She receives `message` frames `seq` 4 to 53 in order, exactly once, then `subscribed` with `status` `ok` and `replayed` 50. From week 3 on (the seeded channel `renders` exists): she also subscribes to `renders` with `after_seq` 1 and receives no `message` frame but `subscribed` with `status` `too_far` and `replayed` 0 |
| T-09 | R-05 | Omar posts one message every 20 ms for 5 s (250 messages) | Lena meanwhile disconnects and reconnects 10 times (every 500 ms), each time subscribing with her highest `seq`, and finally resumes once more after the posting ends | Everything Lena received for the channel is exactly `seq` 1 to 250 with no duplicate and no gap |
| T-10 | R-06 | Lena's token from client `chat-smoke-short` (60 s), connected | The token expires | The server closes with code 4001 and reason `token_expired` between 50 and 65 s after the token was issued; a new token and ticket then give a new `hello` |
| T-11 | R-07 | Three fresh tickets | Handshakes with `Origin: https://evil.example`, with no `Origin`, and with `Origin: http://localhost:8080` | 403, 403 and 101 |
| T-12 | R-16 | Lena in a new channel | She posts: (a) `<script>alert(1)</script>`; (b) `a`, U+0000, `b`, U+0007, `c`; (c) 4,000 times `x`; (d) 4,001 times `x`; (e) 4,000 times the emoji U+1F600; (f) three spaces; (g) `line1` CR LF `line2` | (a) 201 and the returned body is identical; (b) 201 and body `abc`; (c) 201; (d) 422 with an error for field `body`; (e) 201; (f) 422; (g) 201 and body `line1\nline2` |
| T-13 | R-08 | Seeded channel `renders` (`last_seq` at least 608,000: the flood and demo post a few more), Lena a member | She reads 20 pages with `limit=50`, starting without `before` and following `next_before` | 1,000 distinct `seq`, falling by exactly 1 from `latest_seq` of the first page down to `latest_seq` minus 999; the 95th-percentile response time of the 20 calls is under 100 ms |
| T-14 | R-08 | A channel with 120 messages; Lena reads page 1 (`limit=50`: `seq` 120 to 71, `next_before` 71) | 30 new messages (121 to 150) are posted, then she reads page 2 with `before=71` | Page 2 is `seq` 70 to 21, with no repeat of a `seq` of 71 or higher and no gap |
| T-15 | R-09 | Lena has marker 0 in a channel; Omar posts 17 messages | Lena calls `GET /unread`; `PUT .../read` with `seq` 17; Omar posts 2 more; she sends `PUT` with `seq` 5; then `PUT` with `seq` 999 | Unread is 17; after the first `PUT`: `last_read_seq` 17, `unread` 0; after the 2 posts: unread 2; after `seq` 5: `last_read_seq` stays 17 and unread 2; after `seq` 999: `last_read_seq` 19 and unread 0 |
| T-16 | R-10, R-11 | Channel with Omar (owner) and Lena; Nora is not a member; Lena is connected and subscribed | Omar posts `@lena and @nora, render ready`, then `mail a@b.com and @omar` | Lena has exactly 1 notification (`kind` `mention`, `seq` 1, `excerpt` `@lena and @nora, render ready`) and `mentions` 1 in `GET /unread`; her connection receives one `notification` frame for it within 2 s; Nora and Omar have none from this channel |
| T-17 | R-12 | Lena muted the channel; later unmuted with do-not-disturb on | Omar posts `@lena hi` twice while muted, then `@lena again` after unmuting with do-not-disturb on | While muted: Lena's `unread` is 2 and she has no notification. After: 1 notification with `suppressed` true and no `notification` frame on her live connection within 2 s. At the end the test sets do-not-disturb back to false |
| T-18 | R-11 | Settings `digest_offline_seconds` 20 and `digest_interval_seconds` 5; `nora` is a member of the channel, connects, sends one heartbeat and disconnects | Omar posts 5 messages each mentioning `@nora`; the test waits up to 75 s | `GET /me/digests` as Nora has exactly 1 record with `notification_count` 5, subject `You have 5 unread mentions` and 5 body lines; 25 s later there is still 1 record |
| T-19 | R-13 | Omar and Yuki share a channel and are connected | Yuki sends one heartbeat and then nothing | Omar receives `presence` for Yuki with `state` `offline` between 29 and 36 s after that heartbeat; later the server closes Yuki's socket with 4008 |
| T-20 | R-13 | Same as T-19, Yuki `online` | Yuki sends `heartbeat` with `idle_seconds` 301, then 0 | Omar receives `presence` `away` within 2 s, then `online` within 2 s |
| T-21 | R-14 | Omar's message `seq` 1 (body `@lena see this`, so Lena has 1 notification) in a public channel; Yuki (moderator), Lena and Omar are members and subscribed | Lena deletes it; Yuki deletes it with `reason=spam`; Yuki deletes it again; Yuki deletes a message in a public channel she has not joined; Omar deletes his own message `seq` 2 | Lena: 403 `forbidden`. Yuki: 204 and Lena receives a `deleted` frame for `seq` 1; history shows body null and `deleted_at` set; Lena's `GET /notifications` no longer lists that message; the log has one entry (`actor_role` `moderator`, `seq` 1, reason `spam`); second delete 204 and no second entry; the other channel: 403 `not_a_member`. Omar: 204 with `actor_role` `author` |
| T-22 | R-15 | `with_settings(messages_per_window=20, messages_window_seconds=10)`; Lena connected to port 8101; she has not posted for 10 s | She sends 100 `post` frames within 2 s | Exactly 20 `ack` and 80 `error` frames `rate_limited` (each with `retry_after_seconds` from 1 to 10); the socket stays open; 10.5 s after the first frame one more post is accepted; `rate_limit_hits.messages` on port 8101 grew by 80. After a further 10 s without posts, over REST: the 21st post inside 10 s is 429 with an integer `Retry-After` from 1 to 10 |
| T-23 | R-15 | `with_settings(tickets_per_minute=5)`, user `load` has requested no ticket for 60 s | `load` requests 6 tickets in a row | Five 201 and then 429 `rate_limited` with `Retry-After` from 1 to 60; after that many seconds a request gives 201 |
| T-24 | R-15 | `with_settings(connections_per_user=5)` | Lena opens 5 connections to port 8101, then a 6th | The 6th handshake is 429 `connection_limit` with `Retry-After: 5`; after closing one connection a new one gets 101 |
| T-25 | R-19 | Running stack | Requests: `GET /me` without token; Nora `GET /channels/<public channel id>/messages` (not joined); `GET /nope`; `DELETE /me`; a 70 KiB body to `POST /channels`; `POST /channels` with `Content-Type: text/plain`; `POST /channels` with name `A`; the 21st message post within 10 s | 401, 403, 404, 405 (with `Allow`), 413, 415, 422, 429; each has content type `application/problem+json`, JSON fields `type` `urn:p03:problem:<code>`, `status` equal to the HTTP status, `code`, `request_id` equal to the `X-Request-Id` header; the 422 has `errors[0].field` |
| T-26 | R-17 | Lena connected to port 8101, Omar to port 8102, both subscribed to one channel | Omar posts 100 messages | Both connections receive `seq` 1 to 100 exactly once, in order |
| T-27 | R-18 | Lena and Omar connected through the proxy (port 8080) to one channel; `hello.instance` tells Lena's instance | The test runs `docker compose stop <Lena's instance>` while Omar posts 1 message per second for 20 s | Lena receives close 1001 `going_away`, gets a new `hello` within 10 s of the close, and in the end has every message Omar posted exactly once in order. The test then runs `docker compose start <instance>` and `docker compose restart proxy` |
| T-28 | R-22 | Tokens of all personas | Each row of the matrix in 13.2 is called with every persona (parametrised) | Every cell returns the status given there; every operation of section 10.2 except O-01 returns 401 without a token (O-24: 401 `invalid_ticket` without a ticket) |
| T-29 | R-06 | Three tickets | Ticket 1 used twice; ticket 2 used after 31 s; handshake with `v=2` and a valid ticket | Ticket 1: 101 then 401 `invalid_ticket`; ticket 2: 401 `invalid_ticket`; `v=2`: 400 `unsupported_protocol` |
| T-30 | R-01 | Omar owns a private channel with Lena, who is connected and subscribed; Omar posted `@lena hello` (Lena has 1 notification from this channel) | Omar removes Lena (`DELETE .../members/<Lena>`), then posts a message | Within 2 s Lena receives `membership` `removed`; she receives no `message` frame afterwards; her `subscribe` gives `error` `channel_not_found`; her `GET .../messages` is 404; her `GET /notifications` no longer lists the channel |
| T-31 | R-20 | Stack running | `docker compose stop db`; wait 5 s; `GET :8101/health`; `docker compose start db`; poll health | During the outage: 503, `code` `unavailable`, `database` `down`. Within 30 s of the start: 200 with `database` `up` and `bus` `up` (the listener reconnected) |
| T-32 | R-21 | Priya's token; Lena has not posted for 10 s | `PUT /admin/settings` with `{"messages_per_window": 3}`; wait 6 s; Lena posts 4 messages to port 8101; then `PUT` with `{"messages_per_window": 0}`, then with `{"foo": 1}` | 200; the 4th post is 429; `rate_limit_hits.messages` on port 8101 grew by at least 1; both bad bodies are 422; the settings are restored |
| T-33 | R-15 | `purge_test_channels()` has just run and `with_settings(channels_per_hour=3)` | Omar creates 4 channels, then Lena creates 1 | Omar: 201, 201, 201, then 429 `rate_limited`; Lena: 201 |

**Run time:** T-08, T-10, T-18, T-19 and T-29 wait on purpose; the whole run takes under 15 minutes (N-05).

### 16.2 Measurements and scripts

Every script reads the same ports as the tests (`--port` or `--url` override them), takes tokens from Keycloak like `conftest.py`, and ends with the single result line shown. Write them in Python 3.12 with the libraries of 14.3. Percentiles use the nearest-rank rule: sort ascending, take the element at position `ceil(p x n)` counting from 1.

| Script | Arguments (defaults) | What it does | Last output line | Pass |
|--------|----------------------|--------------|------------------|------|
| `seed.py` | none | Runs `seed_messages.sql` (9.5) and then counts rows | `users 126`, `channels 50`, `messages 1000000` (one per line) | exact counts |
| `latency.py` | `--sender-port 8101 --receiver-port 8101 --count 200 --interval-ms 600` | Lena and Omar join a new channel; Omar's socket is on the receiver port, Lena's on the sender port; Lena posts `count` messages with unique client ids, one every `interval-ms`; for each message the time from just before the `post` frame is sent (`time.perf_counter_ns`) to the arrival of the `message` frame on Omar's socket is one sample | `latency p50_ms=<n> p95_ms=<n> max_ms=<n> count=200` | N-02: `p95_ms` under 300 (same port) or under 500 (ports 8101 and 8102) |
| `history_bench.py` | `--port 8101` | As Lena on `renders`: 10 walks of 20 pages (`limit=50`); walk i starts at `before` = a random integer from 1,000 to 608,000 (`random.Random(42)`) and follows `next_before`; one persistent HTTP connection; 200 timed requests | `history p95_ms=<n> requests=200` | N-03: under 100 |
| `unread_bench.py` | `--port 8101` | As Lena: 10 warm-up calls, then 200 timed `GET /unread` calls; fails if the response has fewer than 50 items (50 right after seeding) | `unread p95_ms=<n> requests=200` | N-04: under 50 |
| `flood.py` | `--url ws://localhost:8101/live --user lena --channel renders --count 100 --seconds 2` | Waits 10 s so the user's window is empty, connects, sends `count` post frames evenly over `seconds`, counts `ack` frames and `error` frames with `rate_limited` | `accepted=<n> rejected=<n>` | `accepted=20 rejected=80` with default settings |
| `load_connections.py` | `--port 8101 --idle 1000 --active 100 --duration 600` | As Priya sets `connections_per_user` 1200, `tickets_per_minute` 2000, `messages_per_window` 5000 (restored at the end, also on failure); as `load` creates a public channel; opens `idle + active` connections, 50 per second; every connection sends a heartbeat every 10 s; the active ones subscribe to the channel and post one message every 10 s; 60 s after the last connection opens it reads the memory of the container (`docker stats --no-stream --format "{{.MemUsage}}" <id from docker compose ps -q chat-1>`, the first number, converted to MiB), at `duration` seconds after that it reads it again | `load connections=1100 closed_unexpectedly=0 mem_start_mb=<n> mem_end_mb=<n> growth_mb=<n>` | N-01: `closed_unexpectedly=0` and `growth_mb` under 300 |
| `failover.py` | none | The scenario of T-27 as a script | `failover reconnect_seconds=<n> missed=0 duplicates=0` | `reconnect_seconds` under 10 |

**CPU during the flood (R-15, 50 percent):** in a second terminal, while `flood.py` runs, run five times at 1-second intervals: Windows PowerShell `docker stats --no-stream --format "{{.CPUPerc}}" (docker compose ps -q chat-1)`; macOS and Linux `docker stats --no-stream --format "{{.CPUPerc}}" $(docker compose ps -q chat-1)`. Docker reports 100 percent for one fully used core; every sample must be under `50.00%`.

**N-07 log check:** after a full test run save the logs and search them. Windows PowerShell:

```powershell
docker compose logs --no-color chat-1 chat-2 | Out-File -Encoding utf8 p03.log
Select-String -Path p03.log -Pattern 'alert\(1\)|eyJ|ticket=[A-Za-z0-9_-]{20,}'
```

macOS and Linux: `docker compose logs --no-color chat-1 chat-2 > p03.log` then `grep -E 'alert\(1\)|eyJ|ticket=[A-Za-z0-9_-]{20,}' p03.log`. Both searches must print nothing (`alert(1)` is a body from T-12, `eyJ` starts every JWT, the third pattern is an unredacted ticket).

### 16.3 Demo script

Run once at the end, from a clean start. Window A is a normal browser window, window B a private (incognito) window, window C a second private window opened later. Record the screen or take screenshots at steps 5, 7, 8, 11 and 17.

| Step | Do | Expected result |
|------|----|-----------------|
| 1 | `docker compose down -v --remove-orphans`, then `docker compose up -d --build`; poll `curl.exe -s http://localhost:8080/health` every 5 s | `{"status":"ok",...}` within 90 s; note the time |
| 2 | `python scripts/seed.py` | `users 126`, `channels 50`, `messages 1000000` |
| 3 | Window A: open http://localhost:8080, sign in as `lena` / `lena-local-fake` | The header says `Connected`; the sidebar lists 50 channels; `renders` shows an unread badge of 17 |
| 4 | Window B: sign in as `omar` / `omar-local-fake` | The header says `Connected`; `renders` has no badge |
| 5 | In B open `renders` and post `Render 12 is ready @lena`. In A watch, then open `renders` and scroll to the bottom | In A the message appears within a second; the badge becomes 18 and an `@ 1` mark and a bell count of 1 appear; after scrolling to the bottom the badge, the mark and the bell count go to 0 |
| 6 | In A scroll up in `renders` for 8 pages | Each step loads 50 older messages; the numbers in `Seed message <n> in renders` fall by 1 each with no repeat and no jump |
| 7 | In A click Disconnect (status `Offline`). In B post `missed 1` to `missed 5`. In A click Connect | Within 3 s A shows exactly `missed 1` to `missed 5` once each, in order; status `Connected` |
| 8 | In B start a direct message with Lena (search `le`). In A click Disconnect | B's dot for Lena is green; within 36 s it turns grey; after A clicks Connect it turns green within 3 s |
| 9 | In A post `<script>alert(1)</script> <b>bold</b>` in `renders` | A and B show exactly that text; no dialog appears; nothing is bold |
| 10 | In A mute `renders`; in B post `@lena hello` | In A the badge grows by 1, the bell count stays; unmute |
| 11 | Window C: sign in as `yuki` / `yuki-local-fake`; Browse, Join `renders`; delete Omar's `Render 12 is ready @lena` | In A and B that message turns into `Message deleted` at once |
| 12 | `docker compose exec -T db psql -U chat_owner -d chat -c "EXPLAIN (ANALYZE, BUFFERS) SELECT m.id, m.seq, m.body FROM message m WHERE m.channel_id = (SELECT id FROM channel WHERE name = 'renders') AND m.seq < 300000 ORDER BY m.seq DESC LIMIT 51"` | The plan contains `Index Scan Backward using message_channel_seq_uq on message m` and an `Execution Time` of a few milliseconds |
| 13 | `python scripts/flood.py --url ws://localhost:8101/live --user lena --channel renders --count 100 --seconds 2` | `accepted=20 rejected=80` |
| 14 | Get Priya's token (8.7 with `username=priya`, `password=priya-local-fake`), then call `curl.exe -s -H "Authorization: Bearer $env:TOKEN" http://localhost:8101/admin/metrics` (macOS and Linux: `curl -s -H "Authorization: Bearer $TOKEN" ...`) | JSON with `"instance":"chat-1"` and `rate_limit_hits.messages` of at least 80 |
| 15 | Get Yuki's token the same way and call `.../moderation/log` on port 8101 | The newest entry has `actor` `yuki`, `actor_role` `moderator`, `action` `delete_message` |
| 16 | In A and B open the browser developer tools, Network tab, filter `WS`, select the `live` request, read the response header `X-Instance` | A and B show `chat-1` and `chat-2` in either order (reload one window until they differ); a message posted in one appears in the other |
| 17 | `docker compose stop chat-1` (Window with `chat-1` shows the change); keep posting in the other window | The window that was on `chat-1` shows `Reconnecting` and returns to `Connected` within 10 s; no message is missing or doubled. Then `docker compose start chat-1` and `docker compose restart proxy` |
| 18 | `docker compose down -v --remove-orphans --rmi local`, then the proof of 16.5 | The proof prints nothing |

### 16.4 Smoke script

`python scripts/smoke.py` runs once on a clean stack, resets the settings to their defaults as Priya first, and prints one line per step (11 lines in total, exit code 0 when all pass, 1 at the first failure with `FAIL <step number> <reason>`):

```text
PASS 01 health chat-1 chat-2
PASS 02 tokens lena omar nora priya
PASS 03 private channel created and lena added
PASS 04 live message seq 1 delivered from chat-2 to chat-1
PASS 05 outsider rejected channel_not_found
PASS 06 resume delivered seq 2 to 6 once
PASS 07 history pages [6, 5] and [4, 3]
PASS 08 unread 6 then 0
PASS 09 flood accepted 20 rejected 10
PASS 10 metrics rate_limit_hits.messages grew by 10
ALL 10 PASSED
```

What each step does: 01 calls `/health` on both ports. 02 obtains the tokens of the four users. 03 Omar creates a private channel `smoke-<hex>` and adds Lena. 04 Lena connects to port 8101, Omar to 8102, both subscribe; Omar posts; Lena receives `seq` 1. 05 Nora subscribes and gets `channel_not_found`. 06 Lena disconnects; Omar posts 5 more (`seq` 2 to 6); Lena reconnects with `after_seq` 1 and receives `seq` 2 to 6 once each. 07 Lena reads history with `limit=2` twice (first `seq` 6 and 5 with `next_before` 5, then `seq` 4 and 3). 08 `GET /unread` gives 6 for that channel; `PUT .../read` with `seq` 6 gives 0. 09 Lena posts 30 messages one after another over REST to port 8101 without pausing: 20 are 201 and 10 are 429. 10 `GET /admin/metrics` as Priya shows `rate_limit_hits.messages` 10 higher than before step 9.

### 16.5 Cleanup proof

After `docker compose down -v --remove-orphans --rmi local` all three commands print nothing (same output in every shell):

```text
docker ps -a --filter "label=com.docker.compose.project=p03chat" -q
docker volume ls --filter "label=com.docker.compose.project=p03chat" -q
docker network ls --filter "label=com.docker.compose.project=p03chat" -q
```

Paste the three empty results (or a screenshot) into `docs/performance.md`.

## 17. Grading rubric

Score each criterion with 1, 3 or 5 (2 and 4 when the description of the next level is partly met). Points = weight x score / 5; total 100; pass at 60. If T-08 or T-09 shows a lost or duplicated message, "Realtime correctness" is capped at 2.

| Criterion | Weight | Level 1 | Level 3 | Level 5 |
|-----------|--------|---------|---------|---------|
| Realtime correctness | 25 | Live messages arrive while connected (T-07 passes) | T-01, T-03, T-04, T-08 pass: gapless sequence, idempotent posts, resume | Also T-09, T-26, T-27 pass, and after you end the backend's `LISTEN` session while messages are posted (`docker compose exec -T db psql -U chat_owner -d chat -c "select pg_terminate_backend(pid) from pg_stat_activity where query ILIKE 'listen%chat_events%'"`) `gap_fills_total` or the resume path restores every message with no client gap |
| Data and pagination | 15 | History works but needs an offset or scans the table | T-13 and T-14 pass; the index exists | `docs/explain-history.txt` shows the index scan, N-03 and N-04 numbers are met, unread uses no message scan |
| Security and identity | 20 | Token checked on REST only | T-11, T-29, T-05, T-06 pass: ticket auth, origin check, membership checks | T-10, T-28, T-30 pass, `docs/owasp.md` has evidence in every row, N-07 grep is empty, no token or ticket in any URL log |
| Resilience and protection | 15 | No limits | T-22, T-23, T-24 pass | T-33 and T-32 pass, the flood CPU samples are under 50 percent, metrics show the hits, shutdown is graceful (T-27) |
| Scale-out | 10 | One instance only | T-26 passes (two instances share messages) | N-02 cross-instance met; `docs/scaling-notes.md` answers all four headings of section 20 with numbers |
| Tests | 5 | Fewer than 17 of the 33 tests automated and passing | 17 to 32 pass | All 33 pass in one `pytest` run under 15 minutes |
| API and protocol docs | 5 | Informal notes | `docs/openapi.yaml` and `docs/live-protocol.md` exist | The OpenAPI file lints clean, the protocol document has the close-code table and real captured frames |
| Operations and docs | 5 | Runs on your machine | README with start, stop, smoke and ports; `.env.example` only | N-01 to N-04 numbers recorded, `docs/as-built.md` lists every deviation, cleanup proof is empty |

## 18. Stretch goals

Ranked from easiest to hardest. Each one has a check; none is required.

1. Typing indicators: a `typing` client frame and a `typing` server frame, at most one per 3 s per user per channel. Check: 20 keystrokes in 10 s produce at most 4 frames.
2. Emoji reactions: add and remove are idempotent (a unique key per user, message and emoji), pushed live. Check: adding the same reaction twice leaves one row.
3. Threads: replies keep their own sequence and unread count. Check: a reply does not change the parent channel's `last_seq`.
4. Edit history: an edited message keeps its earlier versions for moderators and broadcasts an `edited` frame. Check: moderators can list versions, members cannot.
5. Full-text search with PostgreSQL text search, limited to channels the caller belongs to. Check: it is at least 5 times faster than `ILIKE` on `renders` (record both timings).
6. Replace the `NOTIFY` bus with Redis or NATS in Compose. Check: T-26 and T-27 still pass; compare p95 latency and describe what happens when the broker restarts.
7. Web push through a provider sandbox with backoff and a dead-letter table. Check: a failed push is retried 3 times with growing delays and then parked.
8. Shard channels across instances with consistent hashing so one instance owns each channel. Check: a document describes failover and a test moves a channel.
9. An end-to-end encryption design note for direct messages (key exchange, what the server can no longer do, what happens when a device is lost).

## 19. Hints and references

**Common traps**
- Announcing a message before the commit: use `NOTIFY` inside the transaction (D-04); never push to sockets from the posting code path.
- Offset pagination: pages shift when new messages arrive; use `before=<seq>` (D-09).
- Holding a lock on the connection map while writing to sockets: one slow client then stalls everyone. Give every connection its own bounded outgoing queue and a writer task (D-05, 11.4).
- Forgetting heartbeats: half-open connections linger behind proxies.
- Proxies that buffer or time out idle sockets: the settings are in 8.6.
- Counting unread with `COUNT(*)` over messages: use the marker (D-06).
- Per-instance rate limits look correct with one instance; with two they allow twice as much (12.6).
- Logging bodies or tokens (N-07).
- Windows line endings in `.sh` files (8.2).
- PostgreSQL `NOTIFY` payloads over 8000 bytes fail; the events of 12.2 stay under 200.

**Code101 lessons to revisit** (all paths exist)
- Databases: [keys and relationships](../../../tutorials/databases/101-zero-to-hero/phase-2-shaping-data/06-keys-and-relationships.md), [transactions](../../../tutorials/databases/101-zero-to-hero/phase-3-designing/10-transactions.md), [indexes and EXPLAIN](../../../tutorials/databases/101-zero-to-hero/phase-3-designing/11-indexes-and-explain.md), [plain SQL migrations (201)](../../../tutorials/databases/201-hero-to-super-hero/phase-1-schema-design/03-plain-sql-migrations.md), [indexes and EXPLAIN (201)](../../../tutorials/databases/201-hero-to-super-hero/phase-2-querying/07-indexes-and-explain.md), [roles and RLS (201)](../../../tutorials/databases/201-hero-to-super-hero/phase-4-operations-and-security/11-roles-rls-backup-and-pooling.md), [isolation and locking (301)](../../../tutorials/databases/301-super-hero-to-legendary/phase-2-concurrency-and-integrity/04-transactions-isolation-and-locking.md).
- Docker: [environment and secrets](../../../tutorials/docker/101-zero-to-hero/phase-2-compose/05-environment-and-secrets.md), [networks and compose](../../../tutorials/docker/101-zero-to-hero/phase-2-compose/06-networks-and-compose.md), [healthchecks and cleanup](../../../tutorials/docker/101-zero-to-hero/phase-2-compose/07-healthchecks-and-cleanup.md), [two-service project](../../../tutorials/docker/101-zero-to-hero/phase-2-compose/08-two-service-project.md).
- Go: [errors](../../../tutorials/go/101-zero-to-hero/phase-3-real-programs/09-errors.md), [interfaces and packages](../../../tutorials/go/101-zero-to-hero/phase-3-real-programs/11-interfaces-and-packages.md), [net/http server (201)](../../../tutorials/go/201-hero-to-super-hero/phase-2-http-and-json/05-net-http-server.md), [pgx (201)](../../../tutorials/go/201-hero-to-super-hero/phase-3-data-and-security/08-postgres-with-pgx.md), [JWT middleware (201)](../../../tutorials/go/201-hero-to-super-hero/phase-3-data-and-security/09-auth-middleware-jwt.md), [config, slog, shutdown (201)](../../../tutorials/go/201-hero-to-super-hero/phase-2-http-and-json/07-config-slog-shutdown.md).
- C#: [first ASP.NET Core API (201)](../../../tutorials/csharp/201-hero-to-super-hero/phase-2-web-apis/05-first-aspnet-core-api.md), [DTOs, validation, ProblemDetails (201)](../../../tutorials/csharp/201-hero-to-super-hero/phase-2-web-apis/06-dtos-validation-result-problemdetails.md), [background services (301)](../../../tutorials/csharp/301-super-hero-to-legendary/phase-3-resilience-and-messaging/07-background-services-outbox-and-sagas.md).
- Python: [FastAPI service (201)](../../../tutorials/python/201-hero-to-super-hero/phase-3-apis-and-data/08-your-first-fastapi-service.md), [logging, configuration, secrets (201)](../../../tutorials/python/201-hero-to-super-hero/phase-2-concurrency-and-packaging/07-logging-configuration-and-secrets.md), [concurrency models (301)](../../../tutorials/python/301-super-hero-to-legendary/phase-2-performance-and-concurrency/04-concurrency-models.md).
- Web client: [DOM and events](../../../tutorials/web/101-zero-to-hero/phase-3-typescript-and-project/09-dom-and-events.md), [TypeScript in the browser](../../../tutorials/web/101-zero-to-hero/phase-3-typescript-and-project/11-typescript-in-the-browser.md), [web security basics (201)](../../../tutorials/web/201-hero-to-super-hero/phase-4-quality-and-ship/10-web-security-basics.md), [React OIDC login (201)](../../../tutorials/react/201-hero-to-super-hero/phase-2-http-and-auth/06-oidc-login-and-protected-routes.md), [Angular OIDC login (201)](../../../tutorials/angular/201-hero-to-super-hero/phase-2-http-and-auth/06-oidc-login-pkce-and-route-guards.md).

**References** (official; each page was opened and exists)
- RFC 6455 WebSocket protocol: https://www.rfc-editor.org/info/rfc6455; MDN WebSockets API: https://developer.mozilla.org/en-US/docs/Web/API/WebSockets_API
- OWASP WebSocket Security Cheat Sheet: https://cheatsheetseries.owasp.org/cheatsheets/WebSocket_Security_Cheat_Sheet.html
- Server-Sent Events (for decision D-01): https://html.spec.whatwg.org/multipage/server-sent-events.html
- nginx WebSocket proxying: https://nginx.org/en/docs/http/websocket.html
- PostgreSQL `NOTIFY`: https://www.postgresql.org/docs/current/sql-notify.html; `LISTEN`: https://www.postgresql.org/docs/current/sql-listen.html; `LIMIT` and `OFFSET` (why keyset): https://www.postgresql.org/docs/current/queries-limit.html; explicit locking: https://www.postgresql.org/docs/current/explicit-locking.html; `SELECT` with `FOR UPDATE SKIP LOCKED`: https://www.postgresql.org/docs/current/sql-select.html
- RFC 6585 (429): https://www.rfc-editor.org/info/rfc6585; RFC 9457 (problem details): https://www.rfc-editor.org/info/rfc9457; RFC 8259 (JSON): https://www.rfc-editor.org/info/rfc8259
- RFC 7636 PKCE: https://www.rfc-editor.org/info/rfc7636; RFC 9700 OAuth 2.0 Security BCP: https://www.rfc-editor.org/info/rfc9700
- OWASP API Security Top 10 (2023): https://api-security.owasp.org/editions/2023/en/0x11-t10/
- Keycloak: securing apps https://www.keycloak.org/securing-apps/overview; production configuration https://www.keycloak.org/server/configuration-production; server administration (clients) https://www.keycloak.org/docs/latest/server_admin/index.html#_oidc_clients
- Docker Engine install: https://docs.docker.com/engine/install/
- Stack pages: https://pkg.go.dev/github.com/coder/websocket, https://learn.microsoft.com/en-us/aspnet/core/fundamentals/websockets, https://fastapi.tiangolo.com/advanced/websockets/, https://www.npgsql.org/doc/wait.html, https://www.psycopg.org/psycopg3/docs/advanced/async.html, https://websockets.readthedocs.io/en/stable/, https://docs.pytest.org/en/stable/
- Go concurrency idioms (stack A): https://go.dev/doc/effective_go

## 20. Deliverables checklist

- [ ] Git repository `p03-chat` with `README.md`: purpose, prerequisites (section 6), start and stop commands (8.8), the smoke script (16.4), the ports table (6.4)
- [ ] `docs/openapi.yaml` (OpenAPI 3.1, the 28 operations of section 10) and `docs/live-protocol.md` (envelope, frame types, close codes, real examples)
- [ ] `db/migrations/0001_schema.sql`, `0002_seed_base.sql`, and `scripts/seed_messages.sql` (the generator; no data committed)
- [ ] `docker-compose.yml`, `backend/Dockerfile`, `.env.example`, `.dockerignore`, `proxy/nginx.conf`, `keycloak/realm-chat.json`
- [ ] `docs/diagrams/`: copies of the seven `.drawio` files of this capstone, updated if your build differs, plus the three sequence diagrams
- [ ] `docs/decisions.md`: your reasoning for D-01 to D-06, one paragraph each, with evidence
- [ ] `docs/as-built.md`: every deviation from this TDD with the reason, or `none`
- [ ] 33 automated tests (T-01 to T-33), one `pytest` run output saved in `docs/performance.md`, and the scripts of 16.2
- [ ] `docs/scaling-notes.md`, one page, with these four headings answered with numbers: (1) what breaks first at 10 instances (count `NOTIFY` deliveries and database reads per message, database connections at 20 per instance, presence writes per second); (2) which state is shared and which is per instance (name the table or the memory structure for every item in sections 11 and 12); (3) what changes at 100,000 users (name the component, the number that limits it and the replacement); (4) the limits of `LISTEN` and `NOTIFY` (payload size, delivery after commit, missed events while disconnected, and how D-05 covers them)
- [ ] `docs/owasp.md`: the table of 13.3 with evidence per row
- [ ] `docs/performance.md`: N-01 to N-04 numbers, `docs/explain-history.txt`, the flood CPU samples, the cleanup proof
- [ ] Demo recording or screenshots of the steps marked in 16.3

## 21. Glossary

| Term | Meaning |
|------|---------|
| ack | Server reply frame that confirms a client request |
| bus | The PostgreSQL `NOTIFY` and `LISTEN` channel `chat_events` that connects the instances |
| digest | One summary e-mail of unread mentions for a user who has been offline (here a row in `digest_record`) |
| do not disturb (DND) | User flag that suppresses live notifications and digests |
| fan-out | Delivering one event to many connections on one or more instances |
| gap rule | The per-connection check in 12.2 that drops duplicates and fills holes in `seq` |
| heartbeat | A client frame every 10 s that proves the client is alive and reports idleness |
| idempotent | Doing the same request twice has the effect of doing it once (`client_message_id`) |
| JWKS | JSON Web Key Set: the public keys Keycloak publishes to verify token signatures |
| keyset pagination | Paging by "items before this key" (`seq`) instead of by offset |
| mention | `@username` in a message body |
| OIDC | OpenID Connect, the sign-in protocol on top of OAuth 2.0 |
| p95 | 95th percentile: 95 percent of the samples are at or below this value |
| PKCE | Proof Key for Code Exchange (RFC 7636): protects the authorization code flow of public clients |
| presence | `online`, `away` or `offline` state of a user |
| problem details | The standard JSON error body of RFC 9457 |
| reaper | Periodic job that marks users offline after 30 s without a heartbeat |
| resume | Reconnecting and receiving the messages after the last `seq` the client has |
| sequence (`seq`) | Per-channel number 1, 2, 3, ... assigned by the server at posting |
| sliding-window log | Rate-limit method that stores the timestamps of recent accepted events |
| tombstone | A deleted message kept as a row with no body, so its `seq` stays |
| ticket | One-time 30-second credential for opening a WebSocket (D-02) |
| unread count | `last_seq - last_read_seq` of a member in a channel |









