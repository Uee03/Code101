# State: backend-monolith

**Status: written (not run).** Last updated 2026-12-01. Nothing was built, tested or started. Lesson status in every chapter: `verified: not yet run`.

## Done
| Item | Status |
|------|--------|
| TDD (M-01 to M-32, ADR-01 to ADR-15, diagrams, ownership, events, threats, phases, verification plan) | written |
| Chapters 01 to 06 (lesson, `code`, exercise starter and solution, `verify.json`) | written (not run) |
| `PACK-README.md` for 6 phases | written |
| README, GLOSSARY, VERSIONS, CONTRACT-NOTES, _BRIEF, _STATE | written |
| Project zip `packs/backend-monolith.zip` | built (one zip per project; rebuild with `python scripts/build_packs.py backend-monolith`) |
| Links check (`scripts/check_links.py`) | not run |

## First-run checklist (in this order; stop after two failed fixes per item and record it)
1. `dotnet --version` is 11.0.x; `dotnet restore` resolves every pin in `Directory.Packages.props` (see [VERSIONS.md](VERSIONS.md)).
2. Chapter 1: `dotnet build` shows `0 Error(s)`; `dotnet test` shows seven passing architecture tests; `GET /health` answers `{"status":"ok","version":"1.0.0"}`.
3. Chapter 2: start `db` and `keycloak`, `dotnet run --project src/Host`; the migrator creates schemas `identity`, `teams`, `migrations`; Teams endpoints answer with the `X-Dev-User` header.
4. Chapter 3: tasks, ETag, `If-Match` 412/428, cursor paging. Conformance predicted `14 passed, 4 failed`.
5. Chapter 4: JWT sign-in; predicted `16 passed, 2 failed` (the 403 check and the audit check need chapter 5).
6. Chapter 5: dispatcher, inbox, Notifications; predicted `18 passed, 0 failed`.
7. Chapter 6: `docker compose -p monolith up -d --build --wait`; `python scripts/conformance.py` predicted `18 passed, 0 failed`; then `down -v --remove-orphans` and `docker image rm code101/tasksteams-backend-monolith:1.0`.
8. Every chapter's exercise: solution builds and passes; starter fails where the lesson says it fails.
9. `python scripts/verify_labs.py --static backend-monolith`, then the full verifier. The static check also matches expected-output fragments against lesson text: fix whichever side is wrong.
10. Build the packs and run `python scripts/check_links.py`.
11. Only then change "written (not run)" to "verified" with the date, in each lesson, README and this file.

## Risks and uncertainties (likeliest first-run fixes)
| # | Risk | Where | Fallback |
|---|------|-------|----------|
| 1 | FastEndpoints discovery of **internal** endpoint classes and the `options.Assemblies` setting were written from the docs and not tried | Host `Program.cs`, every module | make the endpoint classes and their dependencies `public` (and fix CS0051 warnings), keep `internal` for everything else |
| 2 | `UseNpgsql(NpgsqlDataSource)` overload and `ExecuteSqlRawAsync` with collection-expression parameters | BuildingBlocks, module DbContexts | use a connection string; pass `object[]` explicitly |
| 3 | NetArchTest method names (`HaveDependencyOnAny`, namespace matching with `ResideInNamespace`) | `tests/ArchitectureTests` | adjust to the 1.3.2 API; keep the rule, not the code |
| 4 | Embedded resource `LogicalName` with `%(Filename)` in the csproj files | modules | list each SQL file explicitly |
| 5 | Npgsql parsing of `$$` function bodies in migrations | `V00x` SQL files | split the batch per statement or use `DO` blocks |
| 6 | Jaeger 2.x OTLP receiver bind address inside the container | `docker-compose.yml` (profile `observability`) | set the receiver endpoint in a config file as in the Jaeger docs |
| 7 | PowerShell quoting of `If-Match` values in the lesson commands | chapters 3 to 5 | use `scripts/call.py` (already the main path) |
| 8 | `dotnet run` uses `launchSettings.json` and sets `Development`; the dev sign-in header only works in Development | chapters 2 and 3 | set `ASPNETCORE_ENVIRONMENT` explicitly |
| 9 | Chapter 2 `verify.json` uses `curl -w` and `/dev/null` syntax that may fail on Windows | `verify.json` | use `-o NUL` on Windows or a Python step |
| 10 | Some expected-output fragments in `verify.json` may not appear literally in the lesson text | all chapters | edit the lesson to show the exact output |
| 11 | Starter exercise files with `TODO` may not compile cleanly | exercises | the lesson says which failure to expect: fix the text or the starter |
| 12 | Predicted conformance numbers (14/4, 16/2, 18/0) come from reading the script, not from a run | README, chapters 3 to 6 | replace with real output |
| 13 | Package and image versions were read from registries, never restored | [VERSIONS.md](VERSIONS.md) | newest stable of the same major |
| 14 | A database outage gives 500 (not a `Retry-After` 503) on `/v1` routes | [CONTRACT-NOTES.md](CONTRACT-NOTES.md) | add the mapping if the platform adds the check |

## Next block
- Run the checklist above on a machine with the .NET SDK and Docker; record each fix here.
- Hand the sibling author the seams and event names from TDD section 6 and chapter 06 so [backend-microservices](../backend-microservices/README.md) can link to them. Do not edit that capstone from here.
