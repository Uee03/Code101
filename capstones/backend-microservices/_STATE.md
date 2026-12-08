# State: backend-microservices

**Status: written (not run).** Last updated 2026-12-01. Nothing was built, tested or started: no `dotnet`, no Docker, no verifier. Lesson status in every chapter: `verified: not yet run`.

## Done
| Item | Status |
|------|--------|
| TDD (X-01 to X-27, ADR-01 to ADR-16, diagrams, service catalog, ownership, event catalog, threats, phases, verification plan) | written |
| Chapters 01 to 07 (lesson, `code`, exercise starter and solution, `verify.json`) | written (not run) |
| `PACK-README.md` for 7 phases | written |
| README (with the monolith-or-microservices decision guide), GLOSSARY, VERSIONS, CONTRACT-NOTES, _BRIEF, _STATE | written |
| Project zip `packs/backend-microservices.zip` | built (one zip per project; rebuild with `python scripts/build_packs.py backend-microservices`) |
| Links check (`scripts/check_links.py`) | not run |

## First-run checklist (in this order; stop after two failed fixes per item and record it)
1. `dotnet --version` is 11.0.x; Docker works. `dotnet restore src/Gateway/Gateway.csproj` resolves every pin in `Directory.Packages.props` (see [VERSIONS.md](VERSIONS.md)).
2. Chapter 1: `docker compose -p code101-ms up -d --build --wait`; `curl.exe -s http://127.0.0.1:8000/health` answers `{"status":"ok","version":"1.0.0","database":"up"}`; only the gateway has a host port among the processes.
3. Chapter 2: `down -v`, start; the init script creates the `teams` database and role; teams CRUD with the stand-in header; ETag, `412`, `428`, idempotent replay, audit.
4. Chapter 3: tasks-service; the read-through; cursors; `304`; the audit route by `entityType`.
5. Chapter 4: real tokens; `python scripts/conformance.py` predicted `18 passed, 0 failed`; stop teams-service and see the `503` with `Retry-After`.
6. Chapter 5: RabbitMQ.Client 7 calls compile and run; queues and DLQs exist; the happy path, duplicate, poison and broker-down drills.
7. Chapter 6: the saga completes; with tasks-service stopped it compensates; the dead-dependency drill shows `HttpRequestException` then `BrokenCircuitException`; conformance still `18 passed, 0 failed`.
8. Chapter 7: with the profile on, Jaeger shows one trace over four services; Prometheus has `outbox_published_total`; `dotnet test tests/ContractTests` is green and fails after renaming a payload field.
9. Every chapter's exercise: the solution builds (and in chapter 7 passes); the starter compiles where the lesson says it should.
10. `python scripts/verify_labs.py --static backend-microservices`, then the full verifier. The static check also matches expected-output fragments against lesson text: fix whichever side is wrong.
11. Build the packs and run `python scripts/check_links.py` (the URLs in VERSIONS.md were typed from the pages read and not all re-fetched).
12. Only then change "written (not run)" to "verified" with the date, in each lesson, README and this file; replace every predicted output by the real one.

## Risks and uncertainties (likeliest first-run fixes)
| # | Risk | Where | Fallback |
|---|------|-------|----------|
| 1 | RabbitMQ.Client 7 signatures were written from the guide, not compiled: `CreateChannelOptions(publisherConfirmationsEnabled:, publisherConfirmationTrackingEnabled:)`, `BasicPublishAsync` named arguments, `BasicConsumeAsync`, `BasicQosAsync`, `AsyncEventingBasicConsumer.ReceivedAsync` | `Kit/Messaging` | adjust to the 7.3.0 API reference; keep the behaviour (confirm before marking published, manual ack, nack without requeue) |
| 2 | YARP: the route `{**rest}` with an empty rest (explicit exact-path routes were added), `QueryParameters` matching with `Mode: Exact`, `Content Update` of `routes.*.json` in the Web SDK | gateway | list each file explicitly; move the audit routing into code |
| 3 | `Microsoft.Extensions.Http.Resilience` option property names and the startup validation of `SamplingDuration` against the attempt timeout; `Polly.CircuitBreaker`, `Polly.Timeout`, `Polly.RateLimiting` exception namespaces | `Kit/Resilience`, `TeamsClient` | read the 11.0.0 API; keep the validation in `ResilienceSettings` |
| 4 | EF Core: `FromSql` with `FOR UPDATE` (composed vs not composed), `FromSql` of a function with a null `Guid?` parameter, `ExecuteDeleteAsync` inside the consumer's transaction | outbox relay, saga handlers, `create_team` | use raw SQL through `Database.SqlQuery` or Npgsql directly |
| 5 | Keycloak realm token claims `name` and `email` used to provision users on first sight | teams-service | the platform realm has them for the three test users; add a mapper if a real user lacks them |
| 6 | `Optional<T>` and `null` handling of System.Text.Json (copied from backend-dotnet, not from a run) | `Kit/Http` | see backend-dotnet's tests |
| 7 | The PostgreSQL init script `00-init.sh` is sourced by the Alpine image's shell and creates databases only when `db/<name>.sql` exists; init scripts run only on an empty volume | `db/init` | `down -v` (every chapter that adds a database says so) |
| 8 | Compose merge lists `<<: [*auth, *rabbit, *otel]` of YAML anchors | `docker-compose.yml` | write the keys out |
| 9 | The `.env` rewrite in chapter 7 relies on exact lines `COMPOSE_PROFILES=` and `OTEL_EXPORTER_OTLP_ENDPOINT=` | `verify.json`, lesson | edit `.env` by hand |
| 10 | Jaeger 2 default OTLP receiver bind address inside the container, and the shape of its query API (`/api/traces`, `processes`, `spans`) used by `observe.py` | `docker-compose.yml`, `scripts/observe.py` | give Jaeger a config file with `0.0.0.0:4317`; use the UI instead of the script |
| 11 | Prometheus metric names derived by the OpenTelemetry naming rules (`outbox_published_total`, `saga_finished_total`, `outbox_publish_lag_seconds`, `resilience_polly_strategy_events_total`) and the label `service_name` set by a `transform` processor in the collector (the exporter's `resource_to_telemetry_conversion` is disabled by a feature gate in collector 0.166) | lesson 07, `verify.json` | read the real names at `http://127.0.0.1:9090/graph` |
| 12 | Referencing three Web SDK projects from the test project may copy colliding `appsettings.json` files into the test output; xunit v2 with the current `Microsoft.NET.Test.Sdk` prints `Passed!` | `tests/ContractTests` | reference the projects with `ReferenceOutputAssembly` and extract the payload records into a small contracts project |
| 13 | The saga has known gaps by design (see lesson 06, "What this saga does not guarantee"): a project can still be created while `holding`; ETags of held projects change; a replayed `team.deletion-requested` after a cancellation would hold again | chapter 6 | store the saga id on the hold; make `204` a `202` (CONTRACT-NOTES.md, 2) |
| 14 | Unfiltered `GET /v1/audit-log` is answered by teams-service only | CONTRACT-NOTES.md, 1 | the audit service (exercise 3 of chapter 7) |
| 15 | Two `docker compose` features used in `scripts/saga.py demo --stop` (stop and start by service name on a named project) assume Compose v2 | `scripts/saga.py` | run the two commands by hand |
| 16 | Starter exercise files with `TODO` may not compile cleanly | exercises | the lesson says which failure to expect: fix the text or the starter |
| 17 | Some expected-output fragments in `verify.json` may not appear literally in the lesson text, and the `{project}` placeholder may need quoting on Windows | all chapters | edit the lesson to show the exact output |
| 18 | Package and image versions were read from registries, never restored or pulled | [VERSIONS.md](VERSIONS.md) | newest stable of the same major |
| 19 | The footprint of the stack is unknown by design; the measurement plan is in chapter 7 | lesson 07 | measure and write the table |

## Next block
- Run the checklist above on a machine with the .NET SDK and Docker; record each fix here.
- Keep the seams and event names in step with [backend-monolith](../backend-monolith/README.md) if its author changes them; do not edit that capstone from here.
