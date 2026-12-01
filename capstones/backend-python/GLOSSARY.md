# Glossary: backend-python

Plain-language definitions for the FastAPI backend capstone. Terms from the Python track and the platform capstone are not repeated; see `tutorials/python/GLOSSARY.md` and the platform TDD. Each term is defined once, with the chapter where it is first used.

| Term | Meaning | Chapter |
|------|---------|---------|
| Virtual environment | A private copy of Python for one project, so its packages never collide with other projects. | 01 |
| ASGI | The Python standard interface between a server such as Uvicorn and an application. | 01 |
| Uvicorn | The server that listens on a port and hands each request to the ASGI application. | 01 |
| Application factory | A function (`create_app()`) that builds the `FastAPI` object, adds the middleware, registers the error handlers and includes the routers. | 01 |
| Middleware | One step that every request and response passes through; here a pure ASGI class that adds a trace id and writes the access log line. | 01 |
| Trace id | A short identifier given to each request, returned in the `X-Trace-Id` header and written in every log line of that request. | 01 |
| Context variable | A value that belongs to the current request even when other requests run at the same time, so any log call can read the trace id. | 01 |
| Dependency (`Depends`) | FastAPI calls the function you name and passes its result to your route function (for example the settings). | 01 |
| DTO | Data transfer object: a class that describes exactly what crosses the HTTP boundary; it is not the database row. | 01 |
| camelCase alias | The JSON name of a field (`createdAt`) that differs from the Python name (`created_at`). | 01 |
| Stub | A route that answers like the real thing with fixed data, so clients can start working before the real code exists. | 01 |
| Problem details | The standard JSON error document of RFC 9457 (`type`, `title`, `status`, `detail`, `instance`) served as `application/problem+json`. | 01 |
| JSON Pointer | A path such as `/name` that names one spot inside a JSON document (RFC 6901); used in `errors[].pointer`. | 01 |
| Lifespan | The code that runs when the application starts and stops; it opens and closes the database pool. | 02 |
| SQLAlchemy Core | The part of SQLAlchemy that runs connections, transactions and `text()` queries without an object mapper. | 02 |
| Connection pool | A few database connections opened once and lent to requests; a request that waits too long gets an error instead of hanging. | 02 |
| Repository | A module that holds the SQL of one kind of data behind plain Python functions and knows nothing about HTTP. | 02 |
| Bound parameter | A value sent beside the SQL text (`:name`), never inside it, so SQL injection is impossible by construction. | 02 |
| Stored function | A function that lives in the database; here `create_team`, `complete_task` and `reassign_task` change data atomically. | 02 |
| SQLSTATE | The five-character error code of Postgres; the API maps the course's custom codes to 404, 409, 412 and 422. | 02 |
| Upsert | `INSERT ... ON CONFLICT DO UPDATE`: insert the row or update it if it exists, in one statement. | 02 |
| Keyset pagination | Continue after the last row seen instead of skipping N rows, so pages stay fast and stable. | 02 |
| Cursor | An opaque text token (JSON encoded as base64url) that marks the position after the last row of a page; a malformed cursor is a 400. | 02 |
| Base64url | A URL-safe text form of bytes, used to make cursors opaque. | 02 |
| ETag | A strong version tag (the quoted `version` number) returned with a single resource. | 02 |
| `If-Match` | A request header that carries the ETag you last saw; a stale value gives 412, a missing one 428. | 02 |
| Optimistic concurrency | Assume no conflict and detect one at write time with a version number, instead of locking while the user thinks. | 02 |
| Lost update | Two writers overwrite each other silently because neither noticed the other; the version check prevents it. | 02 |
| Idempotent | Doing it twice has the effect of doing it once. | 02 |
| Idempotency key | A client-chosen key (`Idempotency-Key` header) that makes a create safe to repeat; a replay returns the first answer with `Idempotent-Replayed: true`. | 02 |
| JSON Merge Patch | A `PATCH` body that contains only the fields to change; an explicit `null` clears a field. | 02 |
| JWT | A signed JSON token with a header, claims and a signature. | 03 |
| JWKS | JSON Web Key Set: the public keys of the issuer, published as JSON so the API can check signatures. | 03 |
| `kid` | Key id: tells which key of the JWKS signed this token. | 03 |
| PyJWT | The Python library that reads and verifies JWTs; the `[crypto]` extra adds RS256 support. | 03 |
| Claim | One fact inside the token, such as `sub` or `exp`. | 03 |
| Issuer (`iss`) | Who made the token; it must equal the configured Keycloak realm URL exactly. | 03 |
| Audience (`aud`) | Who the token is meant for; it must contain `tasks-api`. | 03 |
| Clock skew | Two servers disagree on the time by a few seconds; the verifier allows a small leeway. | 03 |
| Unverified header | The token header read before the signature is checked, used only to require the algorithm `RS256`. | 03 |
| Key confusion | Tricking a verifier into using a public key as an HMAC secret; rejected by allowing only `RS256`. | 03 |
| Scope and role | A scope is what the user consented to give the app; a role is what the user is. The effective permission is the intersection of both. | 03 |
| Image | A read-only template of a file system plus a start command. | 04 |
| Container | A running instance of an image. | 04 |
| Layer | One cached step of an image build. | 04 |
| Multi-stage build | Several `FROM` stages in one Dockerfile; only the last stage ships. | 04 |
| Build context | The files Docker sends to the builder; `.dockerignore` keeps `.env` and other files out. | 04 |
| Wheel | A prebuilt Python package file, so pip does not have to compile C code. | 04 |
| Exec form | The JSON list form of `CMD`, so the app is process 1 and receives the stop signal directly. | 04 |
| Service name | The Compose name of a container (`db`, `keycloak`), which other containers use as a host name on the project network. | 04 |
| Health check | A command Docker runs to decide whether a container is `healthy` or `unhealthy`. | 04 |
| Rate limit | A cap on requests per time window; the API answers 429 with `Retry-After` beyond it. | 05 |
| Fixed window | A counter that resets at fixed intervals: the first request opens a window and the count restarts when it ends. | 05 |
| CORS | Cross-Origin Resource Sharing: the rules by which browsers let a page call another origin. | 05 |
| Preflight | The `OPTIONS` request a browser sends before a risky cross-origin call; the CORS middleware answers it before authentication. | 05 |
| CSP | Content-Security-Policy: a header that says what a page may load. | 05 |
| HSTS | A header that tells browsers to use HTTPS only. | 05 |
| Capability | A fine-grained Linux privilege; the hardened container drops all of them. | 05 |
| Security event | A log line about a refused action (401, 403 or 429) with the user id and the reason, never a token or body. | 05 |
| OWASP API Security Top 10 | A public list of the ten most common API weaknesses, walked through against your own code. | 05 |
| Backup and restore | Copying the database out and loading it back; the chapter has you run both. | 05 |
