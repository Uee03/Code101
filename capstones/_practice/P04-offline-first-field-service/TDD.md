# Practice capstone: Offline-First Field Service App

| Field | Value |
|-------|-------|
| Id | P04-offline-first-field-service |
| Level | 301 |
| Sprint length | 8 weeks, 112 hours in total (weekly hours are in section 10; the average is 14) |
| Prerequisites | [Flutter 101](../../../tutorials/flutter/101-zero-to-hero/phase-1-first-app/01-install-and-first-app.md) (all 12 lessons) and Flutter 201 lessons [05](../../../tutorials/flutter/201-hero-to-super-hero/phase-2-network-and-auth/05-errors-and-problem-details.md), [06](../../../tutorials/flutter/201-hero-to-super-hero/phase-2-network-and-auth/06-oidc-pkce-login.md), [07](../../../tutorials/flutter/201-hero-to-super-hero/phase-3-offline-and-quality/07-local-database.md), [08](../../../tutorials/flutter/201-hero-to-super-hero/phase-3-offline-and-quality/08-offline-cache-and-sync-queue.md); C# 101 (all) and C# 201 phases 2 to 4; Databases 101 (all); Docker 101 (all). The built capstone [mobile-flutter](../../mobile-flutter/README.md) is strongly recommended first (same packages, same login flow) |
| Stack (fixed) | Flutter 3.50.1 (Android only) + drift/SQLite3MultipleCiphers on the phone; ASP.NET Core 11 minimal APIs + EF Core 11 + PostgreSQL 17 on the server; Keycloak 26.8.2 for identity; Docker Compose for the server side |
| Last updated | 2026-12-08 |

No solution code ships with this capstone. This document is the whole specification: every table, endpoint, rule, number and file format is decided here. You write the code that satisfies it, and you write the tests that prove it.

## Decisions already made

| Decision | Choice | Why |
|----------|--------|-----|
| Stack | One fixed stack (above); the version pins are in section 6 | Every package pin below is the one the Code101 capstones `mobile-flutter` and `backend-dotnet` already use, so the lessons apply 1:1 |
| Platform | Android only (API 26 or newer, built with platform 36) | The course machine is Windows; iOS needs macOS. Background work and secure storage are specified for Android |
| Object store | None. Photos are stored by the API on a Docker volume (`photo_data`) | One image less to pin and secure; the learning goals (resumable upload, checksums, access control) are the same |
| Sync unit | Pull moves whole **job snapshots** (a job with its checklist, readings, notes and photo metadata). Push moves **operations** | Snapshots are simple to apply transactionally; operations carry intent and merge well |
| Change cursor | A global sequence number `change_seq`, assigned under a Postgres advisory lock (section 8.3) | Timestamps from several writers can commit out of order and skip rows; the lock makes commit order equal sequence order |
| Conflict detection | A field-key check against `job_event` rows written by a different actor after the operation's `base_version` (section 8.4) | Testable, no vector clocks, no device clocks |
| Photo transfer | Resumable chunked upload through the API: 262,144-byte chunks and an offset protocol (section 8.7) | No pre-signed URLs, no second service |
| Background sync | WorkManager: one periodic task every 15 minutes plus a one-off task each time an operation is queued; both need a connected network and a battery that is not low | These are the constraints Android supports; 15 minutes is its minimum period |
| Token lifetimes | Access token 300 s; Keycloak SSO session idle 43,200 s (12 h), maximum 86,400 s (24 h); refresh-token rotation on | A technician can work a whole shift offline and still refresh on reconnect |
| Local encryption | SQLite3MultipleCiphers (through the `sqlite3` build hook) with a random 32-byte key kept in Android Keystore-backed secure storage | Documented drift route; replaces the retired SQLCipher plugin |
| Certificate pinning | Not implemented. Written risk decision required in `docs/decisions.md` (section 9.5) | Pinning adds an operations burden (rotation) for little gain against the threat list here |
| Custom-scheme redirect | `com.code101.fieldservice:/oauth2redirect` (RFC 8252 private-use scheme); PKCE S256 protects the code against interception by a rival app | A claimed `https` link needs a public domain; it is stretch goal 9 |
| Revoked device | The API answers `403` with problem `device-revoked`; the app wipes after the user taps **Wipe now** | One defined behaviour; export before wipe is stretch goal 2 |
| Helper scripts | Python 3.12, standard library only, in `scripts/` | Python is already required by Code101; the scripts are the same on all three operating systems |
| Ports | API 8140, Keycloak 8180, Postgres 55435 (host side) | 8180 is the Code101 convention for Keycloak; 55435 is unique among the practice capstones |

## 1. The brief

**Client:** Tidewater Water Services, a fictional regional water utility with 40 field technicians. They inspect meters, replace valves and photograph installations in basements, pump stations and rural sites where there is often no mobile signal for hours. Today technicians use paper forms and type them in at the depot the next day. Photos arrive on USB sticks. Twice last year a technician's repair report was lost, and once two people edited the same job and one version silently disappeared.

**Your job:** build the technician's Android app and its backend. The app works fully without a connection: the job list, job details, checklists, readings and photos are on the phone. When a connection returns, the app syncs in the background without losing or duplicating anything. When the office changes a job that a technician also changed offline, the conflict is detected and resolved by the rules in section 8.4, never silently. Login uses OIDC authorization code flow with PKCE against Keycloak.

**At the end you can demo** (script in section 11.1): on an emulator with airplane mode on, a technician opens her jobs, completes a checklist, records a reading and takes photos; turns the network on and watches the sync queue drain; a dispatcher's conflicting change appears on the conflict screen and is resolved; the access token expires while offline and the app recovers without losing work; and the server side starts and stops with one command each.

## 2. Goals and non-goals

**Learning goals**
- Make the local database the app's source of truth, with the network as a synchroniser.
- Build a durable outbox of operations with idempotency, retries, exponential backoff and ordering rules.
- Pull changes with a server cursor and apply them transactionally.
- Detect and resolve conflicts with explicit, testable policies.
- Upload photos reliably: compress, store, queue, resume, verify.
- Schedule background sync with Android WorkManager under network and battery constraints.
- Implement OIDC authorization code flow with PKCE for a native app and protect tokens and data on the device.
- Prove behaviour under hostile networks (drops, lost responses, delays, duplicates).

**Non-goals** (do not build them)
- Maps, routing, GPS tracking. The site address is plain text.
- Push notifications. The app learns of changes only by pulling.
- A dispatcher web app. Dispatchers use `scripts/dispatcher.py` (section 11.3).
- iOS, tablets, store signing, release builds.
- Multi-tenant support: one organisation. One phone per technician at a time is the normal case (three registered devices at most).
- Creating or editing sites through the API. Sites are seed data.

## 3. Users and scenarios

| Persona | Keycloak realm role | Needs |
|---------|---------------------|-------|
| Marta, field technician | `technician` | Works her assigned jobs offline, records readings, takes photos, syncs when possible |
| Jonas, dispatcher | `dispatcher` | Creates, edits, reassigns and cancels jobs; sees job status, history and open conflicts |
| Ellen, quality auditor | `auditor` | Read-only access to all jobs, readings, notes and photos |
| Priya, platform admin | `admin` | Lists and revokes devices; manages users in Keycloak |

**User stories** (ids are used in the traceability matrix, section 12)
- **US-1** As Marta, I want my jobs on the phone before I leave the depot and refreshed whenever there is signal, so that I never wait for a download in a basement.
- **US-2** As Marta, I want to tick checklist items, record readings and write notes offline and see them saved instantly, so that I can trust the app without signal.
- **US-3** As Marta, I want to take up to 8 photos per job offline and later see an upload status per photo, so that I know the evidence reached the office.
- **US-4** As Marta, I want to see how many changes are waiting to sync and whether the last sync failed, so that I know when to move to a spot with signal.
- **US-5** As Marta, I want to be told when the office changed something I also changed, see both versions and choose, so that nobody's work is lost.
- **US-6** As Jonas, I want to reassign a job and have the old technician's app learn it on its next sync with her completed work preserved, so that dispatch mistakes can be fixed.
- **US-7** As Marta, I want to stay signed in for a full shift and be asked to sign in again, without losing data, when my session expires offline, so that work continues.
- **US-8** As Priya, I want to revoke a lost phone so that its data is wiped on next contact and its requests are refused, so that customer addresses do not leak.
- **US-9** As Jonas, I want to create, edit, reschedule and cancel jobs and read each job's history, so that I can run dispatch.
- **US-10** As Ellen, I want read-only access to every job, so that I can audit work without changing it.
- **US-11** As Priya, I want the API to refuse oversized, too-frequent and too-old-client requests, so that one broken phone cannot disturb dispatch.
- **US-12** As the builder, I want one command that starts the server side and one that removes it, so that I can work repeatedly from a clean state.

## 4. Requirements

Priorities use MoSCoW. Each requirement lists the acceptance tests (AT) that prove it; the Given/When/Then of every AT is in section 4.2. Test types: **S** = server integration test (xUnit), **A** = app test (`flutter test`), **X** = scripted check (section 11), **M** = manual step in the demo script (section 11.1).

### 4.1 Functional requirements

| Id | Requirement | Priority | AT |
|----|-------------|----------|----|
| R-01 | Sign in with OIDC authorization code flow with PKCE method S256 in the system browser (Chrome Custom Tab), never an embedded web view | Must | AT-01 |
| R-02 | Tokens are stored only in `flutter_secure_storage` (Android Keystore backed), never in preferences, the database, files or logs | Must | AT-02 |
| R-03 | The job list and job detail work fully offline from local data | Must | AT-03 |
| R-04 | Screens read only the local database through repositories; they never touch the network or the API client | Must | AT-04 |
| R-05 | Pull sync with a server cursor: the client sends the last cursor, the server returns job upserts and job removals (tombstones) after it; the client advances the cursor only in the same local transaction that applies the changes | Must | AT-05 |
| R-06 | Every offline edit writes the local change and its outbox operation in one local transaction | Must | AT-06 |
| R-07 | Each operation has a client-generated UUID (`op_id`) and the server applies it at most once; a replay returns `duplicate` with the same `new_version` | Must | AT-07 |
| R-08 | The outbox drains in order per job and concurrently across jobs; transient failures retry with exponential backoff and jitter; a permanent rejection parks the operation as `failed` with a reason | Must | AT-08 |
| R-09 | Optimistic concurrency: each operation carries the `base_version` of the job it was made on; the server never overwrites another actor's change silently | Must | AT-09 |
| R-10 | The conflict policy of section 8.4 (field groups, rules, state machine) is implemented exactly | Must | AT-10 |
| R-11 | The conflict screen shows both values and lets the user choose; the choice is sent as a `conflict.resolve` operation and recorded in the audit history | Should | AT-11 |
| R-12 | Photos taken offline are compressed (section 8.7), stored in app-private storage, referenced from a local photo row and queued | Must | AT-12 |
| R-13 | Photo upload is resumable and verified: partial transfers never count as done; the server checks size and SHA-256 | Must | AT-13 |
| R-14 | Photo validation: JPEG or PNG by content (not by name or declared type), at most 10,485,760 bytes, at most 8 photos per job | Must | AT-14 |
| R-15 | Background sync through WorkManager with network and battery constraints (section 8.8) | Must | AT-15 |
| R-16 | A sync screen shows the queue size, the age of the oldest item, the last success time, the last error and per-item status, and has a **Sync now** button | Must | AT-16 |
| R-17 | Expired access tokens are handled: the app works offline; on reconnect it refreshes once and continues; if refresh is rejected it asks for sign-in without discarding queued work | Must | AT-17 |
| R-18 | Refresh tokens rotate and are revoked on sign-out; a reused refresh token is rejected by Keycloak and handled as in R-17 | Should | AT-18 |
| R-19 | Role and object-level access on the server (matrix in section 9.1): a technician sees only jobs assigned to her; auditors read only; dispatchers manage jobs | Must | AT-19 |
| R-20 | Reassignment removes the job from the old technician's device on a later pull, after her unsynced work operations were accepted | Must | AT-20 |
| R-21 | Remote revoke and local wipe: a revoked device gets `403 device-revoked`; the app warns about unsynced items and wipes its database, photo files and tokens when the user confirms | Should | AT-21 |
| R-22 | The local database is encrypted at rest with a key held in secure storage | Should | AT-22 |
| R-23 | All server errors are RFC 9457 problem details; the app maps every `type` in the catalogue (section 8.2) to a specific message | Must | AT-23 |
| R-24 | Ordering and conflict detection never depend on the device clock | Must | AT-24 |
| R-25 | One command starts the server side (API, Postgres, Keycloak) and one command removes it with its volumes | Must | AT-25 |
| R-26 | Dispatcher job management: create, edit, reassign, cancel, list, read, with `If-Match` concurrency | Must | AT-26 |
| R-27 | Every accepted change appends exactly one `job_event` row; dispatchers and auditors can read it | Must | AT-27 |
| R-28 | Request limits and rate limits (section 8.2) | Must | AT-28 |
| R-29 | Minimum app build gate: requests from a build below the configured minimum get `426 upgrade-required` | Should | AT-29 |
| R-30 | Cursor expiry and full resync: a cursor older than the tombstone retention gets `410 cursor-expired` and the app rebuilds its job list from cursor 0 | Must | AT-30 |

### 4.2 Acceptance tests

Data used below comes from the demo seed (section 7.3): technicians Marta, Tom and Aisha with 20 jobs each, dispatcher Jonas. "Job M1" is Marta's seed job 04 and "Job T1" Tom's seed job 04. Where a test needs a job at a higher version (for example 4), it first brings the job there with accepted changes through the API.

| AT | Type | Given / When / Then | Min cases |
|----|------|----------------------|-----------|
| AT-01 | X, M | Given the realm of section 6.4, when `curl.exe -s -o NUL -w "%{http_code}" "http://localhost:8180/realms/fieldservice/protocol/openid-connect/auth?client_id=fieldservice-mobile&response_type=code&scope=openid&redirect_uri=com.code101.fieldservice:/oauth2redirect&code_challenge=abc&code_challenge_method=plain"` runs (macOS/Linux: `curl -s -o /dev/null -w "%{http_code}" "<same URL>"`) then the status is not `200` and the answer is not a login page (typical: a `302` with `error=invalid_request` in the `Location` header). When Marta signs in from the app (demo step 3) then the login page opens in Chrome, not inside the app, and the app receives the code without ever showing a username or password field | 0 (scripted and manual) |
| AT-02 | A, M | Given a signed-in debug build, when `adb shell run-as com.code101.fieldservice grep -r -l "eyJ" .` runs (a JWT starts with `eyJ`) and `adb logcat -d` is searched for `eyJ`, then both find nothing. Test: a `TokenStore` unit test with a fake secure storage asserts that `save` calls the storage once and writes nothing else | 1 |
| AT-03 | A, M | Given 50 synced jobs and airplane mode, when the app cold-starts, then the **Open** list shows all 50 jobs; the measured `FS_METRIC cold_start_ms` is below 2000 (method in section 11.2). Test: a widget test with an in-memory database holding 50 jobs and a network that throws on every call renders 50 job cards | 1 |
| AT-04 | A | Given the source tree, when a test reads every file under `lib/features/`, then no file imports `package:dio`, `data/api/`, or `package:flutter_appauth`; and a widget test of `JobListScreen` with a network layer that throws on every call renders from the database | 2 |
| AT-05 | S, A | Given 500 jobs changed after cursor 0 for Marta, when she pulls with `limit=200`, then pages return 200, 200 and 100 changes in ascending `seq` and the last has `has_more=false`. App test: a pull whose transaction fails midway leaves the stored cursor unchanged | 3 |
| AT-06 | A | Given an in-memory database, when `setChecklistItem(itemId, true)` runs, then the item is `done` and exactly one `outbox_op` of type `checklist.set` exists; when the same call is made with an injected failure after the first write, then neither exists. Migration test: a schema-1 database holding 3 `outbox_op` rows is upgraded by a test-only migration step that adds a column to `local_job`, and all 3 rows survive | 3 |
| AT-07 | S | Given the push body of op `7d3f…` applied once, when the same body is sent 5 times, then the first result is `applied` with `new_version=2` and the other four are `duplicate` with `new_version=2`; the job is at version 2 and has one `job_event` for that op. Replay test of N-03 (200 operations twice) leaves the state identical | 2 |
| AT-08 | A | Given a fake server that answers 500 three times then 200, when the sync engine runs with a fixed jitter factor of 1.0, then the operation is sent 4 times and the waits before attempts 2, 3, 4 are 5 s, 10 s, 20 s; given a `rejected` result with problem `validation-error`, then the operation becomes `failed`, is never sent again and its reason is stored; given 429 with `Retry-After: 30`, then the wait is 30 s | 3 |
| AT-09 | S | Given job M1 at version 4 whose `access_notes` Jonas changed at version 5, when Marta's `job.set_access_notes` with `base_version=4` arrives, then the result is `conflict` on field `access_notes`; when her `checklist.set` on item 2 with `base_version=4` arrives, then it is `applied` (no other actor touched `checklist:<item2>`) with `new_version=6` | 3 |
| AT-10 | S | Given Jonas reassigns M1 to Tom (version 5) while Marta offline ticked item 1 (base 4) and wrote a note (base 4), when Marta syncs, then both operations are `applied` (versions 6 and 7), the job events name Marta as actor, and a later `job.start` from Marta is `rejected` with problem `job-not-assigned`. Given Jonas cancelled a job Marta completed offline, then her `job.complete` result is `conflict` on field `status` with `server_value` `cancelled`. Given an `assigned` job, `job.complete` is `rejected` `invalid-transition`; given an `in_progress` job with a required item open, `job.complete` is `rejected` `checklist-incomplete`, and with every required item done it is `applied` and the status becomes `completed`; `job.start` on an `in_progress` job is `applied` with `noop: true`; `checklist.set` with an item id of another job is `rejected` `unknown-checklist-item` | 8 |
| AT-11 | S, A | Given an open conflict on `access_notes` (mine `"Gate code 4412"`, server `"Ask for caretaker"`, server_version 5), when `conflict.resolve` with `keep_mine` arrives, then `access_notes` is `"Gate code 4412"`, version is 6, the conflict is `resolved` with resolution `keep_mine` and the event detail holds both values; with `keep_server` the text stays and the conflict is `resolved`; for field `status` with `keep_mine` the result is `rejected` `choice-not-allowed`. App test: the conflict screen offers **Keep mine** only for `access_notes` | 3 |
| AT-12 | A | Given a generated 4032 x 3024 px test image of more than 4,000,000 bytes, when it is processed, then the stored JPEG is at most 1,200,000 bytes, its longest side at most 2048 px, it has no EXIF block, and the `local_photo` row has status `pending`, the byte size and the lower-case hex SHA-256 | 2 |
| AT-13 | S | Given a registered 600,000-byte photo, when chunks of 262,144 bytes are sent at offsets 0 and 262,144, the connection drops, `HEAD` returns `Upload-Offset: 524288`, and the last 75,712 bytes are sent at offset 524,288, then the photo is `uploaded`, exactly one file exists under `/data/photos`, and its SHA-256 equals the registered one; a wrong offset returns `409 offset-mismatch` with the current offset in `Upload-Offset` | 3 |
| AT-14 | S | Given a text file renamed `x.jpg`, when its bytes are uploaded for a photo registered as `image/jpeg`, then the answer is `415 unsupported-media-type` and the photo is `rejected` with reason `bad-content`; given `size_bytes=10485761`, then `photo.register` is `rejected` `photo-too-large`; given 8 non-rejected photos, then the 9th `photo.register` is `rejected` `photo-limit`; given a correct size but wrong SHA-256, then the final chunk returns `422 checksum-mismatch` and the photo is `rejected` with reason `bad-checksum` | 4 |
| AT-15 | A, M | Given the scheduler wrapper with a fake `Workmanager`, when the app starts and when an operation is queued, then a periodic task (15 minutes, `NetworkType.connected`, `requiresBatteryNotLow: true`) is registered once and a one-off task with the same constraints is registered per queued operation. Demo step 12 shows the real drain | 2 |
| AT-16 | A | Given 12 outbox rows (8 `pending`, 2 `failed`, 1 `conflict`, 1 `in_flight`), when the sync screen opens, then it shows `12 waiting`, the age of the oldest in `Xh Ym` or `Ym` form, the last success time, the last error type, and 12 item rows with their statuses | 1 |
| AT-17 | A, M | Given an access token that expired 2 hours ago and a valid refresh token, when a sync run starts, then exactly one refresh request is sent and the push proceeds; given a refresh answered `invalid_grant`, then tokens are deleted, the outbox is untouched, the router shows the login screen and, after a successful sign-in as the same `sub`, the queue drains. Demo steps 13 and 14 repeat it on the emulator | 3 |
| AT-18 | X | Given a refresh token used once through `curl.exe` (command in section 11.3), when it is presented a second time, then Keycloak answers `400` with `"error":"invalid_grant"` | 0 (scripted) |
| AT-19 | S | Given Marta's token, when she calls `GET /api/v1/jobs/{T1}` then `404 not-found`; `GET /api/v1/sync/pull?cursor=0&limit=200` contains no job assigned to Tom; Ellen's token on `POST /api/v1/jobs` gives `403 forbidden`; Marta's token on `POST /api/v1/jobs` gives `403`; no token gives `401 unauthenticated`; a token with wrong audience gives `401` | 6 |
| AT-20 | S | Given Marta has 2 unsynced operations (`checklist.set`, `reading.add`, both `base_version=4`) on M1 and Jonas reassigned M1 to Tom at version 5, when Marta pushes then both are `applied`; when she pulls with her old cursor then she receives a `job_remove` for M1 with `reason` `reassigned` and Tom receives the job as an upsert at version 7 | 2 |
| AT-21 | S, M | Given Priya revoked Marta's device, when that device calls `POST /api/v1/sync/push` then `403` with problem `device-revoked`; revocation sets `revoked_at` and `revoked_by`; a second `revoke` returns `200` with the same `revoked_at`. Demo step 16 shows the warning and the wipe | 2 |
| AT-22 | X | Given a signed-in app whose first sync run has finished (the run ends with a `PRAGMA wal_checkpoint(PASSIVE)`, so the main file holds data pages), and the app database copied with `adb exec-out run-as com.code101.fieldservice cat files/field_service.sqlite` (command in section 11.3), when Python's `sqlite3` module opens it and runs `select name from sqlite_master`, then it raises `sqlite3.DatabaseError: file is not a database` | 0 (scripted) |
| AT-23 | S, A | Given the problem catalogue of section 8.2, when each error is provoked on the server, then the body has `type`=`urn:fieldservice:problem:<slug>`, `title`, `status`, `detail`; app test: a table-driven test maps every slug to a distinct, non-empty message and an unknown slug to `Something unexpected happened. Try again later.` | 3 |
| AT-24 | S, A | Given an operation whose `client_created_at` is 3 hours in the future and another 3 hours in the past, when both are pushed in order, then results and versions are identical to the same operations with correct times; app test: the outbox orders by its integer `seq` only | 2 |
| AT-25 | M | Given a clean machine, when `docker compose up -d --build --wait` runs, then `curl.exe -s http://localhost:8140/health` returns `{"status":"ok"}` within 90 s of the command start; after the cleanup of section 6.6 no container, volume or network of the project remains | 0 (manual) |
| AT-26 | S | Given Jonas's token, when he creates a job, edits it with `If-Match: "1"`, reassigns and cancels it, then the status codes are `201`, `200`, `200`, `200` and versions 1, 2, 3, 4; `PATCH` without `If-Match` gives `428 precondition-required`; `PATCH` with `If-Match: "1"` after version 2 gives `412 version-conflict`; editing a cancelled job gives `409 job-closed`; a `PATCH` body with an unknown property gives `422 validation-error` and changes nothing | 5 (lifecycle, `428`, `412`, `409`, `422`) |
| AT-27 | S | Given any accepted change in AT-07, AT-09, AT-10, AT-26, when the job's events are read with `GET /api/v1/jobs/{id}/events`, then each version from 1 upward has exactly one event, in order, with actor id, role, event type, changed fields and server time; a no-op operation writes none | 2 |
| AT-28 | S | Given 51 operations in one push, then `413 batch-too-large`; a push body over 262,144 bytes, then `413 batch-too-large`; a chunk of 262,145 bytes, then `413 payload-too-large`; the 61st `pull` in one minute from one device, then `429 rate-limited` with `Retry-After` between 1 and 60 | 4 |
| AT-29 | S | Given `App__MinBuild=3`, when a request has `X-App-Build: 2` or no such header, then `426 upgrade-required`; with `X-App-Build: 3` it passes | 2 |
| AT-30 | S, A | Given `tombstone_floor=500` and a request with `cursor=100`, then `410 cursor-expired`; `cursor=0` returns every job assigned to the technician. App test: after a 410, the app pulls from 0 and deletes local jobs that were not returned and have no unsynced operations, keeps those that have | 3 |

The minimum cases of the automated ATs (types S and A, every row with a number above 0) add up to 75, so N-06 (at least 30 automated test cases) holds as soon as every AT is implemented with its minimum.

### 4.3 Non-functional requirements

| Id | Requirement | Measure (how, in section 11.2) | Pass |
|----|-------------|-------------------------------|------|
| N-01 | Cold start to job list from local data | Median of 5 `FS_METRIC cold_start_ms` values, 519 open jobs, emulator profile of section 11.2 | below 2000 ms |
| N-02 | Outbox durability | `scripts/kill_test.py` with 100 forced kills | 0 lost, 0 duplicated operations |
| N-03 | Server idempotency | xUnit replay test: 200 generated operations sent twice | state hash identical, second pass all `duplicate` |
| N-04 | Photo budget | Each stored photo at most 1,200,000 bytes; 8 photos upload through `chaos_proxy.py --bandwidth-kbps 2000` | total upload time below 60 s |
| N-05 | Battery and data friendliness | The periodic task period is 15 minutes; no photo upload while the active connection type is mobile unless the setting **Upload photos on mobile data** is on | AT-15 passes; manual check in demo step 11 |
| N-06 | Automated tests | `dotnet test` plus `flutter test` case counts | at least 30 cases, all green |
| N-07 | No secret in git | `git grep -n -i -e password -e secret` over tracked files returns only the values listed in section 11.2 | no other hit; no `.env` tracked; no client secret in the app (public client) |
| N-08 | Pull throughput | 500 changed jobs pulled through `chaos_proxy.py --bandwidth-kbps 1000` with gzip on | all arrive within 15 s |

## 5. Architecture

**Diagram 1: System context.** Open [diagrams/01-context.drawio](diagrams/01-context.drawio) (VS Code extension "Draw.io Integration", id `hediet.vscode-drawio`, or drag the file onto https://app.diagrams.net).

How to read it:
- Rounded dashed boxes are people (Marta, Jonas, Ellen, Priya) and outside systems (Keycloak, Android system services). The solid blue box is the system you build, **Field Service System**.
- Arrows are labelled with the interaction: Marta uses the app on her phone; Jonas, Ellen and Priya use `scripts/dispatcher.py` against the API; the system signs users in through Keycloak; the app uses the Android camera, WorkManager scheduler and Keystore.

**Diagram 2: Containers.** Open [diagrams/02-containers.drawio](diagrams/02-containers.drawio).

How to read it:
- Blue boxes are the two things you write: **Field Service App** (Flutter, on the phone) and **FieldService.Api** (ASP.NET Core, port 8140). Green cylinders are data stores: **PostgreSQL** and the **photo_data volume**. The grey box **Keycloak** is the identity provider. **Chrome Custom Tab** is the system browser used for login. **Dispatcher scripts** are `scripts/*.py` (yellow).
- Arrow labels give the protocol: HTTPS in production, HTTP over loopback in development (the phone reaches the host through `adb reverse`, section 6.2); `OIDC + PKCE` between the app, the browser and Keycloak; `JWKS` for the API fetching Keycloak's signing keys; `SQL` and `file I/O` for storage.

**Diagram 3: App components.** Open [diagrams/03-app-components.drawio](diagrams/03-app-components.drawio).

How to read it:
- Arrows point from caller to callee. **Screens** call **Repositories** and never touch the **Local database** or the **Outbox** (a table in the same database). The **Repositories** read and write the Local database; the **Sync engine** applies pulled changes through the Repositories and drains the Outbox directly. The **Sync engine** is the only caller of the **API client**; it is started by the **Sync button**, by the **Background scheduler** (WorkManager) and after sign-in. The **Auth module** owns tokens in **Secure storage**; the **Photo store** owns files in app-private storage.

**Responsibilities (names used in tests and logs)**

| Component | Does | Must not |
|-----------|------|----------|
| Screens | Render streams from repositories, call repository methods | Import the API client, `dio`, `flutter_appauth`, or SQL |
| Repositories | Local reads (as streams) and local writes that also enqueue operations in the same transaction | Call the network |
| Local database | Source of truth for everything the UI shows (section 7.2) | Store tokens; be read by Screens directly |
| Outbox | Durable table `outbox_op` of operations to deliver | Be cleared on sign-out except by a wipe |
| Sync engine | One run = refresh token if needed, push, pull, upload photos, record result (section 8.5) | Run two at once (lease in `sync_state`) |
| API client | Typed calls with headers `Authorization`, `X-Device-Id`, `X-App-Build`; maps responses to results and problems | Retry by itself (the Sync engine owns retry) |
| Background scheduler | Registers WorkManager tasks; its callback runs one sync run in a background isolate | Hold state outside the database |
| Auth module | Sign-in, refresh, sign-out, token expiry check | Log or persist tokens anywhere but Secure storage |
| Photo store | Capture, compress, write file, compute SHA-256, delete file | Keep original camera files |

**Flow 1: edit offline, then sync** (Mermaid sequence; the structure diagrams above are draw.io)

```mermaid
sequenceDiagram
    participant U as Marta
    participant A as App
    participant L as Local database
    participant S as FieldService.Api
    U->>A: tick checklist item
    A->>L: one transaction: update item, insert outbox_op
    Note over A,S: later, the network returns
    A->>S: POST /sync/push (op_id, base_version)
    S-->>A: applied, new_version
    A->>L: mark op done
    A->>S: GET /sync/pull?cursor=N
    S-->>A: job upserts, job removals, next_cursor
    A->>L: one transaction: apply changes, re-apply unsynced ops, save cursor
```

**Flow 2: sign-in and refresh**

```mermaid
sequenceDiagram
    participant A as App
    participant B as Chrome Custom Tab
    participant K as Keycloak
    participant S as FieldService.Api
    A->>A: create code_verifier and S256 code_challenge
    A->>B: open /auth?...&code_challenge_method=S256
    B->>K: user enters credentials
    K-->>B: redirect com.code101.fieldservice:/oauth2redirect?code=...
    B-->>A: code
    A->>K: POST /token (code, code_verifier)
    K-->>A: access token 300 s, refresh token
    A->>S: requests with Bearer access token
    A->>K: POST /token (refresh_token) when under 60 s remain
    K-->>A: new access token and new refresh token (rotation)
```

## 6. Setup

Everything here must work before week 1 starts. Follow it top to bottom. Windows commands are PowerShell; macOS and Linux commands are given when they differ.

### 6.1 What to install

| Tool | Version | Why | Install | Check (expected output) | Download |
|------|---------|-----|---------|-------------------------|----------|
| Git | any current release | version control | Windows: `winget install --id Git.Git -e --source winget`; macOS: `brew install git`; Debian/Ubuntu: `sudo apt install git` | `git --version` prints `git version 2.` and more | https://git-scm.com/downloads |
| Docker Desktop (Compose v2 included) | Engine 29.9.3, Compose 5.7.0 | runs Postgres, Keycloak and the API | Windows: `wsl --install -d Ubuntu-26.04`, `wsl --update`, then `winget install -e --id Docker.DockerDesktop`; macOS: `brew install --cask docker-desktop`; Linux: https://docs.docker.com/engine/install/ . Start Docker Desktop once | `docker version --format "{{.Server.Version}}"` prints `29.9.3`; `docker compose version` prints `Docker Compose version v5.7.0` | https://docs.docker.com/desktop/ |
| .NET SDK | 11.0.100 | builds and tests the API | Windows: `winget install Microsoft.DotNet.SDK.11 --version 11.0.100`; macOS: the `.pkg` installer from the download page; Linux: the scripted install https://learn.microsoft.com/dotnet/core/install/linux-scripted-manual with `--version 11.0.100` | `dotnet --version` prints `11.0.100` | https://dotnet.microsoft.com/en-us/download/dotnet/11.0 |
| Python | 3.12 or newer | `scripts/*.py` (dispatcher, kill test, chaos proxy) | see [docs/SETUP.md](../../../docs/SETUP.md) | `python --version` prints `Python 3.12` or newer (macOS/Linux: `python3 --version`) | https://www.python.org/downloads/ |
| Android Studio | current stable | Android SDK, emulator, `adb` | Windows: download the installer from the page below (or `winget install -e --id Google.AndroidStudio`); macOS: `brew install --cask android-studio`; Linux: tarball from the page | Android Studio opens its Welcome screen | https://developer.android.com/studio |
| Flutter SDK | 3.50.1 (Dart 3.14.0) | builds the app | Follow [Flutter 101 lesson 01](../../../tutorials/flutter/101-zero-to-hero/phase-1-first-app/01-install-and-first-app.md) using the 3.50.1 archive from https://docs.flutter.dev/install/archive | `flutter --version` prints `Flutter 3.50.1` and `Dart 3.14.0` | https://docs.flutter.dev/install/manual |
| VS Code (optional editor) | current | editing and draw.io viewing | Windows: `winget install Microsoft.VisualStudioCode`; macOS: `brew install --cask visual-studio-code` | window opens | https://code.visualstudio.com/ |

Install the VS Code extensions once (any terminal): `code --install-extension Dart-Code.dart-code`, `code --install-extension Dart-Code.flutter`, `code --install-extension ms-dotnettools.csharp`, `code --install-extension hediet.vscode-drawio`. Each prints `Extension '<id>' was successfully installed.`

### 6.2 One-time machine setup

1. Open Android Studio, then **More Actions > SDK Manager** (Welcome screen) or **Tools > SDK Manager** (project open).
2. Tab **SDK Platforms**: tick **Android API 36**. Tab **SDK Tools**: tick **Show Package Details** and tick **Android SDK Build-Tools 36 > 36.0.0**, **NDK (Side by side) > 28.2.13676358**, **Android SDK Command-line Tools (latest)**, **Android SDK Platform-Tools**, **Android Emulator**. Click **Apply**, then **OK**. These are the versions the Code101 `mobile-flutter` capstone builds with ([VERSION-NOTES](../../mobile-flutter/VERSION-NOTES.md)).
3. Put `adb` on your PATH, then open a new terminal.
   - Windows (PowerShell): `[Environment]::SetEnvironmentVariable('Path', "$([Environment]::GetEnvironmentVariable('Path','User'));$env:LOCALAPPDATA\Android\Sdk\platform-tools", 'User')`
   - macOS: `echo 'export PATH="$PATH:$HOME/Library/Android/sdk/platform-tools"' >> ~/.zshrc`
   - Linux: `echo 'export PATH="$PATH:$HOME/Android/Sdk/platform-tools"' >> ~/.bashrc`
4. Check: `adb version` prints `Android Debug Bridge version 1.0.41` and more.
5. Accept the licences: `flutter doctor --android-licenses`, answer `y` to each. Then `flutter doctor`: the lines **Flutter** and **Android toolchain - develop for Android devices** show a check mark. A warning about Chrome or Visual Studio does not matter (Android only). If it says it cannot find the Android SDK, run `flutter config --android-sdk <the path shown in the SDK Manager under "Android SDK Location">`.
6. Create the emulator: Android Studio **More Actions > Virtual Device Manager > Create Device**, choose **Pixel 8**, **Next**, pick the system image **API 36** (download it; choose the Google APIs image for your CPU: x86_64 on Intel/AMD, arm64 on Apple silicon), **Next**, name it `P04_Pixel8_API36`, click **Show Advanced Settings**, set **RAM** to 2048 MB and **CPU cores** to 4, **Finish**. Press the green play button. Check: `adb devices` lists `emulator-5554   device`.
7. The phone reaches your computer through `adb reverse`; run these two commands every time the emulator starts (they print the port number): `adb reverse tcp:8140 tcp:8140` and `adb reverse tcp:8180 tcp:8180`. After this, `http://localhost:8140` and `http://localhost:8180` inside the emulator are the API and Keycloak on your computer. Using `localhost` for both keeps the token issuer (`http://localhost:8180/realms/fieldservice`) identical on the phone and the server.

### 6.3 Repository, ports and environment

Create the repository (any parent folder works; the commands use `~/code101/p04`):

**Windows (PowerShell)**
```powershell
New-Item -ItemType Directory -Force "$HOME\code101\p04" | Out-Null
Set-Location "$HOME\code101\p04"
git init fieldservice
Set-Location fieldservice
New-Item -ItemType Directory -Force db, keycloak, scripts, src, tests, docs | Out-Null
```

**macOS and Linux (bash)**
```bash
mkdir -p ~/code101/p04 && cd ~/code101/p04
git init fieldservice && cd fieldservice
mkdir -p db keycloak scripts src tests docs
```

Final folder layout (files you create are listed in section 6.4 or in the weekly plan):

```text
fieldservice/
  .env.example  .gitignore  .dockerignore  Dockerfile  docker-compose.yml  global.json  README.md
  FieldService.slnx  .config/dotnet-tools.json   (both created by the commands of week 1 step 4)
  db/init-test-db.sql
  keycloak/realm-fieldservice.json
  scripts/dispatcher.py  kill_test.py  chaos_proxy.py
  src/FieldService.Api/   FieldService.Api.csproj  appsettings.json  Program.cs
                          Auth/  Data/  Sync/  Jobs/  Photos/  Devices/  Problems/  Seed/
  tests/FieldService.Api.Tests/   FieldService.Api.Tests.csproj  *.cs
  app/                    (the Flutter project, created in week 1)
    pubspec.yaml  config/dev.json burst.json chaos.json  android/...  lib/  test/  integration_test/
    lib/main.dart  lib/app/  lib/auth/  lib/data/db/  lib/data/api/  lib/sync/  lib/photos/  lib/features/{jobs,job_detail,sync_status,conflicts,settings}/
  docs/                   decisions.md  security.md  as-built.md  diagrams/
```

**Diagram 4: Development deployment.** Open [diagrams/04-deployment.drawio](diagrams/04-deployment.drawio).

How to read it:
- Two grey frames: **Your computer (host)** with the Android emulator, the optional chaos proxy and the dispatcher script; and the **Docker Compose project fieldservice** with the containers `api`, `keycloak`, `db` and the volumes `photo_data` and `pg_data`. Container boxes show the image and the published port (`host port to container port`). Arrows are labelled with the port; `adb reverse` arrows are the tunnels of 6.2 step 7. Dashed items exist only for the week-8 tests.

**Ports** (all bound to 127.0.0.1 on your computer)

| Port | Used by | Notes |
|------|---------|-------|
| 8140 | FieldService.Api | change with `API_PORT` in `.env` |
| 8180 | Keycloak (container port 8080) | change with `KEYCLOAK_PORT`; the realm issuer then changes too, so keep 8180 |
| 55435 | PostgreSQL (container port 5432) | change with `POSTGRES_PORT` |
| 8141 | `scripts/chaos_proxy.py` (week 8 only) | forwards to 8140 |
| 5554, 5555 | Android emulator and adb | managed by Android Studio |

Port conflict: Windows `Get-NetTCPConnection -LocalPort 8180 | Select-Object LocalPort, OwningProcess` then `Get-Process -Id <OwningProcess>`; macOS/Linux `lsof -i :8180`. The usual culprit is another Code101 capstone: stop it with `docker compose down` in its folder.

**Environment variables**

| Variable | Read by | Value in `.env.example` | Meaning |
|----------|---------|-------------------------|---------|
| `POSTGRES_DB` | db, api | `fieldservice` | database name |
| `POSTGRES_USER` | db, api | `fieldservice` | database owner and API login (decision: one account; the API runs migrations) |
| `POSTGRES_PASSWORD` | db, api | `fieldservice_local_only` | local practice password; never reuse |
| `POSTGRES_PORT` | compose | `55435` | host port of Postgres |
| `KEYCLOAK_ADMIN` | keycloak | `kcadmin` | Keycloak bootstrap admin user |
| `KEYCLOAK_ADMIN_PASSWORD` | keycloak, `dispatcher.py` | `kcadmin_local_only` | its password |
| `KEYCLOAK_PORT` | compose | `8180` | host port of Keycloak |
| `API_PORT` | compose | `8140` | host port of the API |
| `SEED_PROFILE` | api | `demo` | `none`, `demo` (60 jobs) or `perf` (demo plus 500 more jobs for Marta) |
| `MIN_APP_BUILD` | api | `1` | minimum accepted `X-App-Build` |
| `TEST_CONNECTION` | xUnit tests (set in your shell, not in `.env`) | see section 6.5 | connection string of the `fieldservice_test` database |

### 6.4 Configuration files (create each exactly as shown)

**`.gitignore`**
```text
.env
bin/
obj/
.dart_tool/
build/
app/android/local.properties
app/android/.gradle/
*.sqlite
*.log
```

**`.env.example`** (copy to `.env`: Windows `Copy-Item .env.example .env`; macOS/Linux `cp .env.example .env`; never commit `.env`)
```text
# Disposable local practice only. Never reuse these values for a real system.
POSTGRES_DB=fieldservice
POSTGRES_USER=fieldservice
POSTGRES_PASSWORD=fieldservice_local_only
POSTGRES_PORT=55435
KEYCLOAK_ADMIN=kcadmin
KEYCLOAK_ADMIN_PASSWORD=kcadmin_local_only
KEYCLOAK_PORT=8180
API_PORT=8140
SEED_PROFILE=demo
MIN_APP_BUILD=1
```
Change nothing for local work. Every value is a fake that only exists on your computer.

**`global.json`** (pins the SDK band so every machine builds the same)
```json
{
  "sdk": {
    "rollForward": "latestFeature",
    "version": "11.0.100"
  }
}
```

**`db/init-test-db.sql`** (Postgres runs it once, on first start of an empty volume, to create the database the xUnit tests use)
```sql
CREATE DATABASE fieldservice_test OWNER fieldservice;
```
Change nothing in this file unless you change `POSTGRES_USER` in `.env`; then replace `fieldservice` after `OWNER` with the same name (a Postgres script cannot read the variable).

**`docker-compose.yml`**
```yaml
name: fieldservice
services:
  db:
    image: postgres:17-alpine
    environment:
      POSTGRES_DB: ${POSTGRES_DB}
      POSTGRES_USER: ${POSTGRES_USER}
      POSTGRES_PASSWORD: ${POSTGRES_PASSWORD}
    ports:
      - "127.0.0.1:${POSTGRES_PORT:-55435}:5432"
    volumes:
      - pg_data:/var/lib/postgresql/data
      - ./db/init-test-db.sql:/docker-entrypoint-initdb.d/01-test-db.sql:ro
    healthcheck:
      test: ["CMD-SHELL", "pg_isready -h 127.0.0.1 -U $$POSTGRES_USER -d $$POSTGRES_DB"]
      interval: 3s
      timeout: 3s
      retries: 30
      start_period: 5s
    networks:
      - fieldservice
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
      - ./keycloak/realm-fieldservice.json:/opt/keycloak/data/import/realm-fieldservice.json:ro
    healthcheck:
      test: ["CMD", "bash", "-c", "exec 3<>/dev/tcp/127.0.0.1/9000 && printf 'GET /health/ready HTTP/1.1\\r\\nHost: localhost\\r\\nConnection: close\\r\\n\\r\\n' >&3 && grep -q UP <&3"]
      interval: 5s
      timeout: 5s
      retries: 60
      start_period: 30s
    networks:
      - fieldservice
  api:
    build:
      context: .
    environment:
      ConnectionStrings__Default: "Host=db;Port=5432;Database=${POSTGRES_DB};Username=${POSTGRES_USER};Password=${POSTGRES_PASSWORD};Timeout=5"
      Auth__Issuer: "http://localhost:${KEYCLOAK_PORT:-8180}/realms/fieldservice"
      Auth__MetadataAddress: "http://keycloak:8080/realms/fieldservice/.well-known/openid-configuration"
      Auth__Audience: "fieldservice-api"
      Auth__RequireHttpsMetadata: "false"
      Photos__Root: "/data/photos"
      Seed__Profile: "${SEED_PROFILE:-demo}"
      App__MinBuild: "${MIN_APP_BUILD:-1}"
    ports:
      - "127.0.0.1:${API_PORT:-8140}:8140"
    volumes:
      - photo_data:/data/photos
    depends_on:
      db:
        condition: service_healthy
      keycloak:
        condition: service_healthy
    healthcheck:
      test: ["CMD", "wget", "-q", "-O", "/dev/null", "http://127.0.0.1:8140/health"]
      interval: 5s
      timeout: 3s
      retries: 12
      start_period: 5s
    read_only: true
    tmpfs:
      - /tmp
    cap_drop:
      - ALL
    security_opt:
      - no-new-privileges:true
    networks:
      - fieldservice
networks:
  fieldservice:
    name: fieldservice-net
volumes:
  pg_data:
  photo_data:
```
Explanation, block by block:
- `name: fieldservice` fixes the Compose project name, so containers, volumes and the network can be found and removed by label (section 6.6).
- `db`: official Postgres 17 image; the three `POSTGRES_*` variables create the database and its owner on first start; the port is published on loopback only; `pg_data` keeps data between restarts; the init script creates `fieldservice_test`; the healthcheck lets other services wait with `condition: service_healthy`.
- `keycloak`: `start-dev` is the development mode (HTTP allowed, embedded H2 database inside the container, so users and sessions vanish when the container is removed; the realm is imported when the container is first created); `--import-realm` imports `realm-fieldservice.json` from `/opt/keycloak/data/import`; `KC_HOSTNAME` is the public issuer (`http://localhost:8180`); `KC_HOSTNAME_BACKCHANNEL_DYNAMIC` lets the API fetch keys through `http://keycloak:8080` while tokens still say `localhost:8180`; the healthcheck reads Keycloak's management port 9000.
- `api`: built from your `Dockerfile` (Compose names the image `fieldservice-api`, which is why the cleanup of 6.6 can remove it with `--rmi local`); `ConnectionStrings__Default` uses the service name `db` and the container port 5432 (not 55435); `Auth__*` are explained in section 9.3; `Photos__Root` is the mount point of `photo_data`; `read_only`, `tmpfs`, `cap_drop` and `no-new-privileges` harden the container (the volume stays writable).
- Change keys: none. Do not change container ports (5432, 8080, 8140).

**`Dockerfile`**
```dockerfile
# syntax=docker/dockerfile:1
FROM mcr.microsoft.com/dotnet/sdk:11.0.100-alpine3.24 AS build
WORKDIR /src
COPY global.json ./
COPY src/FieldService.Api/FieldService.Api.csproj src/FieldService.Api/
RUN dotnet restore src/FieldService.Api/FieldService.Api.csproj
COPY src/FieldService.Api/ src/FieldService.Api/
RUN dotnet publish src/FieldService.Api/FieldService.Api.csproj -c Release --no-restore -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:11.0.0-alpine3.24 AS runtime
WORKDIR /app
COPY --from=build /app/publish ./
RUN mkdir -p /data/photos && chown ${APP_UID}:${APP_UID} /data/photos
ENV ASPNETCORE_URLS=http://0.0.0.0:8140 \
    DOTNET_EnableDiagnostics=0
EXPOSE 8140
USER $APP_UID
ENTRYPOINT ["dotnet", "FieldService.Api.dll"]
```
The restore step is its own layer so NuGet only re-runs when the project file changes; the final image has no SDK; `chown` makes the mounted volume writable for the unprivileged user; `ASPNETCORE_URLS` makes Kestrel listen on port 8140 on all interfaces inside the container (it replaces the image's default port 8080).

**`.dockerignore`**
```text
**/bin/
**/obj/
.env
.git
app/
tests/
scripts/
docs/
db/
keycloak/
*.md
```

**`keycloak/realm-fieldservice.json`**
```json
{
  "realm": "fieldservice",
  "displayName": "Tidewater Field Service",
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
  "ssoSessionIdleTimeout": 43200,
  "ssoSessionMaxLifespan": 86400,
  "revokeRefreshToken": true,
  "refreshTokenMaxReuse": 0,
  "defaultSignatureAlgorithm": "RS256",
  "roles": {
    "realm": [
      { "name": "technician", "description": "Field technician" },
      { "name": "dispatcher", "description": "Creates and assigns jobs" },
      { "name": "auditor", "description": "Read-only access to all jobs" },
      { "name": "admin", "description": "Manages devices and users" }
    ]
  },
  "clientScopes": [
    {
      "name": "basic",
      "description": "Adds the sub claim",
      "protocol": "openid-connect",
      "attributes": { "include.in.token.scope": "false", "display.on.consent.screen": "false" },
      "protocolMappers": [
        {
          "name": "sub",
          "protocol": "openid-connect",
          "protocolMapper": "oidc-sub-mapper",
          "consentRequired": false,
          "config": { "access.token.claim": "true", "introspection.token.claim": "true" }
        }
      ]
    },
    {
      "name": "profile",
      "description": "Name and username claims",
      "protocol": "openid-connect",
      "attributes": { "include.in.token.scope": "true", "display.on.consent.screen": "true" },
      "protocolMappers": [
        {
          "name": "full name",
          "protocol": "openid-connect",
          "protocolMapper": "oidc-full-name-mapper",
          "consentRequired": false,
          "config": {
            "access.token.claim": "true",
            "id.token.claim": "true",
            "userinfo.token.claim": "true",
            "introspection.token.claim": "true"
          }
        },
        {
          "name": "username",
          "protocol": "openid-connect",
          "protocolMapper": "oidc-usermodel-attribute-mapper",
          "consentRequired": false,
          "config": {
            "user.attribute": "username",
            "claim.name": "preferred_username",
            "jsonType.label": "String",
            "access.token.claim": "true",
            "id.token.claim": "true",
            "userinfo.token.claim": "true",
            "introspection.token.claim": "true"
          }
        }
      ]
    },
    {
      "name": "roles",
      "description": "Realm roles in realm_access.roles",
      "protocol": "openid-connect",
      "attributes": { "include.in.token.scope": "false", "display.on.consent.screen": "false" },
      "protocolMappers": [
        {
          "name": "realm roles",
          "protocol": "openid-connect",
          "protocolMapper": "oidc-usermodel-realm-role-mapper",
          "consentRequired": false,
          "config": {
            "claim.name": "realm_access.roles",
            "jsonType.label": "String",
            "multivalued": "true",
            "access.token.claim": "true",
            "introspection.token.claim": "true"
          }
        }
      ]
    },
    {
      "name": "fieldservice-api-audience",
      "description": "Adds fieldservice-api to the aud claim of access tokens",
      "protocol": "openid-connect",
      "attributes": { "include.in.token.scope": "false", "display.on.consent.screen": "false" },
      "protocolMappers": [
        {
          "name": "fieldservice-api-audience",
          "protocol": "openid-connect",
          "protocolMapper": "oidc-audience-mapper",
          "consentRequired": false,
          "config": {
            "included.client.audience": "fieldservice-api",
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
      "clientId": "fieldservice-mobile",
      "name": "Field Service app (Android, public client)",
      "enabled": true,
      "protocol": "openid-connect",
      "publicClient": true,
      "standardFlowEnabled": true,
      "implicitFlowEnabled": false,
      "directAccessGrantsEnabled": false,
      "serviceAccountsEnabled": false,
      "fullScopeAllowed": true,
      "redirectUris": ["com.code101.fieldservice:/oauth2redirect"],
      "webOrigins": [],
      "attributes": {
        "pkce.code.challenge.method": "S256",
        "post.logout.redirect.uris": "com.code101.fieldservice:/logout"
      },
      "defaultClientScopes": ["basic", "profile", "roles", "fieldservice-api-audience"],
      "optionalClientScopes": []
    },
    {
      "clientId": "fieldservice-api",
      "name": "Field Service API (resource server)",
      "description": "Only the audience of access tokens. The API validates tokens; it never logs in with this client.",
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
      "clientId": "fieldservice-scripts",
      "name": "Helper scripts only (password grant)",
      "description": "Used only by scripts/dispatcher.py and the tests. Never use the password grant in an app.",
      "enabled": true,
      "protocol": "openid-connect",
      "publicClient": true,
      "standardFlowEnabled": false,
      "implicitFlowEnabled": false,
      "directAccessGrantsEnabled": true,
      "serviceAccountsEnabled": false,
      "fullScopeAllowed": true,
      "defaultClientScopes": ["basic", "profile", "roles", "fieldservice-api-audience"],
      "optionalClientScopes": []
    }
  ],
  "users": [
    {
      "id": "f04d0000-0000-4000-8000-000000000001",
      "username": "marta", "email": "marta@tidewater.test", "emailVerified": true, "firstName": "Marta", "lastName": "Kovacs", "enabled": true,
      "credentials": [{ "type": "password", "value": "marta-local-fake", "temporary": false }],
      "realmRoles": ["technician"]
    },
    {
      "id": "f04d0000-0000-4000-8000-000000000002",
      "username": "tom", "email": "tom@tidewater.test", "emailVerified": true, "firstName": "Tom", "lastName": "Berg", "enabled": true,
      "credentials": [{ "type": "password", "value": "tom-local-fake", "temporary": false }],
      "realmRoles": ["technician"]
    },
    {
      "id": "f04d0000-0000-4000-8000-000000000003",
      "username": "aisha", "email": "aisha@tidewater.test", "emailVerified": true, "firstName": "Aisha", "lastName": "Khan", "enabled": true,
      "credentials": [{ "type": "password", "value": "aisha-local-fake", "temporary": false }],
      "realmRoles": ["technician"]
    },
    {
      "id": "f04d0000-0000-4000-8000-000000000004",
      "username": "jonas", "email": "jonas@tidewater.test", "emailVerified": true, "firstName": "Jonas", "lastName": "Lind", "enabled": true,
      "credentials": [{ "type": "password", "value": "jonas-local-fake", "temporary": false }],
      "realmRoles": ["dispatcher"]
    },
    {
      "id": "f04d0000-0000-4000-8000-000000000005",
      "username": "ellen", "email": "ellen@tidewater.test", "emailVerified": true, "firstName": "Ellen", "lastName": "Ray", "enabled": true,
      "credentials": [{ "type": "password", "value": "ellen-local-fake", "temporary": false }],
      "realmRoles": ["auditor"]
    },
    {
      "id": "f04d0000-0000-4000-8000-000000000006",
      "username": "priya", "email": "priya@tidewater.test", "emailVerified": true, "firstName": "Priya", "lastName": "Nair", "enabled": true,
      "credentials": [{ "type": "password", "value": "priya-local-fake", "temporary": false }],
      "realmRoles": ["admin"]
    }
  ]
}
```
Key by key:
- `realm`, `displayName`, `enabled`: the realm name is part of every URL (`/realms/fieldservice`); do not rename it.
- `sslRequired: external`: plain HTTP is accepted from loopback and private addresses (development); for production this must be `all`.
- Brute-force block: five wrong passwords lock a user for 60 s, growing to 900 s.
- `accessTokenLifespan: 300` (access token 5 minutes), `accessCodeLifespan: 60` (the authorization code is valid 60 s), `ssoSessionIdleTimeout: 43200` and `ssoSessionMaxLifespan: 86400` (the refresh token stays usable while the user is seen at least every 12 hours and for at most 24 hours).
- `revokeRefreshToken: true` with `refreshTokenMaxReuse: 0` turns on refresh-token rotation: every refresh returns a new refresh token and the old one is dead at once.
- `roles`: the four realm roles used by the API.
- Client scopes: `basic` adds `sub`; `profile` adds `preferred_username` and the full name; `roles` writes the roles to `realm_access.roles`; `fieldservice-api-audience` adds `fieldservice-api` to `aud`.
- Client `fieldservice-mobile`: public (no secret), only the authorization code flow, PKCE method S256 enforced, exactly one redirect URI and one post-logout URI. Client `fieldservice-api` exists only so `aud` can name it. Client `fieldservice-scripts` allows the password grant for scripts and tests only.
- Users: fixed ids, because the `technician.id` seed rows equal the Keycloak `sub`. Passwords are fakes. Change nothing.

**`src/FieldService.Api/FieldService.Api.csproj`**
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
    <PackageReference Include="Microsoft.EntityFrameworkCore" Version="11.0.0" />
    <PackageReference Include="Npgsql.EntityFrameworkCore.PostgreSQL" Version="11.0.0" />
    <PackageReference Include="Microsoft.EntityFrameworkCore.Design" Version="11.0.0">
      <PrivateAssets>all</PrivateAssets>
    </PackageReference>
  </ItemGroup>

</Project>
```

**`src/FieldService.Api/appsettings.json`**
```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning",
      "Microsoft.EntityFrameworkCore.Database.Command": "Warning"
    }
  },
  "AllowedHosts": "localhost;127.0.0.1",
  "Kestrel": { "Limits": { "MaxRequestBodySize": 262144 } },
  "Auth": {
    "Issuer": "http://localhost:8180/realms/fieldservice",
    "MetadataAddress": "http://localhost:8180/realms/fieldservice/.well-known/openid-configuration",
    "Audience": "fieldservice-api",
    "RequireHttpsMetadata": false
  },
  "Photos": { "Root": "/data/photos" },
  "Seed": { "Profile": "none" },
  "App": { "MinBuild": 1 }
}
```
Keys: `AllowedHosts` refuses requests whose `Host` header is not `localhost` or `127.0.0.1` (ports are ignored); `Kestrel.Limits.MaxRequestBodySize` is the 262,144-byte cap for every request body (push body and photo chunks, section 8.2); `Auth.*` are the defaults for running outside Docker (compose overrides them); `Seed.Profile` `none` means no seeding unless the environment says otherwise; `App.MinBuild` is the minimum `X-App-Build`.

**`tests/FieldService.Api.Tests/FieldService.Api.Tests.csproj`** (create the file by hand so the pins are exact; same pattern as [C# 201 lesson 11](../../../tutorials/csharp/201-hero-to-super-hero/phase-4-security-and-quality/11-testing-and-notes-api.md))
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
    <ProjectReference Include="..\..\src\FieldService.Api\FieldService.Api.csproj" />
  </ItemGroup>

  <ItemGroup>
    <Using Include="Xunit" />
  </ItemGroup>

</Project>
```
Why the Web SDK and `StaticWebAssetsEnabled=false`: `Mvc.Testing` needs the Web SDK, and without the flag SDK 11.0.100 fails with "scoped css bundles do not have matching endpoints" (explained in the C# 201 lesson 11). Your `Program.cs` must end with `public partial class Program { }` so the test project can start the app.

**How the server tests run** (fixed here so the tests need neither Keycloak nor a shared state):
- Test host: `WebApplicationFactory<Program>` with configuration overrides `ConnectionStrings:Default` = the environment variable `TEST_CONNECTION` (6.5 step 6), `Photos:Root` = a new temporary folder per test class, `Seed:Profile` = `demo` (`perf` for the AT-05 and AT-30 classes), and `App:MinBuild` = `1` unless the test sets another value.
- Database lifecycle: at the start of each test class delete the database (`Database.EnsureDeletedAsync()`), then let the app migrate and seed. All test classes belong to one xUnit collection, so they run one after another against `fieldservice_test`.
- Tokens: the factory replaces only the signing-key source of the JWT bearer options with a key pair generated in the test process (RS256); issuer, audience, lifetime and role checks stay the production ones. A helper `TestTokens.Create(sub, roles, audience, expires)` signs tokens; the seed users' ids (7.3, 6.4) are the `sub` values. The wrong-audience and expired-token cases of AT-19 use the same helper.

**`app/pubspec.yaml`** (created by `flutter create` in week 1, then replaced with this content)
```yaml
name: fieldservice
description: Tidewater field service app (Code101 practice capstone P04).
publish_to: none
version: 1.0.0+1
environment:
  sdk: '>=3.14.0 <4.0.0'
dependencies:
  flutter:
    sdk: flutter
  material_ui: 1.11.1
  flutter_riverpod: 3.5.0
  go_router: 18.1.4
  dio: 5.11.1
  flutter_appauth: 13.0.0
  flutter_secure_storage: 11.2.0
  drift: 2.35.4
  drift_flutter: 0.3.1
  sqlite3: 3.9.3
  connectivity_plus: 7.3.2
  workmanager: 0.10.10
  uuid: 4.6.0
  intl: 0.20.3
  path: 1.9.1
  path_provider: 2.1.6
  image: 4.13.1
  image_picker: 1.2.4
  crypto: 3.0.8
dev_dependencies:
  flutter_test:
    sdk: flutter
  flutter_lints: 6.0.0
  build_runner: 2.17.1
  drift_dev: 2.35.3
  mocktail: 1.0.5
hooks:
  user_defines:
    sqlite3:
      source: sqlite3mc
flutter:
  uses-material-design: false
```
Block by block: `name: fieldservice` is the Dart package (imports look like `package:fieldservice/...`) and, with `--org com.code101`, the Android application id `com.code101.fieldservice`; `publish_to: none` blocks accidental publishing; `sdk` is the Dart range of Flutter 3.50.1; `material_ui` is Flutter 3.50's extracted Material library (`import 'package:material_ui/material_ui.dart';`); Riverpod = state and dependency injection, go_router = navigation, dio = HTTP, flutter_appauth = OIDC with PKCE, flutter_secure_storage = Keystore-backed secrets, drift + drift_flutter + sqlite3 = local database, connectivity_plus = connection type, workmanager = background tasks, uuid = ids, intl = date formatting, path and path_provider = file locations, image = compression, image_picker = camera, crypto = SHA-256, mocktail = test doubles. The `hooks` block makes the `sqlite3` package bundle SQLite3MultipleCiphers (encryption support; source: https://drift.simonbinder.eu/platforms/encryption/). `uses-material-design: false` because the UI uses text and colour only (no icon font, no assets).

**`app/config/dev.json`** (build-time constants, passed with `--dart-define-from-file=config/dev.json`; all values are public, none is a secret)
```json
{
  "API_BASE_URL": "http://localhost:8140",
  "OIDC_ISSUER": "http://localhost:8180/realms/fieldservice",
  "OIDC_CLIENT_ID": "fieldservice-mobile",
  "OIDC_REDIRECT_URI": "com.code101.fieldservice:/oauth2redirect",
  "OIDC_LOGOUT_URI": "com.code101.fieldservice:/logout",
  "APP_BUILD": "1",
  "DEBUG_DRIVER": "none"
}
```
`API_BASE_URL` is an origin (no trailing slash; paths in section 8 start with `/api/v1`); `OIDC_*` must equal the realm exactly; `APP_BUILD` is sent as `X-App-Build`; `DEBUG_DRIVER` is `none`, `burst` (kill test) or `chaos` (chaos test) and is honoured only in debug builds (sections 11.3, 11.4). Read each one in Dart with `String.fromEnvironment('<NAME>')`, for example `String.fromEnvironment('API_BASE_URL')`.

**Android files** (the folder `app/android` is generated by `flutter create`; change only the files below and leave every other generated Gradle file, including the wrapper and AGP/Kotlin versions, unchanged)

`app/android/app/build.gradle.kts`: in the generated file make exactly these changes.
1. In `android { ... }`, in `compileOptions { ... }`, add the line `isCoreLibraryDesugaringEnabled = true` after the two `Compatibility` lines (the `mobile-flutter` capstone, which uses the same plugin set, enables it).
2. In `defaultConfig { ... }`, set `minSdk = 26` (replace the generated `minSdk = flutter.minSdkVersion`) and add this line as the last line of the block: `manifestPlaceholders += mapOf("appAuthRedirectScheme" to "com.code101.fieldservice")`. Leave `applicationId = "com.code101.fieldservice"` as generated.
3. Add this block at the end of the file, after the `flutter { ... }` block (or, if the file has no `dependencies` block, anywhere at top level):
```kotlin
dependencies {
    coreLibraryDesugaring("com.android.tools:desugar_jdk_libs:2.1.5")
}
```

`app/android/app/src/main/AndroidManifest.xml`: replace the whole file with
```xml
<manifest xmlns:android="http://schemas.android.com/apk/res/android">
    <uses-permission android:name="android.permission.INTERNET" />
    <application android:label="Field Service" android:name="${applicationName}" android:allowBackup="false" android:usesCleartextTraffic="false">
        <activity android:name=".MainActivity" android:exported="true" android:launchMode="singleTop" android:theme="@style/LaunchTheme" android:configChanges="orientation|keyboardHidden|keyboard|screenSize|smallestScreenSize|locale|layoutDirection|fontScale|screenLayout|density|uiMode" android:hardwareAccelerated="true" android:windowSoftInputMode="adjustResize">
            <meta-data android:name="io.flutter.embedding.android.NormalTheme" android:resource="@style/NormalTheme" />
            <intent-filter>
                <action android:name="android.intent.action.MAIN" />
                <category android:name="android.intent.category.LAUNCHER" />
            </intent-filter>
        </activity>
        <meta-data android:name="flutterEmbedding" android:value="2" />
    </application>
</manifest>
```
`INTERNET` lets the app call the API and Keycloak; `allowBackup="false"` stops Android backup from copying the encrypted database without its Keystore key; `usesCleartextTraffic="false"` forbids HTTP in release builds. The redirect scheme is added by the `appAuthRedirectScheme` placeholder, not here. The camera is used through `image_picker`, which opens the system camera app, so no `CAMERA` permission is declared.

`app/android/app/src/debug/AndroidManifest.xml`: replace the whole file with
```xml
<manifest xmlns:android="http://schemas.android.com/apk/res/android">
    <application android:networkSecurityConfig="@xml/network_security_config" />
</manifest>
```
`app/android/app/src/debug/res/xml/network_security_config.xml`: create the folder `res/xml` if it is missing, then create
```xml
<?xml version="1.0" encoding="utf-8"?>
<network-security-config>
    <base-config cleartextTrafficPermitted="false" />
    <domain-config cleartextTrafficPermitted="true">
        <domain includeSubdomains="false">localhost</domain>
        <domain includeSubdomains="false">127.0.0.1</domain>
    </domain-config>
</network-security-config>
```
Only debug builds may use HTTP, and only to `localhost` and `127.0.0.1`. This is the one documented cleartext exception of section 9.

### 6.5 Smoke test of the environment

Run in the repository root after week 1 step 3 (infrastructure only: steps 1 to 4 and 6 below) and again after week 1 step 7 (whole stack: step 5). On Windows PowerShell use `curl.exe` (plain `curl` is a different command).

1. `Copy-Item .env.example .env` (macOS/Linux: `cp .env.example .env`).
2. `docker compose up -d --wait db keycloak` (typical last lines: `Container fieldservice-db-1  Healthy` and `Container fieldservice-keycloak-1  Healthy`; Keycloak needs up to 60 s).
3. `curl.exe -s http://localhost:8180/realms/fieldservice/.well-known/openid-configuration` prints JSON containing `"issuer":"http://localhost:8180/realms/fieldservice"`.
4. `docker compose exec db psql -U fieldservice -d fieldservice_test -c "select 1 as ok"` prints a table with `ok` and `1`.
5. After week 1 step 7 only (the API is built then): `curl.exe -s http://localhost:8140/health` prints `{"status":"ok"}`.
6. Set the test connection string for this terminal. Windows: `$env:TEST_CONNECTION = "Host=localhost;Port=55435;Database=fieldservice_test;Username=fieldservice;Password=fieldservice_local_only"`; macOS/Linux: `export TEST_CONNECTION="Host=localhost;Port=55435;Database=fieldservice_test;Username=fieldservice;Password=fieldservice_local_only"`.

Typical failures: `port is already allocated` (see the port conflict commands above); `no configuration file provided` (you are not in the repository root); Keycloak stays `starting` (wait 60 s, then `docker compose logs keycloak`).

### 6.6 Cleanup (Docker is temporary)

Run in the repository root when you stop working or want a clean start:
```text
docker compose down -v --remove-orphans --rmi local
```
This stops and removes the containers, the network `fieldservice-net`, the volumes `pg_data` and `photo_data` (all data is lost; the seed recreates it) and the locally built image `fieldservice-api`. The downloaded Postgres and Keycloak images stay in the Docker cache for the next start; remove them with `docker image rm postgres:17-alpine quay.io/keycloak/keycloak:26.8.2` when you are done with every Code101 capstone. Proof that nothing is left (each command prints only its header line):
```text
docker ps -a --filter "label=com.docker.compose.project=fieldservice"
docker volume ls --filter "label=com.docker.compose.project=fieldservice"
docker network ls --filter "name=fieldservice"
docker image ls fieldservice-api
```

## 7. Data model

### 7.1 Server database (PostgreSQL 17)

**Diagram 5: Server data model.** Open [diagrams/05-server-data-model.drawio](diagrams/05-server-data-model.drawio).

How to read it:
- Each box is a table named exactly as below, with its primary key (PK) and foreign keys (FK). Lines are relationships; the label names the relation and the ends show cardinality (one or many). `job` is the centre: everything a technician produces hangs off it. `sync_meta` stands alone.

Conventions for all tables: names in `snake_case`; `id` columns are `uuid`; timestamps are `timestamptz` (UTC); EF Core entity names are the PascalCase of the table name; `now()` defaults are set by the database. "RESTRICT" means a delete that would orphan rows fails; "CASCADE" means children go with the parent (no API deletes jobs; CASCADE only keeps test cleanup simple). Create the schema with EF Core migrations (`dotnet ef migrations add InitialCreate`); the API applies them at startup (`Database.MigrateAsync()`), then runs the seeder (section 7.3). One sequence exists outside the tables: `change_seq_seq` (bigint, `START 1`, `INCREMENT 1`, `NO CYCLE`).

**`technician`**: people who can be assigned jobs.

| Column | Type | Null | Default | Rule |
|--------|------|------|---------|------|
| id | uuid | no | none | PK; equals the Keycloak `sub` |
| display_name | varchar(80) | no | none | |
| active | boolean | no | `true` | inactive technicians cannot be assigned jobs |
| created_at | timestamptz | no | `now()` | |

**`site`**: places visited (seed data only).

| Column | Type | Null | Default | Rule |
|--------|------|------|---------|------|
| id | uuid | no | none | PK |
| name | varchar(120) | no | none | UNIQUE |
| address_line | varchar(200) | no | none | |
| city | varchar(80) | no | none | |

**`job`**: the aggregate root.

| Column | Type | Null | Default | Rule |
|--------|------|------|---------|------|
| id | uuid | no | none | PK |
| site_id | uuid | no | none | FK `site(id)` ON DELETE RESTRICT |
| job_type | varchar(20) | no | none | CHECK in (`meter_inspection`, `valve_replacement`) |
| title | varchar(120) | no | none | length 1 to 120 |
| description | varchar(1000) | no | `''` | |
| access_notes | varchar(300) | no | `''` | shared field (section 8.4) |
| status | varchar(12) | no | `'assigned'` | CHECK in (`assigned`, `in_progress`, `completed`, `cancelled`) |
| assigned_to | uuid | no | none | FK `technician(id)` ON DELETE RESTRICT |
| scheduled_start | timestamptz | no | none | |
| duration_minutes | integer | no | none | CHECK between 15 and 480 |
| version | integer | no | `1` | CHECK >= 1; +1 on every accepted change |
| change_seq | bigint | no | none | value of `change_seq_seq` at the last change (section 8.3) |
| completed_at | timestamptz | yes | null | CHECK `(status = 'completed') = (completed_at IS NOT NULL)` |
| cancel_reason | varchar(200) | yes | null | CHECK `(status = 'cancelled') = (cancel_reason IS NOT NULL)` |
| created_at | timestamptz | no | `now()` | |
| updated_at | timestamptz | no | `now()` | set to `now()` on every change |

**`checklist_item`**: created by the server when the job is created, from the template of the job type (section 7.3).

| Column | Type | Null | Default | Rule |
|--------|------|------|---------|------|
| id | uuid | no | none | PK |
| job_id | uuid | no | none | FK `job(id)` ON DELETE CASCADE |
| position | smallint | no | none | CHECK between 1 and 20; UNIQUE (`job_id`, `position`) |
| label | varchar(120) | no | none | |
| required | boolean | no | none | |
| done | boolean | no | `false` | |
| done_at | timestamptz | yes | null | server time of the tick; CHECK `done = (done_at IS NOT NULL)` |
| done_by | uuid | yes | null | FK `technician(id)` ON DELETE RESTRICT; not null exactly when `done` |

**`reading`**: created on the device (the client chooses `id`).

| Column | Type | Null | Default | Rule |
|--------|------|------|---------|------|
| id | uuid | no | none | PK (UUID created on the device) |
| job_id | uuid | no | none | FK `job(id)` ON DELETE CASCADE |
| kind | varchar(20) | no | none | CHECK in (`meter_volume`, `pressure`, `flow`) |
| value | numeric(12,3) | no | none | CHECK >= 0 |
| unit | varchar(8) | no | none | derived from `kind`: `m3`, `kPa`, `L/min` |
| taken_at | timestamptz | no | none | device clock, informational only |
| created_by | uuid | no | none | FK `technician(id)` ON DELETE RESTRICT |
| created_at | timestamptz | no | `now()` | server time |

**`job_note`**: created on the device.

| Column | Type | Null | Default | Rule |
|--------|------|------|---------|------|
| id | uuid | no | none | PK (UUID created on the device) |
| job_id | uuid | no | none | FK `job(id)` ON DELETE CASCADE |
| body | varchar(1000) | no | none | length 1 to 1000 after trimming |
| created_by | uuid | no | none | FK `technician(id)` ON DELETE RESTRICT |
| created_at | timestamptz | no | `now()` | server time |

**`photo`**: metadata; the bytes are a file.

| Column | Type | Null | Default | Rule |
|--------|------|------|---------|------|
| id | uuid | no | none | PK (UUID created on the device) |
| job_id | uuid | no | none | FK `job(id)` ON DELETE CASCADE |
| status | varchar(10) | no | `'registered'` | CHECK in (`registered`, `uploading`, `uploaded`, `rejected`) |
| size_bytes | integer | no | none | CHECK between 1 and 10485760 |
| received_bytes | integer | no | `0` | CHECK between 0 and `size_bytes` |
| sha256 | char(64) | no | none | CHECK matches `^[0-9a-f]{64}$` |
| content_type | varchar(15) | no | none | CHECK in (`image/jpeg`, `image/png`) |
| width | integer | no | none | CHECK between 1 and 16384 |
| height | integer | no | none | CHECK between 1 and 16384 |
| taken_at | timestamptz | no | none | device clock, informational |
| reject_reason | varchar(40) | yes | null | `bad-content` or `bad-checksum`; not null exactly when `rejected` |
| created_by | uuid | no | none | FK `technician(id)` ON DELETE RESTRICT |
| created_at | timestamptz | no | `now()` | |
| uploaded_at | timestamptz | yes | null | set when `uploaded` |

**`job_event`**: append-only history (audit).

| Column | Type | Null | Default | Rule |
|--------|------|------|---------|------|
| id | bigint | no | identity | PK |
| job_id | uuid | no | none | FK `job(id)` ON DELETE CASCADE |
| version | integer | no | none | the job version this event produced; UNIQUE (`job_id`, `version`) |
| actor_id | uuid | no | none | Keycloak `sub` of the user who caused it (not an FK: dispatchers are not technicians) |
| actor_role | varchar(12) | no | none | `technician` or `dispatcher` |
| event_type | varchar(24) | no | none | CHECK in the list in section 8.4 |
| changed_fields | text[] | no | `'{}'` | field keys (section 8.4) |
| detail | jsonb | no | `'{}'` | event specific (section 8.4) |
| op_id | uuid | yes | null | the operation that caused it; UNIQUE where not null |
| device_id | uuid | yes | null | |
| created_at | timestamptz | no | `now()` | server time |

**`device`**: registered phones.

| Column | Type | Null | Default | Rule |
|--------|------|------|---------|------|
| id | uuid | no | none | PK (UUID created by the app at first launch) |
| technician_id | uuid | no | none | FK `technician(id)` ON DELETE RESTRICT |
| label | varchar(60) | no | none | length 1 to 60 |
| registered_at | timestamptz | no | `now()` | |
| last_seen_at | timestamptz | yes | null | updated at most once per minute |
| revoked_at | timestamptz | yes | null | not null = revoked, final |
| revoked_by | uuid | yes | null | Keycloak `sub` of the admin; not null exactly when `revoked_at` is |

**`processed_op`**: idempotency record.

| Column | Type | Null | Default | Rule |
|--------|------|------|---------|------|
| op_id | uuid | no | none | PK |
| device_id | uuid | no | none | FK `device(id)` ON DELETE RESTRICT |
| job_id | uuid | no | none | FK `job(id)` ON DELETE CASCADE |
| status | varchar(10) | no | none | CHECK in (`applied`, `conflict`, `rejected`) |
| response | jsonb | no | none | the per-operation result object returned the first time (section 8.5) |
| created_at | timestamptz | no | `now()` | rows are kept forever in this sprint |

**`conflict_record`**: one row per conflicting operation (the catalogue never produces two fields from one operation).

| Column | Type | Null | Default | Rule |
|--------|------|------|---------|------|
| id | uuid | no | none | PK (server generated) |
| job_id | uuid | no | none | FK `job(id)` ON DELETE CASCADE |
| op_id | uuid | no | none | UNIQUE; the conflicting operation |
| device_id | uuid | no | none | FK `device(id)` ON DELETE RESTRICT |
| technician_id | uuid | no | none | FK `technician(id)` ON DELETE RESTRICT |
| field | varchar(30) | no | none | CHECK in (`access_notes`, `status`) |
| my_value | varchar(300) | no | none | the technician's value |
| server_value | varchar(300) | no | none | the server's value at detection |
| server_version | integer | no | none | job version at detection |
| status | varchar(12) | no | `'open'` | CHECK in (`open`, `resolved`, `superseded`) |
| resolution | varchar(12) | yes | null | CHECK in (`keep_mine`, `keep_server`); not null when `resolved` |
| resolved_op_id | uuid | yes | null | the `conflict.resolve` operation |
| created_at | timestamptz | no | `now()` | |
| resolved_at | timestamptz | yes | null | |

**`job_tombstone`**: "this technician no longer has this job".

| Column | Type | Null | Default | Rule |
|--------|------|------|---------|------|
| id | bigint | no | identity | PK |
| technician_id | uuid | no | none | FK `technician(id)` ON DELETE RESTRICT |
| job_id | uuid | no | none | FK `job(id)` ON DELETE CASCADE |
| seq | bigint | no | none | `change_seq` of the reassignment |
| job_version | integer | no | none | job version produced by the reassignment |
| created_at | timestamptz | no | `now()` | purged after 30 days (section 8.3) |

**`sync_meta`**: key-value numbers.

| Column | Type | Null | Default | Rule |
|--------|------|------|---------|------|
| key | varchar(40) | no | none | PK; one row exists: `tombstone_floor` |
| value | bigint | no | `0` | `tombstone_floor` = highest `seq` ever purged from `job_tombstone` |

**Indexes** (create all; each serves the named query)

| Index | Table (columns) | Serves |
|-------|-----------------|--------|
| ix_job_assignee_seq | job (assigned_to, change_seq) | pull upserts: `assigned_to = @t and change_seq > @cursor order by change_seq` |
| ix_job_assignee_status_start | job (assigned_to, status, scheduled_start, id) | technician job list |
| ix_job_status_start | job (status, scheduled_start, id) | dispatcher and auditor job list with a status filter |
| ix_tombstone_tech_seq | job_tombstone (technician_id, seq) | pull removals |
| ux_job_event_job_version | job_event (job_id, version) UNIQUE | history in version order; conflict check `version > @base` |
| ux_job_event_op | job_event (op_id) UNIQUE WHERE op_id IS NOT NULL | one event per operation |
| ux_checklist_job_position | checklist_item (job_id, position) UNIQUE | job detail |
| ix_reading_job | reading (job_id, created_at) | job detail |
| ix_note_job | job_note (job_id, created_at) | job detail |
| ix_photo_job | photo (job_id, created_at) | job detail and the 8-photo count |
| ix_device_technician | device (technician_id) | device limit check, admin list |
| ix_processed_op_device | processed_op (device_id, created_at) | support queries by device |
| ix_conflict_status | conflict_record (status, created_at) | `GET /conflicts` |

### 7.2 Local database (SQLite3MultipleCiphers through drift)

**Diagram 6: Local data model.** Open [diagrams/06-local-data-model.drawio](diagrams/06-local-data-model.drawio).

How to read it: boxes are the drift tables named as below; lines show foreign keys; `outbox_op` deliberately has no foreign key to `local_job` (operations must survive the removal of a job).

Conventions: table names are `snake_case` and the drift classes are the PascalCase form with a `Table` suffix; ids are `text` (UUID strings); timestamps are `integer` epoch milliseconds UTC; booleans are `integer` 0 or 1; every column is NOT NULL unless marked "null". The file is `files/field_service.sqlite` in the app support directory (`getApplicationSupportDirectory()`), opened with `driftDatabase(name: 'field_service', native: DriftNativeOptions(databasePath: ..., shareAcrossIsolates: true, setup: ...))` where `setup` runs `PRAGMA key = '<hex key>'` first (section 9.4), then `PRAGMA journal_mode = WAL` and `PRAGMA foreign_keys = ON`. `shareAcrossIsolates: true` lets the foreground app and the WorkManager isolate use one shared connection.

| Table | Columns (type; rule) |
|-------|----------------------|
| `local_job` | `id` text PK; `site_id` text; `site_name` text; `site_address` text (server `address_line` + `", "` + `city`); `job_type` text; `title` text; `description` text; `access_notes` text; `status` text; `assigned_to` text; `scheduled_start` integer; `duration_minutes` integer; `version` integer (last server version seen, set only by a pull or by a snapshot inside a push result); `server_updated_at` integer |
| `local_checklist_item` | `id` text PK; `job_id` text FK `local_job(id)` ON DELETE CASCADE; `position` integer; `label` text; `required` integer; `done` integer; `done_at` integer null; UNIQUE (`job_id`, `position`) |
| `local_reading` | `id` text PK; `job_id` text FK CASCADE; `kind` text; `value` text (decimal string with 3 decimals, e.g. `"1234.567"`); `unit` text; `taken_at` integer |
| `local_note` | `id` text PK; `job_id` text FK CASCADE; `body` text; `created_at` integer (device time for notes written on the phone, replaced by the server time at the next pull); `pending` integer (1 until the server returned it) |
| `local_photo` | `id` text PK; `job_id` text FK CASCADE; `file_path` text (`''` when the file is not on this phone); `status` text CHECK in (`pending`, `uploading`, `uploaded`, `failed`); `size_bytes` integer; `sha256` text; `content_type` text; `width` integer; `height` integer; `taken_at` integer; `uploaded_bytes` integer default 0; `attempts` integer default 0; `last_error` text null; `register_op_id` text (the `photo.register` operation) |
| `outbox_op` | `seq` integer PK AUTOINCREMENT (the only ordering key); `op_id` text UNIQUE; `job_id` text; `type` text; `payload_json` text; `base_version` integer; `client_created_at` integer (informational); `status` text CHECK in (`pending`, `in_flight`, `done`, `failed`, `conflict`, `discarded`); `attempts` integer default 0; `next_attempt_at` integer default 0 (epoch ms; used only for backoff); `last_error_type` text null; `last_error_detail` text null; `server_version` integer null; `done_at` integer null |
| `conflict_record` | `id` text PK (the server's `conflict_id`); `op_id` text; `job_id` text; `field` text; `my_value` text; `server_value` text; `server_version` integer; `status` text CHECK in (`open`, `resolved`); `resolution` text null; `created_at` integer |
| `sync_state` | `id` integer PK CHECK (`id` = 1); `cursor` integer default 0; `last_success_at` integer null; `last_error_type` text null; `last_error_at` integer null; `lease_owner` text null; `lease_until` integer default 0; `resync_in_progress` integer default 0 |
| `resync_seen` | `job_id` text PK; filled during a full resync |
| `app_setting` | `key` text PK; `value` text. Keys: `owner_sub` (Keycloak `sub` of the signed-in user), `device_registered` (`0` or `1`), `upload_on_mobile` (`0` default or `1`) |

Local indexes: `ix_local_job_status_start` on `local_job (status, scheduled_start)` serves the Open and Closed lists; `ix_outbox_status_seq` on `outbox_op (status, seq)` serves the drain loop and the sync screen counts; `ix_outbox_job_seq` on `outbox_op (job_id, seq)` serves per-job ordering and the overlay; `ix_local_photo_status` on `local_photo (status, job_id)` serves the upload loop. The first row of `sync_state` (id 1) is inserted by the database `beforeOpen` callback if missing.

**Local schema migrations.** `schemaVersion` starts at 1. Every change increments it and ships a drift `onUpgrade` step. A migration must never drop, rename or recreate `outbox_op`, `conflict_record` or `local_photo` (they hold unsynced work); other tables may be rebuilt because the next pull refills them (set `sync_state.cursor = 0` in that migration step). Test: AT-06 includes a migration test.

**Overlay rule.** The local tables hold the *displayed* state. When a snapshot is applied (pull, or a snapshot inside a push result), the same local transaction then re-applies, in `seq` order, every `outbox_op` of that job with status `pending` or `in_flight`: `checklist.set` sets the item; `reading.add` and `note.add` insert their rows if absent; `photo.register` keeps its local photo row; `job.start` sets status `in_progress` only while the snapshot status is `assigned`; `job.complete` sets `completed` only while the snapshot status is `in_progress`; `job.set_access_notes` sets `access_notes`. Operations in `failed`, `conflict` or `discarded` status are not re-applied, so the server value shows.

### 7.3 Seed data

The API seeder runs at start when `Seed__Profile` is `demo` or `perf`. It is idempotent: the demo part runs only when `technician` is empty; the perf part runs only when no job with an id starting `9e5f0000-` exists. It takes the advisory lock (section 8.3) and writes through the same code as a normal job creation, with `job_event` version 1 `job.created` (actor = Jonas, `f04d0000-0000-4000-8000-000000000004`, role `dispatcher`; Jonas is a Keycloak user but not a `technician` row, which is why `job_event.actor_id` has no foreign key).

**Technicians** (ids equal the Keycloak user ids): Marta Kovacs `f04d0000-0000-4000-8000-000000000001`, Tom Berg `…002`, Aisha Khan `…003`.

**Sites**: 20 rows, `n` = 1 to 20: id `5e000000-0000-4000-8000-0000000000` + two-digit `n` (so `…000001` to `…000020`); name `Site {nn} {kind}` where `nn` is `n` with two digits and `kind` = Basement, Pump station, Rural plot, Depot for `(n-1) mod 4` = 0, 1, 2, 3; `address_line` = `{n} Tidewater Road` (no zero padding); `city` = Northport, Eastbay, Millford, Hartley, Stonebridge for `(n-1) mod 5` = 0 to 4. Example: site 7 is `Site 07 Rural plot`, `7 Tidewater Road`, `Eastbay`.

**Checklist templates**

| Job type | Position, label, required |
|----------|---------------------------|
| `meter_inspection` | 1 "Confirm site access and meter location" yes; 2 "Clean the meter glass" no; 3 "Record the meter reading" yes; 4 "Photograph the meter face" yes; 5 "Check for leaks around the meter" yes |
| `valve_replacement` | 1 "Close the upstream valve and confirm zero pressure" yes; 2 "Remove the old valve" yes; 3 "Fit the new valve and torque the bolts" yes; 4 "Pressure test for 5 minutes" yes; 5 "Photograph the installed valve" yes; 6 "Clean up the site" no |

**Demo jobs**: for each technician `t` (Marta 1, Tom 2, Aisha 3) and `i` = 1 to 20 (60 jobs). `D` is the UTC date on which the seeder runs.

| Field | Rule |
|-------|------|
| id | `10b00000-0000-4000-8000-` + `000000000` + `t` + two-digit `i` (job 1-04 is `10b00000-0000-4000-8000-000000000104`) |
| site | site `n = i` |
| job_type | `meter_inspection` if `i` is odd, else `valve_replacement` |
| title | `Meter inspection - {site name}` or `Valve replacement - {site name}` |
| description | `Routine visit. Seed job {t}-{ii}.` |
| access_notes | `Gate code 4{iii}` (`iii` = `i` with three digits) when `i` is a multiple of 5, else empty |
| duration_minutes | 60 for `meter_inspection`, 120 for `valve_replacement` |
| `i` = 1 to 3 | status `in_progress`; `scheduled_start` = `D` 06:00Z + (`i`-1) hours; checklist items 1 and 2 done by the technician at seeding time |
| `i` = 4 to 15 | status `assigned`; `scheduled_start` = `D` 08:00Z + (`i`-4) x 30 minutes |
| `i` = 16 to 19 | status `assigned`; `scheduled_start` = `D`+1 day 08:00Z + (`i`-16) hours |
| `i` = 20 | status `completed`; `scheduled_start` = `D`-1 day 08:00Z; `completed_at` = `D`-1 day 09:00Z; all checklist items done |
| version | 1 |

Per technician this gives 3 `in_progress`, 16 `assigned`, 1 `completed` (19 open jobs). **Job M1** in the acceptance tests is Marta's job 04 (`…000104`, first `assigned` job); **Job T1** is Tom's job 04 (`…000204`).

**Perf jobs** (`Seed__Profile=perf`, in addition to the demo): 500 jobs for Marta, `k` = 1 to 500: id `9e5f0000-0000-4000-8000-` + 12-digit zero-padded `k`; site `((k-1) mod 20) + 1`; `job_type` `meter_inspection` if `k` is odd else `valve_replacement`; title, description (`Perf job {kkk}.`), duration as above; status `assigned`; `scheduled_start` = `D`+2 days 00:00Z + (`k`-1) hours; `access_notes` empty. Marta then has 519 open jobs.

## 8. Interfaces and rules

### 8.1 Conventions

- Base path `/api/v1`. Bodies are UTF-8 JSON (`application/json`) except photo bytes. Property names are `snake_case`. Unknown properties in a request body are rejected with `422 validation-error`.
- Timestamps: ISO-8601 UTC with milliseconds and `Z`, e.g. `2026-12-08T06:31:12.480Z`. The server sets every authoritative time; `client_created_at` and `taken_at` come from the device clock and are informational only (R-24). The UI shows device local time formatted `yyyy-MM-dd HH:mm` with `intl`.
- Ids are lower-case UUID strings. Decimals (`reading.value`) travel as JSON strings with exactly 3 decimals (`"1234.567"`) and are stored `numeric(12,3)`; a value with more than 3 decimals is rejected; no rounding is ever applied.
- Text: strings are trimmed of leading and trailing whitespace before length checks; lengths count Unicode characters (code points); control characters other than line feed are rejected (`validation-error`).
- Request headers: `Authorization: Bearer <access token>` on everything except `/health`; `X-Device-Id: <uuid>` on `/sync/*` and `/photos/*`; `X-App-Build: <integer>` on `/sync/*`, `/photos/*` and `POST /devices`; `Content-Type` as listed. Every response carries `X-Request-Id` (a GUID the server generates; the app logs it, never the body).
- Optimistic concurrency for dispatcher writes: reads return `ETag: "<version>"` (the job version in double quotes); writes require `If-Match: "<version>"`.
- Lists: `limit` (default 50, maximum 200, minimum 1) and `page_token` (opaque base64url string from the previous response's `next_page_token`; absent on the last page). Pull uses `cursor`/`limit` (8.5).
- Compression: the server gzips JSON responses of 1 KiB or more when the request has `Accept-Encoding: gzip`.
- Language: server messages are English; the app owns user-facing text.

### 8.2 Errors, limits and rate limits

Errors are RFC 9457 problem details, media type `application/problem+json`:

```json
{
  "type": "urn:fieldservice:problem:invalid-transition",
  "title": "Invalid transition",
  "status": 409,
  "detail": "Job is cancelled; it cannot be completed."
}
```
`detail` is a short English sentence without personal data, stack traces or SQL. The catalogue below is complete; the app maps each `type` suffix (the slug) to the message shown (AT-23). An unknown slug shows `Something unexpected happened. Try again later.`

| Slug | Status | Raised when | App message |
|------|--------|-------------|-------------|
| `validation-error` | 422 | body or parameter invalid, unknown property, unknown operation type | `Some data was rejected: {detail}` |
| `unauthenticated` | 401 | no token, invalid, expired or wrong-audience token | `Please sign in again.` |
| `forbidden` | 403 | role not allowed, device belongs to another technician | `You are not allowed to do this.` |
| `not-found` | 404 | unknown id, or an object the caller may not see | `This item no longer exists or is not yours.` |
| `device-unregistered` | 403 | `X-Device-Id` not registered for this technician | (handled silently: register, retry once) |
| `device-revoked` | 403 | the device is revoked | `This phone was revoked by the office.` (starts the wipe flow) |
| `device-limit` | 409 | a fourth active device for one technician | `Too many phones are registered for your account.` |
| `upgrade-required` | 426 | `X-App-Build` missing or below `App__MinBuild` | `Please update the app to keep syncing.` |
| `batch-too-large` | 413 | more than 50 operations, or push body over 262,144 bytes | `The sync batch was too large.` (a bug in the app) |
| `payload-too-large` | 413 | photo chunk over 262,144 bytes | `The photo chunk was too large.` (a bug in the app) |
| `rate-limited` | 429 | rate limit hit; header `Retry-After` in seconds | `The server is busy. The app will try again soon.` |
| `cursor-expired` | 410 | pull cursor below `tombstone_floor` | (handled silently: full resync) |
| `invalid-transition` | 409 | operation not allowed in the current status | `This change is no longer possible for this job.` |
| `job-not-assigned` | 403 | the actor is not assigned and the handover rule (8.4) does not apply | `This job was reassigned. Your change was not applied.` |
| `job-closed` | 409 | job is completed (work operation) or completed/cancelled (dispatcher edit) | `This job is already closed.` |
| `checklist-incomplete` | 422 | `job.complete` while a required item is not done | `Finish all required checklist items first.` |
| `unknown-checklist-item` | 422 | `item_id` is not an item of this job | `That checklist item does not exist.` |
| `choice-not-allowed` | 422 | `keep_mine` for field `status` | `Only the office value can be kept for the status.` |
| `photo-too-large` | 413 | `size_bytes` above 10,485,760 | `The photo is too large.` |
| `photo-limit` | 409 | 8 photos not in status `rejected` already exist | `A job can have at most 8 photos.` |
| `unsupported-media-type` | 415 | content is not JPEG or PNG, or does not match `content_type` | `The file is not a valid photo.` |
| `checksum-mismatch` | 422 | SHA-256 of the received bytes differs | `The photo was damaged in transfer.` |
| `offset-mismatch` | 409 | `Upload-Offset` differs from `received_bytes` | (handled silently: resume from the returned offset) |
| `version-conflict` | 412 | `If-Match` differs from the current version | (scripts only) |
| `precondition-required` | 428 | `If-Match` missing on a dispatcher write | (scripts only) |
| `internal-error` | 500 | unhandled failure; the body is exactly this generic problem | `The server had a problem. The app will try again.` |

**Limits** (all enforced by the server)

| Limit | Value | On breach |
|-------|-------|-----------|
| Request body, all endpoints | 262,144 bytes (Kestrel `MaxRequestBodySize`) | `413 batch-too-large` on `/sync/push`; `413 payload-too-large` on every other endpoint (photo `PATCH` included) |
| Operations per push | 50 | `413 batch-too-large` |
| Pull page | default 100, maximum 200 | values above 200 are clamped to 200; below 1 or not a number: `422` |
| Photo size | 10,485,760 bytes | `photo-too-large` |
| Photos per job | 8 not rejected | `photo-limit` |
| Registered devices per technician | 3 not revoked | `device-limit` |
| Text fields | as in section 7.1 | `validation-error` |

**Rate limits** (fixed one-minute window unless stated; ASP.NET Core `AddRateLimiter`; answer `429 rate-limited` with `Retry-After`, an integer from 1 to the seconds left in the window)

| Policy | Applies to | Key | Limit |
|--------|-----------|-----|-------|
| `sync` | `/sync/pull`, `/sync/push` | `X-Device-Id` | 60 per minute |
| `photo-chunk` | photo `PATCH`, `HEAD`, `GET` | `X-Device-Id` (`GET` by user `sub`) | 300 per minute |
| `staff` | all other `/api/v1` endpoints | token `sub` | 120 per minute |
| `device-register` | `POST /devices` | token `sub` | 10 per hour |
| `anonymous` | `/health` | client IP | 600 per minute |

### 8.3 Change sequence and cursor

- Every write to `job` or its children (push operation, dispatcher call, photo completion, seeding, tombstone purge) runs in one database transaction that starts with `SELECT pg_advisory_xact_lock(41001)`. The lock is held until commit.
- Inside that transaction a changed job gets `change_seq = nextval('change_seq_seq')`, `version = version + 1`, one `job_event`, and (for a reassignment) one `job_tombstone` for the old technician with the same `seq`.
- Because the lock is held until commit, commits happen in `seq` order: a reader never sees `seq` 12 committed while `seq` 11 is still in flight. This is what makes `cursor` safe. Cost: writes are serialised; with 40 technicians this is acceptable (decision recorded in `docs/decisions.md`).
- **Pull** runs in one `REPEATABLE READ READ ONLY` transaction so both queries see the same snapshot: (1) upserts = jobs with `assigned_to = @tech and change_seq > @cursor` ordered by `change_seq`, at most `limit + 1` rows; (2) removals = `job_tombstone` rows with `technician_id = @tech and seq > @cursor` ordered by `seq`, at most `limit + 1` rows. Merge both lists by `seq`, keep the first `limit`; `has_more` is true when more than `limit` existed; `next_cursor` is the `seq` of the last change returned (or the request `cursor` when none). `cursor = 0` skips query (2).
- **Tombstone purge:** a hosted service runs daily at 02:00 UTC in one locked transaction: it deletes `job_tombstone` rows older than 30 days and sets `sync_meta.tombstone_floor` to the highest deleted `seq`. A pull with `0 < cursor < tombstone_floor` answers `410 cursor-expired`.
- **Full resync (client):** after a 410, set `cursor = 0`, `resync_in_progress = 1`, empty `resync_seen`; pull until `has_more = false`, recording every returned job id in `resync_seen`; then, in one transaction, delete local jobs not in `resync_seen` that have no outbox operation in status `pending`, `in_flight`, `conflict` or `failed`, clear the flag and store the cursor. Jobs with such operations stay (their operations will be answered `job-not-assigned` or `not-found` and become `failed`).

### 8.4 Versions, conflicts and the operation catalogue

**Version.** `job.version` is 1 at creation and rises by exactly 1 for every accepted change to the job or its children, including a photo completing upload and a conflict resolution. Every such change writes one `job_event` with that version. An operation that changes nothing (a **no-op**) bumps nothing and writes no event.

**Field keys** (used in `job_event.changed_fields`): `title`, `description`, `access_notes`, `schedule` (both `scheduled_start` and `duration_minutes`), `assigned_to`, `status`, `checklist:<item_id>`, `reading:<id>`, `note:<id>`, `photo:<id>`.

**Conflict check.** An operation by actor A with `base_version` B touching field key F conflicts when a `job_event` exists for the job with `version > B`, `actor_id <> A` and F in `changed_fields`. Changes by the same actor never conflict with each other, so a technician's own queued operations never conflict among themselves.

**Policy by field group (R-10)**

| Group | Fields | Who may write | Rule |
|-------|--------|---------------|------|
| Plan | title, description, schedule, assigned_to | dispatcher only | Server wins. A technician cannot write these (no operation exists for them) |
| Work | checklist items, readings, notes, photos | technician (assigned, or the handover rule below) | Technician wins: these operations never conflict; `checklist.set` is applied in arrival order (last applied wins); readings, notes and photos are create-only and keyed by client UUIDs |
| Shared | access_notes | technician and dispatcher | Conflict check as above; the user resolves it |
| Status | status | technician (`start`, `complete`), dispatcher (`cancel`, reassign resets to `assigned`) | State machine below; conflict only when another actor cancelled the job |

**Handover rule.** An operation of type `checklist.set`, `reading.add`, `note.add` or `photo.register` from technician A on a job not assigned to A is still accepted when a `job_tombstone` exists for (A, job) whose `job_version` is greater than the operation's `base_version` (A made the change before she could know about the reassignment). All other operations from a non-assignee are rejected `job-not-assigned`. When no `job_tombstone` exists, the job simply is not hers: the answer is `not-found` if she never had it. Photo upload (section 8.7) is allowed for the creator of the photo regardless of the current assignee.

**Job status state machine.** **Diagram 7: Job status.** Open [diagrams/07-job-state.drawio](diagrams/07-job-state.drawio).

How to read it: boxes are statuses; arrows are transitions labelled `trigger (who)`.

| From | To | Trigger | Who | Side effects |
|------|----|---------|-----|--------------|
| (new) | `assigned` | `POST /jobs` | dispatcher | version 1; checklist created; event `job.created` |
| `assigned` | `in_progress` | `job.start` | assigned technician | event `job.started` |
| `in_progress` | `completed` | `job.complete`, all required checklist items done | assigned technician | `completed_at = now()`; event `job.completed` |
| `assigned`, `in_progress` | `cancelled` | `POST /jobs/{id}/cancel` | dispatcher | `cancel_reason` set; event `job.cancelled` |
| `assigned`, `in_progress` | `assigned` | `POST /jobs/{id}/reassign` | dispatcher | `assigned_to` changed; tombstone for the old technician; event `job.reassigned` |
| any other pair | none | | | forbidden: `completed` and `cancelled` are final |

**Operation catalogue** (what the app can push). Common envelope fields: `op_id`, `type`, `job_id`, `base_version`, `client_created_at`, `payload`.

| Type | Payload | Preconditions (current server state) | Effect | Event type; changed fields |
|------|---------|--------------------------------------|--------|----------------------------|
| `job.start` | `{}` | assignee; status `assigned` | status `in_progress` | `job.started`; `status` |
| `job.complete` | `{}` | assignee; status `in_progress`; every required item done | status `completed` | `job.completed`; `status` |
| `checklist.set` | `{ "item_id": uuid, "done": bool }` | assignee or handover; status not `completed`; item belongs to the job | item `done`, `done_at = now()`, `done_by = actor`; or cleared when `done` is false | `checklist.set`; `checklist:<item_id>` |
| `reading.add` | `{ "reading_id": uuid, "kind": "meter_volume" or "pressure" or "flow", "value": "1234.567", "taken_at": ts }` | assignee or handover; status not `completed` | insert reading; unit from kind (`m3`, `kPa`, `L/min`). Value range: 0 to 99999999.999 for `meter_volume`, 0 to 2000.000 for `pressure`, 0 to 10000.000 for `flow` | `reading.added`; `reading:<id>` |
| `note.add` | `{ "note_id": uuid, "body": string 1 to 1000 }` | assignee or handover; status not `completed` | insert note | `note.added`; `note:<id>` |
| `photo.register` | `{ "photo_id": uuid, "sha256": hex64, "size_bytes": int, "content_type": "image/jpeg" or "image/png", "width": int, "height": int, "taken_at": ts }` | assignee or handover; status not `completed`; `size_bytes` at most 10,485,760; fewer than 8 non-rejected photos | insert photo with status `registered` | `photo.registered`; `photo:<id>` |
| `job.set_access_notes` | `{ "access_notes": string 0 to 300 }` | assignee; status `assigned` or `in_progress` | set `access_notes` | `job.edited`; `access_notes` |
| `conflict.resolve` | `{ "conflict_id": uuid, "field": "access_notes" or "status", "choice": "keep_mine" or "keep_server", "value": string }` | the conflict is `open` and belongs to the actor; for `keep_mine` the field is `access_notes` and `value` equals the conflict's `my_value` | `keep_server`: no job field changes, the conflict becomes `resolved`, the version still rises by 1; `keep_mine`: set `access_notes` (conflict check against the conflict's `server_version`; a new conflict supersedes the old one, and the old record becomes `superseded`) | `conflict.resolved`; `access_notes` for `keep_mine`, empty list for `keep_server` |

**Evaluation order for one operation** (server; inside the locked transaction of 8.3):
1. Validate envelope and payload (types, limits, unknown `type`). Failure: `rejected` `validation-error`.
2. Look up `processed_op` by `op_id`. Found with the same `device_id` and `job_id`: return its stored result (an `applied` one is returned with status `duplicate`; `conflict` and `rejected` are returned unchanged). Found with another device or job: `rejected` `validation-error` ("op_id reused"). Stop.
3. Load the job; missing: `rejected` `not-found`.
4. Authorise: assignee, or the handover rule; otherwise `rejected` `job-not-assigned` (`not-found` when she never had the job).
5. Check the precondition column; wrong status: `rejected` `invalid-transition` (`job-closed` for work operations on a `completed` job) **except** (a) `job.start` on an `in_progress` job and `job.complete` on a `completed` job: the job is already in the target status, so the operation goes on to step 7 as a no-op; and (b) `job.start` or `job.complete` on a `cancelled` job where a `job_event` with `version > base_version` by another actor has `status` in `changed_fields`: that is a `conflict` on field `status` (`my_value` = the target status, `server_value` = `cancelled`). `job.complete` with an incomplete required item: `rejected` `checklist-incomplete`; `item_id` unknown: `rejected` `unknown-checklist-item`; `keep_mine` on `status`: `rejected` `choice-not-allowed`; `conflict.resolve` whose `conflict_id` is unknown or belongs to another technician: `rejected` `not-found`; a conflict that is not `open`: `rejected` `invalid-transition`; `value` different from the conflict's `my_value` with `keep_mine`: `rejected` `validation-error`.
6. Conflict check for `job.set_access_notes` (field `access_notes`): conflict as defined above, unless the current value already equals the new value (then no-op).
7. No-op check: the state already equals the target (item already `done` as requested, status already the target, same note id with same body, same reading id with same values): `applied` with `noop: true` and `new_version` = the current version; nothing else is written. The same id with different values: `rejected` `validation-error`. `conflict.resolve` is never a no-op: with either choice it applies (step 8) and bumps the version, so the audit history records the decision.
8. Apply: write the change, bump `version`, set `change_seq`, write the `job_event` (actor = token `sub`, role = `technician`, `op_id`, `device_id`), insert `processed_op`. Result `applied` with `new_version`.
A `conflict` result also inserts a `conflict_record` (status `open`) and a `processed_op` row. A `rejected` result inserts a `processed_op` row. Within one push, once an operation of a job yields `conflict`, every later operation of the same job in that push gets `blocked` (nothing stored; the app keeps it `pending`).

**Dispatcher writes** (`createJob`, `updateJob`, `reassignJob`, `cancelJob`) skip steps 1 to 7 of the list above: they take the lock, compare `If-Match` with `version` (`412 version-conflict` on mismatch, `428` when missing), apply, bump the version and write one `job_event` with `actor_role` `dispatcher` and no `op_id`. `updateJob` lists the changed field keys (`title`, `description`, `access_notes`, `schedule`) and uses event type `job.rescheduled` when only `schedule` changed, else `job.edited`. `reassignJob` lists `assigned_to` (and `status` when the job was `in_progress`, because the status returns to `assigned`), writes the `job_tombstone` for the old technician and uses `job.reassigned`. `cancelJob` lists `status` and uses `job.cancelled`. A dispatcher write that changes nothing is a no-op: `200`, same version, no event.

**Event detail** (`job_event.detail` JSON): `job.created` `{ "site_id": …, "job_type": … }`; `job.started`, `job.completed` `{}`; `job.cancelled` `{ "reason": … }`; `job.reassigned` `{ "from": uuid, "to": uuid }`; `job.rescheduled`/`job.edited` `{ "<field>": { "from": …, "to": … } }` for every field changed; `checklist.set` `{ "item_id": …, "done": … }`; `reading.added` `{ "kind": …, "value": … }`; `note.added` `{ "length": n }`; `photo.registered` `{ "size_bytes": n }`; `photo.uploaded` `{ "photo_id": … }`; `conflict.resolved` `{ "conflict_id": …, "field": …, "choice": …, "my_value": …, "server_value": … }`. The allowed `event_type` values are exactly: `job.created`, `job.started`, `job.completed`, `job.cancelled`, `job.reassigned`, `job.rescheduled`, `job.edited`, `checklist.set`, `reading.added`, `note.added`, `photo.registered`, `photo.uploaded`, `conflict.resolved`.

**Worked example (conflict).** Job M1 is at version 4. Marta, offline, ticks item 2 (operation A, base 4), edits `access_notes` to `Gate code 4412` (operation B, base 4) and starts the job (operation C, base 4). Meanwhile Jonas changes `access_notes` to `Ask for caretaker` (version 5) and reschedules (version 6). Marta syncs. A: no other actor touched `checklist:<item2>` since 4, so it is applied, version 7. B: Jonas's version-5 event has `access_notes` in `changed_fields`, so B is a `conflict` (`my_value` `Gate code 4412`, `server_value` `Ask for caretaker`, `server_version` 6). C: it comes after the conflict of B in the same push for the same job, so it is `blocked` this time; the next sync sends it (status `assigned` is valid, nobody touched `status`) and it is applied, version 8. On the conflict screen Marta taps **Keep mine**: the app queues `conflict.resolve` (`keep_mine`); the server checks that nobody changed `access_notes` after version 6 and applies it, version 9; both values are stored in the event detail.

### 8.5 HTTP operations

Roles: T technician, D dispatcher, A auditor, M admin. "device" = requires a registered, not revoked device (`X-Device-Id`). All endpoints also return `401`, `403`, `429`, `500` as in 8.2.

| Operation | Method and path | Roles | Request | Success | Other statuses |
|-----------|-----------------|-------|---------|---------|----------------|
| `getHealth` | `GET /health` | public | none | `200 {"status":"ok"}` when `select 1` succeeds | `503 {"status":"unavailable"}` |
| `registerDevice` | `POST /api/v1/devices` | T | `{ "device_id": uuid, "label": string 1..60 }` | `201 { "device_id", "technician_id", "label", "registered_at" }`; `200` with the same body if already registered by her and not revoked | `403 device-revoked`, `403 forbidden` (id belongs to another technician), `409 device-limit`, `422`, `426` |
| `listDevices` | `GET /api/v1/devices?technician_id=<uuid>` | M | optional filter | `200 { "items": [ { "device_id", "technician_id", "label", "registered_at", "last_seen_at", "revoked_at" } ] }` newest first, at most 100 | `422` |
| `revokeDevice` | `POST /api/v1/devices/{device_id}/revoke` | M | none | `200` device object; repeating it returns `200` with the original `revoked_at` | `404 not-found` |
| `listTechnicians` | `GET /api/v1/technicians` | D | none | `200 { "items": [ { "id", "display_name", "active" } ] }` | |
| `pullChanges` | `GET /api/v1/sync/pull?cursor=<int>&limit=<int>` | T, device | `cursor` required (0 or more) | `200` (below) | `410 cursor-expired`, `422`, `426` |
| `pushOperations` | `POST /api/v1/sync/push` | T, device | `{ "device_id": uuid, "ops": [ 1 to 50 operations ] }`; `device_id` must equal `X-Device-Id` | `200 { "results": [ … ], "server_time": ts }` in request order | `413 batch-too-large`, `422`, `426` |
| `listJobs` | `GET /api/v1/jobs?status=&assigned_to=&limit=&page_token=` | T (own jobs only; `assigned_to` ignored), D, A | filters optional | `200 { "items": [ { "id", "title", "status", "assigned_to", "site_name", "scheduled_start", "version" } ], "next_page_token": string or null }` ordered by `scheduled_start`, `id` | `422` |
| `getJob` | `GET /api/v1/jobs/{id}` | T (own), D, A | none | `200` job snapshot + `ETag` | `404 not-found` |
| `listJobEvents` | `GET /api/v1/jobs/{id}/events` | D, A | none | `200 { "items": [ { "version", "actor_id", "actor_role", "event_type", "changed_fields", "detail", "created_at" } ] }` ascending, at most 500 | `404` |
| `createJob` | `POST /api/v1/jobs` | D | `{ "site_id", "job_type", "title" 1..120, "description" 0..1000 optional, "access_notes" 0..300 optional, "assigned_to": active technician id, "scheduled_start": ts, "duration_minutes": 15..480 }` | `201` snapshot + `Location: /api/v1/jobs/{id}` + `ETag: "1"` | `422` (also unknown `site_id` or inactive technician) |
| `updateJob` | `PATCH /api/v1/jobs/{id}` | D | header `If-Match`; body with at least one of `title`, `description`, `access_notes`, `scheduled_start`, `duration_minutes` | `200` snapshot + new `ETag` (no change: `200`, same version) | `404`, `409 job-closed`, `412 version-conflict`, `428 precondition-required`, `422` |
| `reassignJob` | `POST /api/v1/jobs/{id}/reassign` | D | header `If-Match`; `{ "assigned_to": uuid }` | `200` snapshot | `404`, `409 job-closed`, `412`, `428`, `422` |
| `cancelJob` | `POST /api/v1/jobs/{id}/cancel` | D | header `If-Match`; `{ "reason": string 1..200 }` | `200` snapshot; already cancelled: `200`, no change | `404`, `409 job-closed` (completed), `412`, `428`, `422` |
| `listConflicts` | `GET /api/v1/conflicts?status=open&limit=&page_token=` | D | `status` is `open`, `resolved` or `superseded` (default `open`) | `200 { "items": [ { "id", "job_id", "technician_id", "field", "my_value", "server_value", "server_version", "status", "resolution", "created_at", "resolved_at" } ], "next_page_token" }` oldest first | `422` |
| `headPhotoContent` | `HEAD /api/v1/photos/{photo_id}/content` | T (creator), device | none | `200` with headers `Upload-Offset: <received_bytes>`, `Upload-Length: <size_bytes>`, `Upload-Status: registered/uploading/uploaded/rejected` | `404` |
| `patchPhotoContent` | `PATCH /api/v1/photos/{photo_id}/content` | T (creator), device | headers `Content-Type: application/offset+octet-stream`, `Upload-Offset`; body 1..262,144 bytes | `204` with `Upload-Offset` (new offset); the chunk that completes the photo: `200 { "photo_id", "status": "uploaded", "job_version": n }` | `409 offset-mismatch` (header `Upload-Offset` = current), `409 invalid-transition` (photo already `uploaded` or `rejected`), `413 payload-too-large`, `415 unsupported-media-type`, `422 checksum-mismatch`, `422 validation-error` (offset + length beyond `size_bytes`), `404` |
| `getPhotoContent` | `GET /api/v1/photos/{photo_id}/content` | T (creator or currently assigned), D, A | none | `200` bytes with `Content-Type` of the photo, `Content-Disposition: inline`, `X-Content-Type-Options: nosniff`, `Cache-Control: private, no-store` | `404` when unknown, not `uploaded`, or not visible to the caller |

**Job snapshot** (used by `getJob`, pull, and results):
```json
{
  "id": "10b00000-0000-4000-8000-000000000104",
  "site": { "id": "5e000000-0000-4000-8000-000000000004", "name": "Site 04 Depot", "address_line": "4 Tidewater Road",   "city": "Hartley" },
  "job_type": "valve_replacement",
  "title": "Valve replacement - Site 04 Depot",
  "description": "Routine visit. Seed job 1-04.",
  "access_notes": "",
  "status": "assigned",
  "assigned_to": "f04d0000-0000-4000-8000-000000000001",
  "scheduled_start": "2026-12-08T08:00:00.000Z",
  "duration_minutes": 120,
  "version": 1,
  "updated_at": "2026-12-08T05:00:00.000Z",
  "checklist": [ { "id": "…", "position": 1, "label": "Close the upstream valve and confirm zero pressure", "required": true, "done": false, "done_at": null, "done_by": null } ],
  "readings": [ { "id": "…", "kind": "pressure", "value": "412.500", "unit": "kPa", "taken_at": "2026-12-08T09:10:00.000Z", "created_by": "…" } ],
  "notes": [ { "id": "…", "body": "Caretaker has the key.", "created_at": "2026-12-08T09:12:00.000Z", "created_by": "…" } ],
  "photos": [ { "id": "…", "status": "uploaded", "size_bytes": 812345, "sha256": "…", "content_type": "image/jpeg", "width": 2048, "height": 1536, "taken_at": "2026-12-08T09:15:00.000Z", "reject_reason": null } ]
}
```
Lists inside a snapshot are ordered: checklist by `position`; readings, notes and photos by `created_at`, then `id`.

**Pull response**
```json
{
  "changes": [
    { "type": "job_upsert", "seq": 1042, "job": { "…": "job snapshot" } },
    { "type": "job_remove", "seq": 1050, "job_id": "10b00000-0000-4000-8000-000000000104", "reason": "reassigned" }
  ],
  "next_cursor": 1050,
  "has_more": false,
  "server_time": "2026-12-08T06:00:00.000Z"
}
```
`reason` is always `reassigned` in this version. For an upsert the server sends the job as it is at read time.

**Push request and results**
```json
{
  "device_id": "5b1c1b3e-0f1e-4c36-9d1e-3a2b4c5d6e7f",
  "ops": [
    { "op_id": "7d3f0a52-1c9e-4b0a-8f64-2a7d9e1c3b55", "type": "checklist.set", "job_id": "10b00000-0000-4000-8000-000000000104", "base_version": 4, "client_created_at": "2026-12-08T06:31:12.480Z", "payload": { "item_id": "3c0b…", "done": true } }
  ]
}
```
Result objects (one per operation, same order):

| `status` | Extra fields | Meaning |
|----------|--------------|---------|
| `applied` | `new_version`, `noop` (bool) | applied now (or already in the required state when `noop` is true) |
| `duplicate` | `new_version`, `noop` | this `op_id` was applied before; same `new_version` as the first answer |
| `conflict` | `conflict` `{ "conflict_id", "field", "my_value", "server_value", "server_version" }`, `job` (snapshot) | not applied; user decision needed |
| `rejected` | `problem` (a problem object with `type`, `title`, `status`, `detail`), `job` (snapshot, omitted for `job-not-assigned` and `not-found`) | permanently refused; retrying cannot help |
| `blocked` | none | not processed because an earlier operation of the same job in this push was a `conflict`; keep it `pending` |

Example: `{ "op_id": "7d3f0a52-…", "status": "applied", "new_version": 5, "noop": false }`.

### 8.6 The sync run (client)

A **sync run** is one execution of these steps by the Sync engine, started by **Sync now**, by app start with a session, after sign-in, or by a WorkManager task. All steps run in order; a failed step ends the run and records the error in `sync_state`.

1. **Preconditions.** Tokens exist; `connectivity_plus` does not report `none` (otherwise end quietly: no attempt counted). Acquire the lease: `UPDATE sync_state SET lease_owner = :me, lease_until = :now + 120000 WHERE id = 1 AND (lease_owner IS NULL OR lease_until < :now)`; zero rows updated means another run is active, so end. Extend `lease_until` by 120,000 ms after each step. (The lease uses the device clock; a wrong clock can at worst allow two concurrent runs, which the server's idempotency tolerates.) Then set every `in_flight` operation back to `pending` (crash recovery).
2. **Device.** If `app_setting.device_registered` is `0`: `POST /devices` with the stored device id (a UUID created at first launch and kept in secure storage under `fs.device_id`) and the label `Android device {first 8 characters of the device id}`; `201` or `200` sets it to `1`.
3. **Token.** If the access token expires in less than 60 s (or has expired): refresh (8.6.1).
4. **Push.** Loop: select `pending` operations with `next_attempt_at <= now` ordered by `seq`. Group by `job_id`; a request carries whole job groups (operations of a job in `seq` order) up to 50 operations; at most 3 requests run concurrently, never two with the same job. A job with more than 50 eligible operations sends its first 50, and its next 50 only after the previous request finished. Mark them `in_flight` in one local transaction, send, then handle results (table below). Repeat until nothing is eligible; an operation answered `blocked` is not selected again during the same run (it waits for the next run, after the conflict is resolved or discarded). If any request ended with a transient failure, stop the push step and **skip steps 5 and 6** (a pull must never remove a job while operations of that job are still undelivered, R-20); run step 7 to record the error.
5. **Pull.** Loop `GET /sync/pull?cursor=<sync_state.cursor>&limit=100` until `has_more` is false. Apply each page in one local transaction: for `job_upsert` replace the job row and its checklist, readings, notes and photo rows by the snapshot (photo rows keep their local `file_path`, `uploaded_bytes` and status when the local status is `pending` or `uploading`; a snapshot photo with status `uploaded` sets the local one `uploaded`, one with status `rejected` sets it `failed` with `last_error` = its `reject_reason`; a photo not yet on this phone is inserted with `file_path` `''`); for `job_remove` delete the job (cascades), delete its photo files, and mark its `pending` operations `failed` with reason `job-removed`; run the overlay rule (7.2); store `next_cursor`. A failure inside the transaction leaves the cursor untouched (R-05). On `410` do the full resync (8.3).
6. **Photos.** For each `local_photo` with status `pending` or `uploading` whose `register_op_id` operation is `done`, oldest first, one at a time: skip when the active connection is mobile and `upload_on_mobile` is `0`; otherwise run the upload protocol (8.7).
7. **Housekeeping and record.** Delete `outbox_op` rows with status `done` and `done_at` older than 7 days; delete local jobs with status `completed` or `cancelled` whose `server_updated_at` is older than 14 days and that have no operation in `pending`, `in_flight`, `conflict` or `failed` and no photo in `pending` or `uploading` (and their photo files). Set `last_success_at = now` and clear `last_error_*` when no step failed; otherwise store `last_error_type` (one of `offline`, `server`, `rate-limited`, `signed-out`, `revoked`, `upgrade-required`) and `last_error_at`. Run `PRAGMA wal_checkpoint(PASSIVE)` (moves the encrypted pages into the main database file, which AT-22 inspects). Release the lease (`lease_owner = NULL`).

**Result handling in step 4**

| Server answer | Local effect |
|---------------|--------------|
| `applied`, `duplicate` | operation `done`, `done_at = now`, `server_version = new_version`, `attempts = 0` |
| `conflict` | operation `conflict`; insert `conflict_record` (`id` = `conflict_id`, status `open`); when the operation is a `conflict.resolve`, set the local `conflict_record` of its `conflict_id` to `resolved` (the new record replaces it); apply the returned `job` snapshot (overlay rule) so the server value shows |
| `rejected` | operation `failed` with `last_error_type` = the problem slug and `last_error_detail` = `detail`; apply the returned `job` snapshot when present; the sync screen shows the message of the slug with a **Discard** button |
| `blocked` | unchanged (`pending`; `attempts` not changed) |
| network error, timeout, `500`, `502`, `503`, `504` for the whole request | every operation in it: `pending`, `attempts + 1`, `next_attempt_at` by the backoff below |
| `429`, or `503` with `Retry-After` | like a network error but the wait is `Retry-After` seconds (at most 900) |
| `401` | refresh once and resend the same request immediately (not counted as an attempt); a second `401` ends the run with `signed-out` |
| `403 device-unregistered` | set `device_registered = 0`, run step 2, resend once |
| `403 device-revoked` | end the run with `revoked` and show the revoked flow (8.9) |
| `426 upgrade-required` | end the run with `upgrade-required`; the app shows a blocking message |
| `413`, `422` for the whole request | a bug: every operation in the request becomes `failed` with the problem slug |

**Backoff.** After the k-th consecutive failed delivery of an operation (`attempts = k`), `next_attempt_at = now + min(900, 5 x 2^(k-1)) seconds x jitter`, where `jitter` is a uniform random number in [0.5, 1.0] from an injectable random source. The base delays for k = 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 are 5, 10, 20, 40, 80, 160, 320, 640, 900, 900 seconds. Example: k = 3 with jitter 0.8 waits 16 s. When `attempts` reaches 50 the operation becomes `failed` with reason `retry-limit`. A successful delivery resets `attempts` to 0.

**Outbox operation states.** **Diagram 8: Outbox operation states.** Open [diagrams/08-outbox-op-state.drawio](diagrams/08-outbox-op-state.drawio).

How to read it: boxes are `outbox_op.status` values; arrows are transitions labelled with the trigger.

| From | To | Trigger |
|------|----|---------|
| (new) | `pending` | repository writes the local change and the operation in one transaction |
| `pending` | `in_flight` | a sync run selects it |
| `in_flight` | `done` | result `applied` or `duplicate` |
| `in_flight` | `pending` | transient failure (backoff), `blocked`, or crash recovery |
| `in_flight` | `conflict` | result `conflict` |
| `in_flight`, `pending` | `failed` | result `rejected`, whole-request `413`/`422`, `retry-limit`, or job removed |
| `conflict` | `discarded` | the user resolves the conflict: the app inserts a new `conflict.resolve` operation (its own life cycle, starting at `pending`) and sets the conflicted operation to `discarded`; the `conflict_record` becomes `resolved` once the `conflict.resolve` operation is `done` |
| `failed` | `discarded` | user taps **Discard** (the displayed value reverts to the server's at the next snapshot) |

**8.6.1 Token handling.** Tokens are `{ access_token, refresh_token, expires_at }` (epoch ms from `expires_in`) in `flutter_secure_storage` under key `fs.tokens` as one JSON string. Refresh happens only inside a sync run (so the lease serialises it) and in the sign-in flow. Procedure: call the token endpoint with `grant_type=refresh_token` through `flutter_appauth`'s `token`; on success write the new access **and refresh** token to secure storage before using the access token (rotation); on a network failure or a Keycloak `5xx` keep the tokens and end the run with `offline`; on `invalid_grant` (or any OAuth error answer) delete `fs.tokens`, set the session state `signed_out`, leave the database and outbox untouched and show the login screen. If the response to a successful refresh was lost, the next refresh fails with `invalid_grant` and the user signs in again; the queue is preserved. After sign-in: if `app_setting.owner_sub` is empty set it; if it differs from the token `sub`, show a blocking dialog "Another user's unsynced data is on this phone ({n} items). Wipe it and continue, or cancel." (**Wipe and continue** wipes, **Cancel** signs out without wiping); if equal, start a sync run.

**Sign-out.** The **Sign out** button (settings screen): when pending, `in_flight`, `conflict` or `failed` operations exist, a dialog says "{n} unsynced changes will be lost." with **Cancel** and **Sign out and wipe**; then it calls `endSession` (best effort; ignore errors), deletes `fs.tokens`, wipes the database and photo files (not `fs.device_id`) and shows the login screen.

### 8.7 Photos

**Capture (app).** The **Add photo** button on the job detail opens the system camera through `ImagePicker().pickImage(source: ImageSource.camera)`. It is disabled with the text `This job already has 8 photos.` when `local_photo` rows of the job with status other than `failed` number 8. Gallery picking is not offered.

**Compression** (runs in a background isolate with `Isolate.run`; input = the camera JPEG):
1. Decode with the `image` package and apply the EXIF orientation, so pixels are upright.
2. Let `L` be the longest side. If `L > 2048`, scale both sides by `2048 / L` (aspect ratio kept, rounded to the nearest pixel; never enlarge).
3. Encode as JPEG at quality 85 without any EXIF block (so GPS location is not stored). If the result is at most 1,200,000 bytes, stop.
4. Otherwise retry with quality 80, 75, 70, 65, 60, 55, 50 in turn; stop at the first result of at most 1,200,000 bytes.
5. If quality 50 is still too large, scale both sides by 0.8 and restart at quality 80; repeat until it fits. If the longest side falls below 800 px, stop: the photo is saved as `failed` with `last_error` `cannot-compress`.
Worked example: a 4032 x 3024 camera JPEG of 4,100,000 bytes becomes 2048 x 1536; at quality 85 a typical result is between 600,000 and 1,100,000 bytes, so step 3 stops there.
6. Compute the lower-case hex SHA-256 of the final bytes. Write the file to `files/photos/{photo_id}.jpg` in the app support directory. In one local transaction insert the `local_photo` row (status `pending`) and the `photo.register` operation. Delete the camera's temporary original.

**Upload protocol** (step 6 of the sync run; sequential chunks):
1. `HEAD /api/v1/photos/{id}/content`. `404` means the register operation was not applied: skip this photo for now. `Upload-Status: uploaded` (lost final response): mark `uploaded` and go on. `rejected`: mark `failed` with `last_error` `rejected-by-server`.
2. Read the file from the offset in `Upload-Offset`; send `PATCH` with `Upload-Offset: <offset>` and the next 262,144 bytes (the last chunk may be shorter). After each `204`, set `uploaded_bytes` = the returned offset and set the photo `uploading` (the progress per photo on the job detail is `uploaded_bytes / size_bytes`).
3. On `409 offset-mismatch` continue from the offset in the response header. On network error or `5xx`: `attempts + 1`, stop the upload step (photos have no stored wait: the next sync run retries them); when `attempts` reaches 50 the photo becomes `failed` with `last_error` `retry-limit`. On `415` or `422 checksum-mismatch`: photo `failed` with `last_error` = the slug (the server has set the photo `rejected`).
4. The chunk answered `200 { "status": "uploaded" }` sets the photo `uploaded`.

**Server side.** The server writes chunks to `/data/photos/tmp/{photo_id}.part`. Before appending it truncates the file to `received_bytes`, appends the chunk, flushes to disk, then updates `received_bytes` and status `uploading` in the database (so a crash between append and update cannot leave a gap). When `received_bytes = size_bytes` it verifies, in this order: (1) magic bytes: JPEG starts `FF D8 FF` and ends `FF D9`; PNG starts `89 50 4E 47 0D 0A 1A 0A` and ends with the `IEND` chunk (`49 45 4E 44 AE 42 60 82`); the sniffed type must equal the registered `content_type`; failing it: delete the part file, status `rejected` reason `bad-content`, answer `415`; (2) SHA-256 equals the registered value; failing it: delete, `rejected` reason `bad-checksum`, answer `422`. On success it moves the file to `/data/photos/{job_id}/{photo_id}.jpg` (or `.png`), sets `uploaded`, `uploaded_at`, and writes a `photo.uploaded` event (version + 1). File names come only from server-generated ids, never from client text.

### 8.8 Background sync (Android WorkManager)

- At app start (after the database opens) call `Workmanager().initialize(callbackDispatcher)`. The `@pragma('vm:entry-point')` callback `callbackDispatcher` runs `Workmanager().executeTask(...)` which opens the same database (`shareAcrossIsolates: true`), builds the Sync engine and runs one sync run (8.6); it returns `true` in every case (WorkManager must not stack its own retries on ours; the backoff of 8.6 is the only retry mechanism).
- Register once at start: periodic task, unique name `fs-periodic-sync`, task name `sync`, `frequency: Duration(minutes: 15)`, `existingWorkPolicy: ExistingPeriodicWorkPolicy.update`, `constraints: Constraints(networkType: NetworkType.connected, requiresBatteryNotLow: true)`.
- Register after every queued operation: one-off task, unique name `fs-sync-now`, task name `sync`, `existingWorkPolicy: ExistingWorkPolicy.keep`, the same constraints. When the network comes back WorkManager starts it in its next scheduling window (Android decides the exact moment; with no Doze it is typically within a minute, in Doze it can wait for a maintenance window).
- Not allowed: a foreground service, a polling timer, or any loop that syncs more often than the 15-minute period while the app is in the background. While the app is in the foreground, **Sync now** and the run started at app start are the only triggers, plus one run when `connectivity_plus` reports a transition from `none` to any connection.
- Record in `docs/as-built.md` what you observe (R-15 asks for the platform limits observed): time from reconnect to drain on the emulator, and what happens after `adb shell dumpsys deviceidle force-idle` (Doze) and `adb shell dumpsys deviceidle unforce`.

### 8.9 Screens

Routes use `go_router`. State comes from Riverpod providers that wrap repository streams.

| Screen (route) | Shows | Actions |
|----------------|-------|---------|
| `LoginScreen` (`/login`) | App name, button **Sign in** | Sign-in (R-01); error text from OAuth failures |
| `JobListScreen` (`/jobs`) | Two tabs: **Open** (`assigned`, `in_progress`, ordered by `scheduled_start` ascending) and **Closed** (`completed`, `cancelled`, newest `server_updated_at` first). Each card: title, site name, start time `yyyy-MM-dd HH:mm` local, status text, a badge `{n} pending` when operations of the job wait, a badge `Conflict` when an open conflict exists. App bar: a status line `{n} waiting` linking to the sync screen | Tap a card; **Sync now** |
| `JobDetailScreen` (`/jobs/:id`) | Header (title, site, address, times, status), `access_notes` with **Edit**, checklist, readings, notes, photos with status and progress | Tick an item; **Start job** (only status `assigned`); **Complete job** (only `in_progress`; shows `Finish all required checklist items first.` and does nothing while a required item is not done); **Add reading**, **Add note**, **Add photo** |
| `ReadingFormScreen` (`/jobs/:id/reading`) | kind dropdown (Meter volume m3, Pressure kPa, Flow L/min), value field | **Save**: validates the decimal (at most 3 decimals, the range of 8.4) and saves locally |
| `NoteFormScreen` (`/jobs/:id/note`) | multi-line text, counter `n/1000` | **Save** |
| `SyncScreen` (`/sync`) | `{n} waiting` (operations in `pending`, `in_flight`, `failed`, `conflict`), age of the oldest, last success time, last error type with its message, a row per operation (type, job title, status, attempts, error message) and per photo (progress) | **Sync now**; **Discard** on a `failed` row (confirm dialog) |
| `ConflictScreen` (`/conflicts/:id`) | Field name, **Mine** value, **Server** value | **Keep mine** (only for `access_notes`), **Keep server** |
| `SettingsScreen` (`/settings`) | signed-in username, switch **Upload photos on mobile data** (default off), app build, **Sign out** | as in 8.6.1 |
| `RevokedScreen` (`/revoked`) | `This phone was revoked by the office.` and `{n} unsynced changes will be lost.` | **Wipe now** (wipes database, photo files and tokens, keeps `fs.device_id`; afterwards only this screen is shown) |

Router rules: no tokens in secure storage: `/login`; the session state `revoked`: `/revoked`; otherwise `/jobs`. The app never shows a spinner that waits for the network on `/jobs` or `/jobs/:id`.

## 9. Security and identity

### 9.1 Roles and operations

T technician, D dispatcher, A auditor, M admin. "own" = only jobs assigned to the caller (or, for photos, created by the caller). Any combination not listed is denied: the API uses a fallback policy that requires an authenticated user, and every endpoint names its roles.

| Operation | T | D | A | M |
|-----------|---|---|---|---|
| `getHealth` | public | public | public | public |
| `registerDevice` | yes | no | no | no |
| `listDevices`, `revokeDevice` | no | no | no | yes |
| `listTechnicians` | no | yes | no | no |
| `pullChanges`, `pushOperations` | yes (own) | no | no | no |
| `listJobs`, `getJob` | own | all | all | no |
| `listJobEvents` | no | yes | yes | no |
| `createJob`, `updateJob`, `reassignJob`, `cancelJob` | no | yes | no | no |
| `listConflicts` | no | yes | no | no |
| `headPhotoContent`, `patchPhotoContent` | creator | no | no | no |
| `getPhotoContent` | creator or current assignee | yes | yes | no |

### 9.2 Token validation and request pipeline (server)

- Validate: signature RS256 only (keys fetched from `Auth__MetadataAddress` and cached); `iss` exactly equal to `Auth__Issuer`; `aud` contains `Auth__Audience` (`fieldservice-api`); `exp` with 30 seconds of clock skew; `MapInboundClaims = false`. Any failure: `401 unauthenticated` with header `WWW-Authenticate: Bearer error="invalid_token"` (or `Bearer` when no token was sent). The log records only the exception type, never the token.
- Roles: for each string in the access token's `realm_access.roles` array add a role claim. The caller's id is `sub`. For technician endpoints `sub` must exist in `technician` and be `active`, otherwise `403 forbidden`.
- Pipeline order: exception handler (problem details, generic `internal-error`), request id, response compression, authentication, authorization, rate limiter, app-build gate, device check, endpoint. The device check (technician endpoints with `X-Device-Id`): a missing or malformed (not a UUID) header: `422 validation-error`; unknown id: `403 device-unregistered`; id registered to another technician: `403 forbidden`; revoked: `403 device-revoked`; success updates `last_seen_at` at most once a minute.
- Responses carry `X-Content-Type-Options: nosniff` and `Cache-Control: no-store` (except photo `GET`, 8.5). No CORS policy is added (the clients are not browsers). `AllowedHosts` limits the `Host` header (section 6.4).
- Secrets: connection string and Keycloak settings come from environment variables; nothing secret is in git (N-07). The app is a public client: no client secret exists.

### 9.3 Identity design

- Realm `fieldservice` (section 6.4): public client `fieldservice-mobile`, authorization code flow with PKCE S256 enforced, one exact redirect URI `com.code101.fieldservice:/oauth2redirect`, post-logout URI `com.code101.fieldservice:/logout`; access token 300 s; refresh-token rotation; the `aud` claim contains `fieldservice-api`; roles in `realm_access.roles`.
- App sign-in call (`flutter_appauth` 13.0.0): `authorizeAndExchangeCode` with `clientId` = `OIDC_CLIENT_ID`, `redirectUrl` = `OIDC_REDIRECT_URI`, `issuer` = `OIDC_ISSUER`, `scopes: ['openid', 'profile']`, `allowInsecureConnections: true` only in debug builds (the issuer is HTTP on loopback), default external user agent (Chrome Custom Tab). Sign-out: `endSession` with `postLogoutRedirectUrl` = `OIDC_LOGOUT_URI`.
- Server `Auth__*` keys: `Auth__Issuer` is the issuer string inside tokens (`http://localhost:8180/realms/fieldservice`); `Auth__MetadataAddress` is where the API reads the discovery document from (inside Docker: `http://keycloak:8080/...`); `Auth__Audience` is `fieldservice-api`; `Auth__RequireHttpsMetadata` is `false` only because development uses HTTP (production: `true`).
- Standards: RFC 8252 (native apps: system browser, private-use scheme), RFC 7636 (PKCE), RFC 9700 (OAuth security best current practice: refresh-token rotation for public clients, exact redirect matching), OpenID Connect Core 1.0, RFC 9457 (problem details).

### 9.4 Device-side controls

| Control | Specification |
|---------|---------------|
| Token storage | `flutter_secure_storage` key `fs.tokens` (JSON). Nothing else holds tokens (R-02) |
| Database key | At first database creation generate 32 bytes with `Random.secure()`, hex-encode to 64 lower-case characters, store under `fs.db_key`, and open the database with `PRAGMA key = '<64 hex characters>'` as the first statement. In debug builds `assert` that `PRAGMA cipher;` returns a row |
| Key lost | If `fs.db_key` is missing but the database file exists (secure storage cleared), delete the file and start empty; unsynced operations are lost. This is a documented limit, written in `docs/decisions.md` |
| Device id | `fs.device_id` (UUID, created once). Survives wipe so a revoked phone stays revoked |
| Backup | `allowBackup="false"` (section 6.4): the encrypted file never restores without its Keystore-bound key |
| Cleartext | Release builds: no cleartext. Debug builds: HTTP only to `localhost` and `127.0.0.1` (network security config, section 6.4). This is the one documented exception |
| Logging | The app logs only the `FS_*` lines of section 11 and only in debug builds (`kDebugMode`); never tokens, request bodies, addresses or notes. The server logs fields `ts`, `level`, `request_id`, `method`, route template, `status`, `duration_ms`, `sub`, `device_id` and never bodies, tokens, `access_notes` or addresses |
| Wipe | Delete the database file and its `-wal`/`-shm` files, the folder `files/photos`, `fs.tokens` and `fs.db_key` (not `fs.device_id`) |
| Screen capture | Not blocked (decision: the phone is in the technician's hands; recorded as an accepted risk in `docs/decisions.md`) |

### 9.5 Required entries in `docs/decisions.md`

Write one short paragraph for each: (1) certificate pinning: not implemented; reason (rotation burden against a threat list that does not include a hostile network authority); what would change the decision (production deployment to a hostile network) and how pinning would be rotated if added; (2) screen capture left open; (3) key-lost behaviour; (4) serialised writes (advisory lock) and the capacity this implies; (5) custom-scheme redirect risk accepted, claimed https link is stretch goal 9.

### 9.6 Threats and mitigations

| Id | Threat | Mitigation | Proof |
|----|--------|-----------|-------|
| TH-1 | Lost or stolen phone | Device revoke and wipe (R-21), encrypted database (R-22), tokens in Keystore, Keycloak sessions ended with `revoke-sessions`, 5-minute access tokens | AT-21, AT-22 |
| TH-2 | Token theft from app storage or logs | Secure storage only, no logging of tokens | AT-02 |
| TH-3 | Replayed or duplicated push (retry, proxy duplicate) | `op_id` idempotency (`processed_op`) | AT-07, chaos run |
| TH-4 | Client forges fields it must not set (`assigned_to`, `version`, `status`, other users' ids) | Operation allow-list per role; unknown properties rejected; server computes versions, actors and times | AT-19, AT-26 |
| TH-5 | A technician reads or changes another technician's job, photo or history | Every query scoped by assignee or creator; `404` for foreign ids | AT-19 |
| TH-6 | Malicious upload (wrong type, oversized, path traversal, decompression tricks) | Content sniffing, size cap, SHA-256, server-generated file names, no image decoding on the server | AT-14 |
| TH-7 | Resource exhaustion (huge pushes, endless pulls, chunk floods) | Body cap, 50 operations, page cap 200, rate limits | AT-28 |
| TH-8 | Eavesdropping or tampering on the network | TLS in production (no cleartext in release builds); development HTTP only to loopback | section 6.4 manifests |
| TH-9 | Refresh token stolen and reused | Rotation with zero reuse; reuse is rejected | AT-18 |
| TH-10 | Rival app intercepts the redirect (private-use scheme) | PKCE S256: the stolen code is useless without the verifier | AT-01 |
| TH-11 | Device clock manipulation to win conflicts or reorder | No clock in any decision; versions and server time only | AT-24 |
| TH-12 | SQL injection | EF Core parameterised queries only; no string-built SQL | code review item in rubric |
| TH-13 | Default credentials | All passwords are local fakes in `.env.example` and the realm, documented as never to be reused; Keycloak `start-dev` is development only | section 6.4 |
| TH-14 | Open redirect or code injection at Keycloak | Exact redirect URI list, no wildcards | realm file |

### 9.7 OWASP API Security Top 10 (2023)

Fill the "Evidence" column in your repository (file and test name); the first two columns are fixed here.

| Item | Where it bites here | Control |
|------|---------------------|---------|
| API1 Broken Object Level Authorization | job, photo and history ids | scoping by assignee or creator, `404` otherwise (AT-19) |
| API2 Broken Authentication | tokens, revoked devices | JWT validation (9.2), device check, rotation (AT-17, AT-18, AT-21) |
| API3 Broken Object Property Level Authorization | `assigned_to`, `version`, `status` in bodies | operation allow-list; unknown properties rejected (AT-26) |
| API4 Unrestricted Resource Consumption | pushes, photos, pulls | limits and rate limits (AT-28) |
| API5 Broken Function Level Authorization | technician calling dispatcher routes | role matrix 9.1 (AT-19) |
| API6 Unrestricted Access to Sensitive Business Flows | mass device registration, completing jobs without visits | 3 devices per technician, 10 registrations per hour, state machine, audit events (AT-26, AT-27) |
| API7 Server Side Request Forgery | none: the API never fetches a user-supplied URL | no such feature exists |
| API8 Security Misconfiguration | Keycloak and Postgres defaults, verbose errors | secrets from the environment, generic `internal-error`, `AllowedHosts`, hardened container (section 6.4) |
| API9 Improper Inventory Management | old app builds | `X-App-Build` gate (AT-29) |
| API10 Unsafe Consumption of APIs | trusting client checksums, trusting Keycloak claims | server-side SHA-256, validated claims (AT-14) |

### 9.8 Mobile checklist (OWASP MASVS groups)

Fill the "Evidence" column with a file, test or command output.

| MASVS group | Requirement for this app | Evidence to collect |
|-------------|--------------------------|---------------------|
| MASVS-STORAGE | no sensitive data in plain text on the device | AT-02, AT-22 output |
| MASVS-CRYPTO | random database key from a secure source, no hard-coded keys | code location of key creation; `git grep` result |
| MASVS-AUTH | PKCE in the system browser, rotation, local sign-out wipes | AT-01, AT-18, sign-out demo |
| MASVS-NETWORK | no cleartext in release; debug exception is loopback only | the three manifest files of 6.4 |
| MASVS-PLATFORM | no exported components other than the launcher activity; no custom permissions | the manifest shown by Android Studio **Build > Analyze APK...** on `app/build/app/outputs/flutter-apk/app-debug.apk` |
| MASVS-CODE | dependencies pinned, no known-vulnerable pins | `pubspec.lock` committed; `flutter pub outdated` output |
| MASVS-PRIVACY | no personal data in logs; no analytics SDK | log review (11.2 step for N-07) |

## 10. Sprint plan

Total 112 hours. Each week builds only on earlier weeks. "Exit criteria" are runnable; a week is done when all of them pass. Keep your work in the repository of section 6.3 and commit at the end of each week.

| Week | Hours | Phase | Requirements finished | Exit criteria |
|------|-------|-------|-----------------------|---------------|
| 1 | 16 | Walking skeleton and login | R-01, R-02, R-25, R-19 (base), R-23 (base), N-07 (base) | steps in 10.1 |
| 2 | 14 | Local database and pull sync | R-03, R-04, R-05, R-22, R-30, N-01 (first measurement) | 10.2 |
| 3 | 16 | Offline writes and the outbox | R-06, R-07, R-08, R-16, R-24, R-27, N-02 (first run), N-03 | 10.3 |
| 4 | 14 | Conflicts and dispatch | R-09, R-10, R-11, R-20, R-26 | 10.4 |
| 5 | 14 | Photos | R-12, R-13, R-14, N-04 (first measurement) | 10.5 |
| 6 | 14 | Background sync and tokens | R-15, R-17, R-18, N-05 | 10.6 |
| 7 | 12 | Hardening | R-19 (full), R-21, R-23 (full), R-28, R-29, N-07 (full) | 10.7 |
| 8 | 12 | Chaos, measurements, demo | N-02, N-03, N-04, N-06, N-08 (final), review of every R and AT | 10.8 |

Slip rule: if a week slips, you may shrink week 5's upload to single requests per photo only if `HEAD`, the offset check and the checksum verification stay (cut nothing from R-14), and you may show R-18 (Should) only through the AT-18 script. Never cut R-06, R-07, R-09, R-17 or R-19.

### 10.1 Week 1: walking skeleton and login (16 h)

Hours: tools and emulator 4, infrastructure files 3, API skeleton 5, `dispatcher.py token`/`api` 1, Flutter skeleton and login 3.

1. Do sections 6.1 and 6.2 completely. Check: every check command of 6.1 prints the expected output; `adb devices` lists the emulator.
2. Create the repository folders (6.3) and the files `.gitignore`, `.env.example`, `global.json`, `db/init-test-db.sql`, `docker-compose.yml`, `Dockerfile`, `.dockerignore`, `keycloak/realm-fieldservice.json` exactly as in 6.4. Run `Copy-Item .env.example .env` (macOS/Linux `cp .env.example .env`). Run `git add -A` then `git status --short`: `.env` must not be listed. Commit: `git commit -m "Infrastructure files"`.
3. Start the infrastructure: `docker compose up -d --wait db keycloak` and run steps 3, 4 and 6 of 6.5.
4. Scaffold the .NET solution (repository root):
   ```text
   dotnet new sln -n FieldService
   dotnet new web --framework net11.0 -n FieldService.Api -o src/FieldService.Api
   dotnet new tool-manifest
   dotnet tool install dotnet-ef --version 11.0.0
   ```
   Then replace the generated `src/FieldService.Api/FieldService.Api.csproj` and `appsettings.json` with the versions of 6.4, create the folder `tests/FieldService.Api.Tests` with its csproj from 6.4 and a file `SmokeTests.cs` containing one `[Fact]` that starts the API with `WebApplicationFactory<Program>` and expects `GET /health` to answer 200. Add both projects: `dotnet sln add src/FieldService.Api tests/FieldService.Api.Tests`. Check: `dotnet build` prints `Build succeeded.` and `0 Error(s)`.
5. Implement the API for this week, following sections 7.1, 7.3, 8 and 9 (folders as in 6.3):
   - Entities and `DbContext` for `technician`, `site`, `job`, `checklist_item`, `job_event` with every column, key, check constraint and index of 7.1 for those tables, and the sequence `change_seq_seq`. Create the migration. `dotnet ef` needs a connection string (the design-time context is built from configuration): in the same terminal run `$env:ConnectionStrings__Default = $env:TEST_CONNECTION` (macOS/Linux: `export ConnectionStrings__Default="$TEST_CONNECTION"`), then `dotnet ef migrations add InitialCreate --project src/FieldService.Api` (typical last line: `Done. To undo this action, use 'ef migrations remove'`; the command does not connect to the database).
   - Startup: `Database.MigrateAsync()`, then the seeder of 7.3 (profile `demo`; `perf` is added in week 2), writing through one method `CreateJob` that already takes the advisory lock and sets `change_seq`.
   - JWT validation, role claims, fallback policy, exception handler, problem details for `401`, `403`, `404`, `422`, `500` (slugs of 8.2), `X-Request-Id`, `GET /health` (9.2, 8.5).
   - `GET /api/v1/jobs` (`listJobs`) with the role scoping of 9.1 and the response shape of 8.5.
6. Write `scripts/dispatcher.py` with the commands `token` and `api` (specification in 11.3). Check: `python scripts/dispatcher.py token --user marta` prints a JWT (three parts separated by dots, starting `eyJ`).
7. Build and start everything: `docker compose up -d --build --wait` (the first build downloads images and takes several minutes). Then run step 5 of 6.5 (`{"status":"ok"}`). Check the jobs:
   - `python scripts/dispatcher.py api GET /api/v1/jobs --user marta` prints `HTTP 200` and a JSON object whose `items` has 20 entries, every `assigned_to` equal to `f04d0000-0000-4000-8000-000000000001`.
   - `--user tom` returns 20 other jobs; `--user ellen` returns 60 (add `?limit=200`); `curl.exe -s -o NUL -w "%{http_code}" http://localhost:8140/api/v1/jobs` prints `401`.
8. Create the Flutter project from the repository root: `flutter create --platforms=android --org com.code101 --project-name fieldservice --empty --no-pub app`. Then replace `app/pubspec.yaml` with 6.4, create `app/config/dev.json`, make the Android edits of 6.4, and run in `app`: `flutter pub get` (last line `Got dependencies!`) and `flutter analyze` (`No issues found!`).
9. Implement in the app (folders as in 6.3): the secure token store (`fs.tokens`), the Auth module (section 9.3: sign-in, sign-out), a minimal API client with `GET /api/v1/jobs`, `LoginScreen` and a temporary online-only `JobListScreen` that lists titles from the API. This temporary list is replaced in week 2 (R-04). Start the emulator, run `adb reverse tcp:8140 tcp:8140` and `adb reverse tcp:8180 tcp:8180`, then in `app`: `flutter run --dart-define-from-file=config/dev.json -d emulator-5554`.
10. Exit checks: (a) in the app tap **Sign in**, Chrome opens the Keycloak page, sign in as `marta` / `marta-local-fake`, the list shows 20 jobs; (b) AT-01 curl and AT-02 commands pass; (c) `curl.exe -s http://localhost:8140/health` prints `{"status":"ok"}`; (d) `dotnet test` passes; (e) cleanup of 6.6 and its proof commands; then start again with `docker compose up -d --build --wait` and confirm (c) to prove R-25 from a clean state; (f) `git grep -n -i -e password -e secret` lists only `.env.example`, the realm file, `docker-compose.yml` variable references and this week's script defaults.

### 10.2 Week 2: local database and pull sync (14 h)

Hours: server 5, app database and encryption 5, pull in the sync engine 3, tests 1.

1. Server: migration `AddSync` adding `reading`, `job_note`, `job_tombstone`, `sync_meta` (insert the row `tombstone_floor` = 0), `device` with their indexes (7.1); job snapshots (8.5) now include readings and notes (and `photos` as an empty list until week 5); `registerDevice`, the device check and the app-build gate (9.2); `pullChanges` exactly as 8.3 and 8.5; the tombstone purge service; seeder profile `perf` (7.3).
2. Server tests (xUnit): AT-05 (3 cases), AT-30 server cases (cursor 100 below floor 500 gives 410; cursor 0 returns all).
3. App: the drift database (7.2) opened encrypted (9.4), repositories exposing streams, `JobListScreen` and `JobDetailScreen` reading only from repositories (R-04; replace the week-1 list), the Sync engine with steps 1, 2, 3, 5, 7 of 8.6, full resync (8.3), the `FS_METRIC cold_start_ms` and `FS_METRIC pull_total_ms` lines (11.2).
4. App tests: AT-04 (2), AT-03 widget test, AT-05 app case, AT-30 app case.
5. Exit checks: `dotnet test` and `flutter test` green; with `SEED_PROFILE=perf` (change `.env`, run `docker compose down -v` and `docker compose up -d --build --wait`) sign in as Marta, wait for the pull to finish, turn airplane mode on (`adb shell cmd connectivity airplane-mode enable`; fallback: swipe down on the emulator and tap the Airplane mode tile), force-stop and reopen: the **Open** list shows 519 jobs and `FS_METRIC cold_start_ms` is below 2000; the AT-22 commands give `file is not a database`.

### 10.3 Week 3: offline writes and the outbox (16 h)

Hours: server 6, app 6, kill test and replay test 3, sync screen 1.

1. Server: migration `AddOperations` adding `processed_op` (7.1); `pushOperations` with the evaluation order of 8.4 for `job.start`, `job.complete`, `checklist.set`, `reading.add`, `note.add` (conflict, handover and photo/dispatcher parts come later; steps 3, 4 and 6 are written now so they only gain cases); `listJobEvents`.
2. App: repository write methods that write the local change and the outbox row in one transaction; push step 4 of 8.6 with the results table and backoff; `SyncScreen`; problem-to-message mapping (R-23, 8.2); the debug driver `burst` (11.3).
3. Scripts: `scripts/kill_test.py` and the `dispatcher.py` command `show-job` (11.3). Server test: the N-03 replay test (11.2).
4. Tests: AT-06 (3), AT-07 (2), AT-08 (3), AT-16 (1), AT-23 (3 cases for the slugs that exist now), AT-24 (2), AT-27 (2).
5. Exit checks: all tests green; 100-kill run `python scripts/kill_test.py --runs 100` ends with `PASSED 100/100`; the replay test passes; in airplane mode tick 3 items on a job, force-stop, reopen: the ticks and `3 waiting` are there; reconnect and press **Sync now**: `0 waiting` and `python scripts/dispatcher.py show-job --job <id> --user jonas` shows the ticks once.

### 10.4 Week 4: conflicts and dispatch (14 h)

Hours: server 6, app 5, scripts 1.5, tests 1.5.

1. Server: migration `AddConflicts` adding `conflict_record`; steps 4 to 6 of 8.4 in full (handover rule, status conflict, `access_notes` conflict), `job.set_access_notes`, `conflict.resolve`, the `blocked` rule, `createJob`, `updateJob`, `reassignJob`, `cancelJob` with `If-Match`, `listConflicts`, `listTechnicians`.
2. App: overlay rule (7.2), **Edit** of `access_notes`, `ConflictScreen`, conflict badges, the discard flow (8.6 state table).
3. Scripts: `dispatcher.py` commands `job-events`, `create-job`, `edit-notes`, `reschedule`, `reassign`, `cancel`, `list-conflicts` (11.3).
4. Tests: AT-09 (3), AT-10 (8), AT-11 (3), AT-20 (2), AT-26 (5); extend the AT-27 tests with the dispatcher events.
5. Exit checks: tests green; demo steps 5 to 10 of 11.1 work with the photo parts skipped (photos arrive in week 5); clock check for R-24: in the emulator open **Settings > System > Date & time**, switch off **Set time automatically**, set the clock 3 hours ahead, repeat a conflict (demo steps 5 to 10): the outcome is identical; switch **Set time automatically** back on.

### 10.5 Week 5: photos (14 h)

Hours: server 5, app 7, tests 2.

1. Server: migration `AddPhotos` adding `photo`; `photo.register`, `headPhotoContent`, `patchPhotoContent`, `getPhotoContent` and the verification of 8.7; photo events.
2. App: capture (system camera), compression (8.7), photo store, `photo.register` operation, upload step 6 of 8.6, per-photo progress on `JobDetailScreen`, the `FS_METRIC photos_uploaded` line (11.2), setting **Upload photos on mobile data**.
3. Tests: AT-12 (2), AT-13 (3), AT-14 (4).
4. Exit checks: tests green; take 8 photos offline on one job, reconnect: all 8 become `uploaded`, `docker compose exec api ls /data/photos/<job id>` lists 8 files; the ninth **Add photo** is disabled; `python scripts/dispatcher.py api GET /api/v1/jobs/<job id> --user ellen` lists 8 photos with status `uploaded`; interrupt an upload by switching airplane mode on mid-way and off again: it completes and the file count stays 8.

### 10.6 Week 6: background sync and tokens (14 h)

Hours: WorkManager 4, token refresh 4, sign-in flows 3, tests and demo 3.

1. App: the Background scheduler (8.8) and its wrapper interface; the connectivity trigger; token refresh and `signed_out` state (8.6.1), sign-in-again flow with `owner_sub`, sign-out dialog; `FS_AUTH` debug lines (`FS_AUTH refresh_ok`, `FS_AUTH refresh_invalid_grant`, never tokens).
2. Tests: AT-15 (2), AT-17 (3).
3. Scripts: `dispatcher.py revoke-sessions`; the AT-18 commands (11.3).
4. Exit checks: tests green; demo steps 11 to 14 of 11.1 pass; record the observed times in `docs/as-built.md`.

### 10.7 Week 7: hardening (12 h)

Hours: revoke and wipe 4, limits and gates 3, security tests 2, OWASP and MASVS evidence 2, log review 1.

1. Server: `revokeDevice`, `listDevices`, the `dispatcher.py` commands `list-devices` and `revoke-device` (11.3), rate limiter policies, body limits mapping to the problems of 8.2, minimum-build gate configuration check, generic `internal-error`.
2. App: `RevokedScreen` and the wipe (9.4), the full problem-to-message table.
3. Tests: AT-19 (6), AT-21 (2), AT-23 (complete the 3 cases), AT-28 (4), AT-29 (2).
4. Evidence: complete the tables of 9.7 and 9.8 in `docs/security.md`; write `docs/decisions.md` (9.5); log review: run the whole demo, then `docker compose logs api` and `adb logcat -d` and confirm no token, no `access_notes`, no address appears.
5. Exit checks: tests green; demo steps 15 and 16 pass; `git grep` check of N-07 passes.

### 10.8 Week 8: chaos, measurements, demo (12 h)

Hours: chaos proxy 3, chaos run 2, tests to the minimum counts 2, measurements 2, documents 2, demo rehearsal 1.

1. Scripts: `scripts/chaos_proxy.py`, the debug driver `chaos` and `config/chaos.json` (11.3, 11.4).
2. Run: the chaos scenario (11.4), N-01, N-02 (100 kills again on the final build), N-03, N-04, N-08 (11.2). Record every number in `docs/as-built.md`.
3. Tests: bring every AT to its minimum case count (section 4.2; 75 cases in total).
4. Documents: `README.md` (what it is, prerequisites, run steps from section 6, ports, smoke test, cleanup), `docs/as-built.md` (deviations from this TDD with reasons, measured numbers, platform limits observed), copy of `diagrams/` into `docs/diagrams/` updated to what you built.
5. Demo rehearsal: run section 11.1 end to end twice; the steps without waits take under 12 minutes.
6. Exit checks: `dotnet test` and `flutter test` green with at least 75 cases; chaos run passes; cleanup proof.

## 11. Verification

### 11.1 Demo script

Use a clean state (step 1). Steps 12 and 13 contain waits (up to 15 and 6 minutes): start the wait, continue with other steps, come back. Without those waits the script takes under 12 minutes. Commands run in the repository root unless stated; Windows uses `curl.exe` and `findstr`, macOS/Linux use `curl` and `grep`.

| Step | Do exactly | Expected result |
|------|-----------|-----------------|
| 1 | `docker compose down -v --remove-orphans --rmi local`; `Copy-Item .env.example .env` (if missing); `docker compose up -d --build --wait`; `curl.exe -s http://localhost:8140/health`; start the emulator; `adb reverse tcp:8140 tcp:8140`; `adb reverse tcp:8180 tcp:8180`; in `app`: `flutter run --dart-define-from-file=config/dev.json -d emulator-5554` | health prints `{"status":"ok"}` within 90 s of the `up` command; the app starts on the login screen |
| 2 | `python scripts/dispatcher.py api GET "/api/v1/jobs?limit=200" --user ellen` | `HTTP 200`, 60 items |
| 3 | Run the AT-01 curl command. In the app tap **Sign in**; in Chrome enter `marta` / `marta-local-fake`. Then run AT-02 (`adb shell run-as com.code101.fieldservice grep -r -l "eyJ" .`; `adb logcat -d \| findstr eyJ`) | curl: status not `200`; Chrome shows the Keycloak page and returns to the app; the **Open** tab shows 19 jobs; AT-02 commands print nothing |
| 4 | Tap **Sync now** once (the sync screen says `0 waiting`). `adb shell cmd connectivity airplane-mode enable`. `adb logcat -c`; `adb shell am force-stop com.code101.fieldservice`; `adb shell monkey -p com.code101.fieldservice -c android.intent.category.LAUNCHER 1`; `adb logcat -d -s flutter` | the list still shows 19 open jobs; a line `FS_METRIC cold_start_ms=` with a number below 2000 |
| 5 | Offline. Open `Valve replacement - Site 04 Depot`. Tap **Start job**; tick items 1, 2, 3; **Add reading**: Pressure, `412.500`, **Save**; **Add note**: `Caretaker has the key.`; **Add photo** three times (emulator camera: tap the shutter, then the check mark). Go back and open `Meter inspection - Site 05 Basement`: tick item 1 | job 04 shows status `in_progress`; the sync screen says `10 waiting` (job 04: 1 start, 3 ticks, 1 reading, 1 note, 3 photo registrations; job 05: 1 tick); the photos show `pending` |
| 6 | Open job 04, **Edit** access notes, type `Gate code 4412`, **Save** | sync screen: `11 waiting` |
| 7 | While the phone is still offline run: `python scripts/dispatcher.py edit-notes --job 10b00000-0000-4000-8000-000000000104 --text "Ask for caretaker" --user jonas` then `python scripts/dispatcher.py reassign --job 10b00000-0000-4000-8000-000000000105 --to tom --user jonas` | each prints `HTTP 200` and `version 2` |
| 8 | `adb shell cmd connectivity airplane-mode disable`; open the sync screen; tap **Sync now**; wait up to 60 s | `1 waiting` (the access notes conflict); job 04 has the `Conflict` badge; the three photos reach `uploaded`; job 05 disappears from the **Open** list |
| 9 | `python scripts/dispatcher.py show-job --job 10b00000-0000-4000-8000-000000000104 --user jonas`; `python scripts/dispatcher.py list-conflicts --user jonas`; `docker compose exec db psql -U fieldservice -d fieldservice -c "select status, count(*) from processed_op group by status order by status"`; `docker compose exec api ls /data/photos/10b00000-0000-4000-8000-000000000104` | job: status `in_progress`, 3 checklist items done, 1 reading, 1 note, 3 photos `uploaded`, `access_notes` `Ask for caretaker`; one open conflict on `access_notes`; query: `applied 10`, `conflict 1`; 3 files |
| 10 | Open job 04, tap the conflict badge: the screen shows Mine `Gate code 4412` and Server `Ask for caretaker`. Tap **Keep mine**, then **Sync now**. Run `show-job` and `python scripts/dispatcher.py job-events --job 10b00000-0000-4000-8000-000000000104 --user jonas` again | `0 waiting`; `access_notes` is `Gate code 4412`; the last event is `conflict.resolved` and its `detail` holds both values |
| 11 | In **Settings** leave **Upload photos on mobile data** off. `adb shell cmd connectivity airplane-mode enable`, add one photo, `adb shell cmd connectivity airplane-mode disable`, then `adb shell svc wifi disable` (the emulator keeps mobile data), tap **Sync now**; then switch the setting on and tap **Sync now**; finally `adb shell svc wifi enable` | with the setting off the photo stays `pending` while the other operations sync; with it on the photo becomes `uploaded` |
| 12 | `adb shell cmd connectivity airplane-mode enable`; add a reading; press the Home button (app in background); `adb shell cmd connectivity airplane-mode disable`; wait up to 15 minutes without opening the app; then open it and the sync screen | `0 waiting` and a last success time later than the reading time (the background task ran) |
| 13 | Airplane mode on; wait 6 minutes (the access token lives 300 s); add a note; airplane mode off; tap **Sync now**; `adb logcat -d -s flutter` | `0 waiting`; the log contains exactly one new `FS_AUTH refresh_ok` |
| 14 | Airplane mode on; add a note; `python scripts/dispatcher.py revoke-sessions --user marta`; airplane mode off; tap **Sync now** | the login screen appears; the sync screen (after sign-in as `marta` / `marta-local-fake`) first shows `1 waiting`, then `0 waiting` |
| 15 | AT-22 commands (11.3) | `sqlite3.DatabaseError: file is not a database` |
| 16 | `python scripts/dispatcher.py list-devices --user priya` (copy Marta's `device_id`); airplane mode on; add a note; `python scripts/dispatcher.py revoke-device --device <device_id> --user priya`; airplane mode off; tap **Sync now**; on the revoked screen tap **Wipe now**; `adb shell run-as com.code101.fieldservice ls files` | the revoked screen shows `This phone was revoked by the office.` and `1 unsynced changes will be lost.`; after **Wipe now** the listing has no `field_service.sqlite` |
| 17 | `dotnet test` in the repository root; `flutter test` in `app` | both end green; case counts total at least 75 |
| 18 | `docker compose down -v --remove-orphans --rmi local` and the four proof commands of 6.6 | each proof command prints only its header line |

### 11.2 Measuring the non-functional requirements

Emulator profile for all measurements: the `P04_Pixel8_API36` device of 6.2 (4 cores, 2048 MB RAM), a debug build, nothing else running on the emulator. `FS_METRIC` lines are printed with `debugPrint` in debug builds and read with `adb logcat -d -s flutter` (Windows: add `| findstr FS_METRIC`; macOS/Linux: `| grep FS_METRIC`).

| Id | Method | Data | Pass |
|----|--------|------|------|
| N-01 | Start `SEED_PROFILE=perf`, sign in as Marta, let the pull finish (519 open jobs). Airplane mode on. Repeat 5 times: `adb logcat -c`, `adb shell am force-stop com.code101.fieldservice`, launch with `adb shell monkey -p com.code101.fieldservice -c android.intent.category.LAUNCHER 1`, wait 5 s, read `FS_METRIC cold_start_ms=<n>`. `cold_start_ms` is the time from the first line of `main()` to the first frame that contains at least one job card, measured with a `Stopwatch` | 5 runs, 519 jobs | median below 2000 |
| N-02 | `python scripts/kill_test.py --runs 100` (11.3) | 100 kills | output ends `PASSED 100/100` |
| N-03 | xUnit test `ReplayTests.Replaying_200_operations_twice_changes_nothing`: with the seed `20261208` generate 200 operations over Marta's 19 open demo jobs (45% `checklist.set` on a random item and random `done`, 25% `reading.add`, 25% `note.add`, 5% `job.start` (on an `in_progress` job it is an `applied` no-op); every reading value inside the range of 8.4; op ids derived from the same generator; `base_version` = the job's current version at generation), push them in batches of 50, compute the state hash, push all 200 again, compute it again | 200 operations | second pass: 200 `duplicate`; hash identical. The state hash is SHA-256 over the `getJob` JSON of the 19 jobs ordered by id with `updated_at` removed |
| N-04 | `python scripts/chaos_proxy.py --listen-port 8141 --upstream-port 8140 --bandwidth-kbps 2000 --drop-before-pct 0 --drop-after-pct 0 --delay-pct 0 --duplicate-pct 0 --reorder-pct 0`; `adb reverse tcp:8141 tcp:8141`; run the app with `config/chaos.json` (11.4); take 8 photos offline on one job, go online, tap **Sync now**; the app prints `FS_METRIC photos_uploaded count=8 elapsed_ms=<n>`, measured from the first photo `HEAD` of the run to the final `200` | 8 photos, each at most 1,200,000 bytes | `elapsed_ms` below 60000 |
| N-05 | AT-15 test, plus demo step 11 | | both pass |
| N-06 | `dotnet test` (summary line `total:`) and `flutter test` (last line `All tests passed!`); add both counts | | total at least 30 (the target of 75 is in section 4.2) |
| N-07 | `git ls-files .env` prints nothing; `git grep -n -i -e password -e secret` lists only: `.env.example`, `docker-compose.yml` (variable names), `keycloak/realm-fieldservice.json` (local fake users, the `fieldservice-scripts` description), `scripts/dispatcher.py` (default fake passwords), `README.md` and `docs/` | | no other hit |
| N-08 | `python scripts/chaos_proxy.py --bandwidth-kbps 1000` with all `*-pct` options set to 0 (as for N-04), `SEED_PROFILE=perf`, fresh install signed in as Marta with `config/chaos.json`; the first pull (cursor 0, 519 jobs) prints `FS_METRIC pull_total_ms=<n>`, measured from the first pull request to the commit of the last page | 519 jobs, `limit=100` | `pull_total_ms` below 15000 |

### 11.3 Scripts (specification)

All scripts are Python 3.12 using only the standard library, in `scripts/`.

**`scripts/dispatcher.py`**. Environment (all optional): `API_BASE_URL` (default `http://localhost:8140`), `KEYCLOAK_URL` (default `http://localhost:8180`), `KEYCLOAK_ADMIN` (default `kcadmin`), `KEYCLOAK_ADMIN_PASSWORD` (default `kcadmin_local_only`). The password of a realm user is `<username>-local-fake`. Tokens come from `POST {KEYCLOAK_URL}/realms/fieldservice/protocol/openid-connect/token` with `grant_type=password`, `client_id=fieldservice-scripts`, `scope=openid`. Every command prints the first line `HTTP <status>`, then the response body as indented JSON (or `version <n>` for writes), and exits 0 when the status is below 400, else 1. Usernames map to ids `f04d0000-0000-4000-8000-00000000000<n>` for marta 1, tom 2, aisha 3.

| Command | Arguments | Calls |
|---------|-----------|-------|
| `token` | `--user U` | prints only the access token, no `HTTP` line |
| `api` | `METHOD PATH --user U [--body JSON] [--header "Name: value"]...` | any API request with the user's token |
| `show-job` | `--job ID --user U` | `GET /api/v1/jobs/{ID}` |
| `job-events` | `--job ID --user U` | `GET /api/v1/jobs/{ID}/events` |
| `create-job` | `--site N --type T --to USERNAME --start ISO --duration M --title TEXT` (`--user` default `jonas`) | `POST /api/v1/jobs` with `site_id` of seed site `N` |
| `edit-notes` | `--job ID --text TEXT` (default user `jonas`) | `GET` the job for its `ETag`, then `PATCH` with `If-Match` and `{ "access_notes": TEXT }` |
| `reschedule` | `--job ID --start ISO --duration M` (default `jonas`) | `GET` then `PATCH` with `scheduled_start`, `duration_minutes` |
| `reassign` | `--job ID --to USERNAME` (default `jonas`) | `GET` then `POST /reassign` |
| `cancel` | `--job ID --reason TEXT` (default `jonas`) | `GET` then `POST /cancel` |
| `list-conflicts` | `[--status open]` (default `jonas`) | `GET /api/v1/conflicts` |
| `list-devices` | `[--technician USERNAME]` (default `priya`) | `GET /api/v1/devices` |
| `revoke-device` | `--device ID` (default `priya`) | `POST /api/v1/devices/{ID}/revoke` |
| `revoke-sessions` | `--user USERNAME` | admin token: `POST {KEYCLOAK_URL}/realms/master/protocol/openid-connect/token` with `grant_type=password`, `client_id=admin-cli`, the admin credentials; find the user id: `GET {KEYCLOAK_URL}/admin/realms/fieldservice/users?username=USERNAME&exact=true`; then `POST {KEYCLOAK_URL}/admin/realms/fieldservice/users/{id}/logout`; prints `HTTP 204` |

**AT-18 commands (refresh-token reuse)**
- Windows PowerShell:
  ```text
  $r = curl.exe -s -X POST http://localhost:8180/realms/fieldservice/protocol/openid-connect/token -d grant_type=password -d client_id=fieldservice-scripts -d username=marta -d password=marta-local-fake -d scope=openid | ConvertFrom-Json
  curl.exe -s -X POST http://localhost:8180/realms/fieldservice/protocol/openid-connect/token -d grant_type=refresh_token -d client_id=fieldservice-scripts -d refresh_token=$($r.refresh_token)
  curl.exe -s -w "`n%{http_code}`n" -X POST http://localhost:8180/realms/fieldservice/protocol/openid-connect/token -d grant_type=refresh_token -d client_id=fieldservice-scripts -d refresh_token=$($r.refresh_token)
  ```
- macOS/Linux:
  ```text
  RT=$(curl -s -X POST http://localhost:8180/realms/fieldservice/protocol/openid-connect/token -d grant_type=password -d client_id=fieldservice-scripts -d username=marta -d password=marta-local-fake -d scope=openid | python3 -c "import sys,json;print(json.load(sys.stdin)['refresh_token'])")
  curl -s -X POST http://localhost:8180/realms/fieldservice/protocol/openid-connect/token -d grant_type=refresh_token -d client_id=fieldservice-scripts -d refresh_token=$RT
  curl -s -w "\n%{http_code}\n" -X POST http://localhost:8180/realms/fieldservice/protocol/openid-connect/token -d grant_type=refresh_token -d client_id=fieldservice-scripts -d refresh_token=$RT
  ```
  Expected: the first refresh prints JSON with a new `access_token`; the second prints JSON with `"error":"invalid_grant"` and then `400`.

**AT-22 commands (database file is unreadable)**
- Windows: `cmd /c "adb exec-out run-as com.code101.fieldservice cat files/field_service.sqlite > field_service.sqlite"` then `python -c "import sqlite3; sqlite3.connect('field_service.sqlite').execute('select name from sqlite_master')"`.
- macOS/Linux: `adb exec-out run-as com.code101.fieldservice cat files/field_service.sqlite > field_service.sqlite` then the same `python3 -c` command.
- Expected: the Python command ends with `sqlite3.DatabaseError: file is not a database`. Delete the copied file afterwards.

**`scripts/kill_test.py`** (N-02). Arguments: `--runs` (default 100), `--package` (default `com.code101.fieldservice`), `--seed` (default 20261208). Preconditions: a debug build installed with the define file `config/burst.json` (a copy of `dev.json` with `"DEBUG_DRIVER": "burst"`; run `flutter run --dart-define-from-file=config/burst.json -d emulator-5554` once, then stop it), signed in once, the job list synced. Procedure: enable airplane mode (`adb shell cmd connectivity airplane-mode enable`); then for each run `i` from 1 to `--runs`: clear logcat (`adb logcat -c`), start the app (`adb shell monkey -p <package> -c android.intent.category.LAUNCHER 1`), wait up to 30 s for the line `FS_BURST start count=<c>` (`c` = number of rows in `outbox_op` after the database opened) from `adb logcat -d -s flutter`; wait a random time in milliseconds drawn from `random.Random(seed + i).randint(300, 3000)`; run `adb shell am force-stop <package>`; read the highest `n` of the lines `FS_BURST committed n=<n>` (0 if none) printed in this run. After the last run start the app once more and read its `FS_BURST start count=<c_last>`. Run `i` passes when the next run's start count minus this run's start count is `n` or `n + 1` (a kill during a transaction may or may not have committed it). Output: one line per run `run <i> committed=<n> before=<c> after=<c2> OK` (or `LOST`), then `PASSED 100/100` (or `FAILED <k>/100`); exit code 0 only when all pass.
The debug driver `burst` (in the app, honoured only when `kDebugMode` is true and `DEBUG_DRIVER` is `burst`): after the database opens it prints `FS_BURST start count=<c>` (`c` = `select count(*) from outbox_op`) and, when a signed-in session and at least one open job exist, calls the real repository method `setChecklistItem(itemId, !currentDone)` in a loop over the items of the first open job, every 20 ms, printing `FS_BURST committed n=<n>` (n counts from 1 in this process) only after the call's transaction committed.

**`scripts/chaos_proxy.py`** (N-04, N-08, chaos run). HTTP/1.1 reverse proxy on `127.0.0.1:<listen-port>` forwarding to `127.0.0.1:<upstream-port>`; every response carries `Connection: close`; paths not starting with `/api/v1/` pass untouched. Options and defaults: `--listen-port 8141`, `--upstream-port 8140`, `--seed 20261208`, `--drop-before-pct 10`, `--drop-after-pct 10`, `--delay-pct 10`, `--delay-ms-min 3000`, `--delay-ms-max 8000`, `--duplicate-pct 5`, `--reorder-pct 5`, `--bandwidth-kbps 0` (0 = unlimited). For every `/api/v1/` request draw `x = rng.random() * 100` from `random.Random(seed)` (draws happen in arrival order) and take the first band that contains it, bands laid end to end in this order with the given widths: `drop-before` (close the client connection without forwarding), `drop-after` (forward, read the whole upstream response, then close the client connection without answering), `duplicate` (forward the request twice, answer with the second response), `delay` (sleep a uniform random time between the min and max before forwarding), `reorder` (hold the request 2000 ms before forwarding so later requests overtake it); otherwise pass through. `--bandwidth-kbps K` limits request and response transfer to K kilobits per second per connection by sleeping between 4,096-byte writes. For each request it prints `<n> <METHOD> <path> <action>` with `action` one of `pass`, `drop-before`, `drop-after`, `duplicate`, `delay`, `reorder`.

### 11.4 Chaos run

1. Create `app/config/chaos.json`: the content of `dev.json` with `"API_BASE_URL": "http://localhost:8141"` and `"DEBUG_DRIVER": "chaos"`.
2. Clean start: `docker compose down -v --remove-orphans --rmi local`, set `SEED_PROFILE=perf` in `.env`, `docker compose up -d --build --wait`.
3. `python scripts/chaos_proxy.py` (defaults) in one terminal; `adb reverse tcp:8141 tcp:8141`; in `app`: `flutter run --dart-define-from-file=config/chaos.json -d emulator-5554`; sign in as Marta, wait for the first pull.
4. The `chaos` driver (debug only) creates exactly 200 operations through the real repository methods, on the first 20 jobs of Marta's **Open** list (the 19 open demo jobs and the first perf job, because the list is ordered by `scheduled_start`), 10 per job in this order: `job.start`; `checklist.set` item 1 true; item 2 true; item 3 true; `reading.add` `meter_volume` value `100.000 + j` (j = job index 0 to 19, formatted with 3 decimals); `reading.add` `pressure` value `400.000 + j`; `note.add` `Chaos note A {j}`; `note.add` `Chaos note B {j}`; `checklist.set` item 1 false; `checklist.set` item 1 true. It prints `FS_CHAOS created=200` once.
5. Pass criteria, checked within 10 minutes of that line (run each query with `docker compose exec db psql -U fieldservice -d fieldservice -t -c "<query>"`): the sync screen shows `0 waiting` and

   | Query | Must print |
   |-------|------------|
   | `select count(*) from processed_op where status = 'applied'` | `200` |
   | `select count(*) from reading` | `40` |
   | `select count(*) from job_note` | `40` |
   | `select count(*) from job where status = 'in_progress' and assigned_to = 'f04d0000-0000-4000-8000-000000000001'` | `20` |
   | `select count(*) from checklist_item ci join job j on j.id = ci.job_id where j.assigned_to = 'f04d0000-0000-4000-8000-000000000001' and j.status = 'in_progress' and ci.position <= 3 and ci.done` | `60` |

   (Applied no-ops count as `applied`: the three seeded in-progress jobs already had `job.start` and items 1 and 2 done.) Any other number is a lost or duplicated operation.
6. Stop the proxy with Ctrl+C; keep its output for the evidence.

### 11.5 Test data

| Data | Size and distribution | Seed or source |
|------|----------------------|----------------|
| Demo seed | 3 technicians, 20 sites, 60 jobs (7.3) | deterministic from the rules and the run date |
| Perf seed | demo plus 500 jobs for Marta (7.3) | deterministic |
| Replay operations | 200 operations, distribution in N-03 | `Random(20261208)` |
| Kill test | 100 runs, kill delays 300 to 3000 ms | `Random(20261208 + i)` |
| Chaos proxy | 40% of requests disturbed, bands in 11.3 | `Random(20261208)` |
| Photo fixture (AT-12) | one generated 4032 x 3024 image of random noise pixels (the test creates it with the `image` package, seed 20261208), more than 4,000,000 bytes as JPEG at quality 95 | generated at test time, not committed |

## 12. Traceability matrix

Every row is filled: requirement, user story, API operation or screen, data entities, acceptance test, sprint week in which it is finished.

| Req | Story | Operation or screen | Data entities | AT | Week |
|-----|-------|---------------------|---------------|----|------|
| R-01 | US-7 | `LoginScreen`, Keycloak client `fieldservice-mobile` | none (Keycloak realm) | AT-01 | 1 |
| R-02 | US-7 | Auth module, secure storage keys `fs.tokens`, `fs.db_key`, `fs.device_id` | none | AT-02 | 1 |
| R-03 | US-1 | `JobListScreen`, `JobDetailScreen` | `local_job`, `local_checklist_item`, `local_reading`, `local_note`, `local_photo` | AT-03 | 2 |
| R-04 | US-1 | all screens, repositories | `local_*` | AT-04 | 2 |
| R-05 | US-1 | `pullChanges` | `job`, `job_tombstone`, `sync_state` | AT-05 | 2 |
| R-06 | US-2 | repository write methods | `outbox_op`, `local_*` | AT-06 | 3 |
| R-07 | US-2 | `pushOperations` | `processed_op`, `job_event` | AT-07 | 3 |
| R-08 | US-2, US-4 | `pushOperations`, `SyncScreen` | `outbox_op` | AT-08 | 3 |
| R-09 | US-5 | `pushOperations` | `job`, `job_event` | AT-09 | 4 |
| R-10 | US-5 | `pushOperations`, dispatcher operations | `job`, `job_event`, `conflict_record` | AT-10 | 4 |
| R-11 | US-5 | `ConflictScreen`, `conflict.resolve` | `conflict_record` (server and local) | AT-11 | 4 |
| R-12 | US-3 | Add photo flow | `local_photo`, `outbox_op` | AT-12 | 5 |
| R-13 | US-3 | `headPhotoContent`, `patchPhotoContent` | `photo` | AT-13 | 5 |
| R-14 | US-3 | `photo.register`, `patchPhotoContent` | `photo` | AT-14 | 5 |
| R-15 | US-1 | Background scheduler (WorkManager) | `sync_state`, `outbox_op` | AT-15 | 6 |
| R-16 | US-4 | `SyncScreen` | `outbox_op`, `sync_state`, `local_photo` | AT-16 | 3 |
| R-17 | US-7 | Auth module, sync run step 3 | `outbox_op` (preserved) | AT-17 | 6 |
| R-18 | US-7 | Auth module | none (Keycloak realm) | AT-18 | 6 |
| R-19 | US-10 | every endpoint, role matrix 9.1 | `job`, `photo`, `device` | AT-19 | 1, 7 |
| R-20 | US-6 | `reassignJob`, `pullChanges`, `pushOperations` | `job`, `job_tombstone`, `job_event` | AT-20 | 4 |
| R-21 | US-8 | `registerDevice`, `revokeDevice`, `RevokedScreen` | `device` | AT-21 | 7 |
| R-22 | US-8 | local database open | all `local_*` tables | AT-22 | 2 |
| R-23 | US-4 | all error responses, `SyncScreen` | none | AT-23 | 1, 7 |
| R-24 | US-2 | `pushOperations`, outbox ordering | `outbox_op`, `job_event` | AT-24 | 3 |
| R-25 | US-12 | `docker-compose.yml`, `getHealth` | all server tables | AT-25 | 1 |
| R-26 | US-9 | `createJob`, `updateJob`, `reassignJob`, `cancelJob` | `job`, `checklist_item`, `job_event` | AT-26 | 4 |
| R-27 | US-9 | `pushOperations`, `listJobEvents` | `job_event` | AT-27 | 3 |
| R-28 | US-11 | all endpoints | none | AT-28 | 7 |
| R-29 | US-11 | all `/sync`, `/photos` endpoints and `POST /devices` | none | AT-29 | 7 |
| R-30 | US-1 | `pullChanges` | `job_tombstone`, `sync_meta`, `sync_state`, `resync_seen` | AT-30 | 2 |
| N-01 | US-1 | `JobListScreen` | `local_job` | AT-03, measurement 11.2 | 2, 8 |
| N-02 | US-2 | outbox | `outbox_op` | `kill_test.py` | 3, 8 |
| N-03 | US-2 | `pushOperations` | `processed_op` | AT-07, replay test | 3, 8 |
| N-04 | US-3 | photo upload | `photo`, `local_photo` | measurement 11.2 | 5, 8 |
| N-05 | US-4 | Background scheduler, `SettingsScreen` | `app_setting` | AT-15, demo step 11 | 6 |
| N-06 | US-12 | test suites | none | counts 11.2 | 8 |
| N-07 | US-12 | repository | none | `git grep` 11.2 | 1, 7 |
| N-08 | US-1 | `pullChanges` | `job` | measurement 11.2 | 8 |

## 13. Grading rubric

Score each criterion at level 1, 3 or 5. Level 2 means the level 1 failure does not occur but not every level 3 check passes; level 4 means every level 3 check passes and at least half of the extra level 5 checks. Criterion score = weight x level / 5. Total = sum, pass at 60. The checks refer to the acceptance tests (AT) and measurements of this document. Any lost or duplicated operation in the kill test or the chaos run caps "Sync correctness" at level 2.

| Criterion | Weight | Level 1 | Level 3 | Level 5 |
|-----------|--------|---------|---------|---------|
| Offline-first architecture | 15 | AT-03 or AT-04 fails (a screen needs the network) | AT-03, AT-04, AT-06 pass | level 3 plus the migration case of AT-06, N-01 below 2000 ms and AT-22 pass |
| Sync correctness | 25 | AT-05 or AT-07 fails | AT-05, AT-06, AT-07, AT-08, AT-24 pass | level 3 plus AT-30, N-02 `PASSED 100/100`, N-03 and the chaos run pass |
| Conflict handling | 15 | AT-09 fails (a change was overwritten silently) | AT-09 and AT-10 pass | level 3 plus AT-11, AT-20 and demo steps 7 to 10 shown |
| Photos | 10 | AT-12 fails | AT-12 and AT-14 pass | level 3 plus AT-13 and N-04 measured below 60 s |
| Identity and device security | 20 | AT-01 or AT-02 fails | AT-01, AT-02, AT-17, AT-19 pass | level 3 plus AT-18, AT-21, AT-22 and the tables 9.7 and 9.8 filled with evidence |
| Background work | 5 | AT-15 fails | AT-15 passes | level 3 plus demo steps 11 and 12 and the Doze notes in `docs/as-built.md` |
| Tests and chaos | 5 | fewer than 30 automated cases | at least 30 cases, all green | all 75 minimum cases of section 4.2 green, plus the recorded outputs of the kill test and the chaos run |
| Docs and operations | 5 | README lacks run steps or ports | README with run steps, ports, smoke test and cleanup | level 3 plus `docs/decisions.md` (9.5), `docs/as-built.md` with the measured numbers, updated diagrams and the cleanup proof |

Weights add up to 100 (15 + 25 + 15 + 10 + 20 + 5 + 5 + 5).

## 14. Stretch goals

Optional, ranked easiest to hardest. None changes a requirement above.
1. Biometric or device-PIN gate before the app opens, with an idle timeout of 5 minutes.
2. Export the unsynced operations as a file before a forced wipe, encrypted to a public key the office holds.
3. Delta pulls (only changed fields) and a measured comparison of bytes transferred against full snapshots for 500 jobs.
4. Push notification (provider sandbox) that wakes the app to sync when a job is reassigned.
5. Signature capture on the job and a tamper-evident hash chain over `job_event`.
6. CRDT-style merge for `access_notes` (an operation-based text merge) with a property test, replacing the conflict screen for that field.
7. Several devices per technician with per-device cursors and conflict tests across devices.
8. A dispatcher web client (Angular or React) with live updates over server-sent events.
9. A claimed `https` redirect link (Android App Link) instead of the private-use scheme, with a written risk comparison.
10. Certificate pinning with a rotation plan and a tested recovery path, written up as a risk assessment.

## 15. Hints and pitfalls

**Common traps**
- Treating the network as the source of truth and caching responses: the app breaks when the cache is cold and offline.
- Updating the local row and the outbox in two transactions: a crash between them loses or duplicates a change.
- Advancing the pull cursor before applying the changes locally.
- Auto-increment ids for rows created offline: two devices collide. Use UUIDs created on the device.
- Ordering by device time. Use the outbox `seq`, versions and server time.
- Retrying permanent rejections forever, or retrying without backoff and jitter (a thundering herd after an outage).
- An in-app browser for login, or refresh tokens in shared preferences.
- Uploading original camera files over mobile data.
- Background work as a long-running service: the OS kills it. Use WorkManager and keep each run short and resumable.
- Letting the server assign `change_seq` without the advisory lock: a later number can commit first and a device then skips a change for ever.
- Re-applying a snapshot over unsynced local edits without the overlay rule (7.2): the user's ticks flicker back.
- Setting `local_job.version` from your own accepted operations: later operations then carry a base version that hides real conflicts.

**Code101 lessons to revisit**
- Flutter 201: [05 errors and problem details](../../../tutorials/flutter/201-hero-to-super-hero/phase-2-network-and-auth/05-errors-and-problem-details.md), [06 OIDC PKCE login](../../../tutorials/flutter/201-hero-to-super-hero/phase-2-network-and-auth/06-oidc-pkce-login.md), [07 local database](../../../tutorials/flutter/201-hero-to-super-hero/phase-3-offline-and-quality/07-local-database.md), [08 offline cache and sync queue](../../../tutorials/flutter/201-hero-to-super-hero/phase-3-offline-and-quality/08-offline-cache-and-sync-queue.md).
- The built capstone [mobile-flutter](../../mobile-flutter/README.md): chapters [02 auth](../../mobile-flutter/tutorials/phase-2-auth/02-auth.md) and [04 offline](../../mobile-flutter/tutorials/phase-4-offline/04-offline.md); the platform chapter [03 Keycloak identity](../../platform/tutorials/phase-3-identity/03-keycloak-identity.md); the backend chapter [03 identity](../../backend-dotnet/tutorials/phase-3-identity/03-identity.md).
- C# 201: [06 DTOs, validation and problem details](../../../tutorials/csharp/201-hero-to-super-hero/phase-2-web-apis/06-dtos-validation-result-problemdetails.md), [08 EF Core and Postgres](../../../tutorials/csharp/201-hero-to-super-hero/phase-3-data/08-ef-core-and-postgres.md), [10 JWT authentication and authorization](../../../tutorials/csharp/201-hero-to-super-hero/phase-4-security-and-quality/10-jwt-authentication-and-authorization.md), [11 testing](../../../tutorials/csharp/201-hero-to-super-hero/phase-4-security-and-quality/11-testing-and-notes-api.md); C# 301 [06 resilience with Polly](../../../tutorials/csharp/301-super-hero-to-legendary/phase-3-resilience-and-messaging/06-resilience-with-polly.md) for retry thinking.
- Databases: 101 [06 keys and relationships](../../../tutorials/databases/101-zero-to-hero/phase-2-shaping-data/06-keys-and-relationships.md), [10 transactions](../../../tutorials/databases/101-zero-to-hero/phase-3-designing/10-transactions.md), [11 indexes and explain](../../../tutorials/databases/101-zero-to-hero/phase-3-designing/11-indexes-and-explain.md); 301 [04 transactions, isolation and locking](../../../tutorials/databases/301-super-hero-to-legendary/phase-2-concurrency-and-integrity/04-transactions-isolation-and-locking.md) (advisory locks, `REPEATABLE READ`).
- Docker 101: [07 healthchecks and cleanup](../../../tutorials/docker/101-zero-to-hero/phase-2-compose/07-healthchecks-and-cleanup.md), [08 two-service project](../../../tutorials/docker/101-zero-to-hero/phase-2-compose/08-two-service-project.md).

**Tier 1 references**
- Flutter offline-first: https://docs.flutter.dev/app-architecture/design-patterns/offline-first ; architecture recommendations: https://docs.flutter.dev/app-architecture/recommendations
- drift encryption: https://drift.simonbinder.eu/platforms/encryption/ ; WorkManager plugin: https://pub.dev/packages/workmanager ; Android WorkManager: https://developer.android.com/topic/libraries/architecture/workmanager ; persistent background work: https://developer.android.com/develop/background-work/background-tasks/persistent
- Android offline-first data layer: https://developer.android.com/topic/architecture/data-layer/offline-first ; Android security best practices: https://source.android.com/docs/security/best-practices
- RFC 8252 OAuth 2.0 for Native Apps: https://www.rfc-editor.org/info/rfc8252 ; RFC 7636 PKCE: https://www.rfc-editor.org/info/rfc7636 ; RFC 9700 OAuth 2.0 Security BCP: https://www.rfc-editor.org/info/rfc9700 ; OpenID Connect Core 1.0: https://openid.net/specs/openid-connect-core-1_0.html ; RFC 9457 Problem Details: https://www.rfc-editor.org/info/rfc9457
- OWASP MASVS: https://mas.owasp.org/MASVS/ ; OWASP API Security Top 10 (2023): https://api-security.owasp.org/editions/2023/en/0x11-t10/ ; OWASP File Upload Cheat Sheet: https://cheatsheetseries.owasp.org/cheatsheets/File_Upload_Cheat_Sheet.html
- Keycloak: securing apps https://www.keycloak.org/securing-apps/overview ; admin REST API https://www.keycloak.org/docs-api/latest/rest-api/index.html
- ASP.NET Core: rate limiting https://learn.microsoft.com/aspnet/core/performance/rate-limit ; minimal APIs https://learn.microsoft.com/aspnet/core/fundamentals/minimal-apis

## 16. Deliverables checklist

- [ ] Git repository laid out as in 6.3, with `README.md`: purpose, prerequisites, run steps, ports, smoke test (6.5), cleanup (6.6)
- [ ] All files of 6.4 plus `scripts/dispatcher.py`, `scripts/kill_test.py`, `scripts/chaos_proxy.py` behaving as in 11.3
- [ ] Server: migrations, seeder (demo and perf), every operation of 8.5, every rule of 8.3 and 8.4
- [ ] App: every screen of 8.9, local schema of 7.2, sync run of 8.6, photos of 8.7, scheduler of 8.8
- [ ] At least 75 automated test cases (section 4.2 minimums), all green
- [ ] Recorded outputs: kill test (`PASSED 100/100`), chaos run (the five queries of 11.4), N-01, N-04, N-08 numbers
- [ ] `docs/security.md` with the tables of 9.7 and 9.8 and evidence per row
- [ ] `docs/decisions.md` with the five paragraphs of 9.5
- [ ] `docs/as-built.md`: every deviation from this TDD with the reason, measured numbers, WorkManager and Doze observations
- [ ] `docs/diagrams/`: the eight diagrams of this TDD, edited where your build differs
- [ ] Demo script of 11.1 run twice, with a screen recording or screenshots of steps 3, 8, 10 and 16
- [ ] Cleanup proof (6.6) showing no containers, volumes or networks left

## 17. Glossary

| Term | Meaning |
|------|---------|
| Outbox | The local table `outbox_op` of operations waiting for delivery to the server |
| Operation (op) | One intended change (for example `checklist.set`) with a client UUID `op_id` and a `base_version` |
| Idempotency | Sending the same operation again has the same effect as sending it once |
| Base version | The job `version` the client knew when it created the operation |
| Snapshot | A job with its checklist, readings, notes and photo metadata as one JSON object |
| Cursor | The `change_seq` of the last change a device has received |
| Tombstone | A record saying a technician no longer has a job (`job_tombstone`, `job_remove`) |
| No-op | An operation that finds the server already in the requested state; it changes nothing and writes no event |
| Conflict | Two actors changed the same field key after the operation's base version |
| Handover rule | Work done before a reassignment became known is still accepted (8.4) |
| Overlay | Re-applying unsynced operations over a freshly applied snapshot (7.2) |
| Lease | A time-limited claim in `sync_state` that lets only one sync run work at a time |
| Advisory lock | A Postgres application-defined lock; here number 41001, held until commit |
| OIDC | OpenID Connect, the identity layer over OAuth 2.0 |
| PKCE | Proof Key for Code Exchange (RFC 7636): a one-time secret that protects the authorization code of public clients |
| Refresh-token rotation | Every refresh returns a new refresh token; the old one stops working at once |
| Public client | An app that cannot keep a secret (a mobile app); it has no client secret |
| WorkManager | The Android library for deferrable, constraint-aware background work |
| Doze | Android's battery saving state that postpones background work |
| Keystore | Android's hardware-backed storage for cryptographic keys |
| Problem details | The standard JSON error format of RFC 9457 |
| MASVS | OWASP Mobile Application Security Verification Standard |
| MoSCoW | Priority labels: Must, Should, Could, Won't |
