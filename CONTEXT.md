# CONTEXT: read this first

Live state for humans and agents. Update at the end of every work block. Keep under 120 lines.
Last updated: 2026-12-08 (persona walk-throughs and next-step plan: see "Persona review 2026-12-08" and "Next actions"). Earlier: 2026-12-08 (documentation audit: every step explicit, draw.io diagrams, practice TDDs rewritten as full specs; see "Documentation audit 2026-12-08"). Earlier: 2026-12-08 (Supabase tutorial track deleted, capstone kept; see "Restructure 2026-12-07" below). Earlier: 2026-12-07 (restructure: patterns + architecture merged into `design`, general Web 301, platform-authentik removed, Kotlin removed and restored the same day without a capstone, Ollama track deleted).

## Project in one paragraph

Code101 is a tutorial library taking learners from zero to senior across 15 tracks in three levels:
**101 Zero to Hero**, **201 Hero to Super Hero**, **301 Super Hero to Legendary**, plus 13 full-stack capstones
(Python/ASP.NET/Go/Rust/Supabase backends + Postgres + Angular/React/Flutter/C/C++ clients + Docker, monoliths and microservices) and 10 practice capstones.
Security, identity (Keycloak; Authentik as a swap-provider guide) and API craft are chapters inside the capstones, not tracks. Every level ships phased,
unzippable source packs. Tutorial tooling is in `.github/`; stack agents/skills live in
`F:\Projects\Git\Claude\AgenticAssisstance\templates`. Art: `F:\Projects\Git\Art` (CC0 subset copied to `assets/art`).

## Phase and status

| Item | Status |
|------|--------|
| Phase | **Policy (user, 2026-11-23): NO smoke tests; write lessons + source only.** Shared author brief: `docs/WRITING-BRIEF.md` (agents of type Tutorial Author kept refusing unrun code; **general-purpose agents comply**, so use general-purpose for authoring). **Written (not run):** every level 101/201/301 of Python, C#, Web (301 is one general level with Angular and React parts), Go, Rust, Databases, Docker and Software Design (`design`: patterns + architecture); Angular and React 101/201; Flutter 101/201; Kotlin 101/201 (restored 2026-12-07, no capstone, no 301 planned); C and C++ 101/201 (2026-12-01); Authentik (one lesson + `tutorials/authentik/GUIDE.md`; Keycloak (`platform`) is the identity provider of the capstones and Authentik is the swap-provider guide). **Decided later/not now (user, 2026-12-01):** C and Flutter 301 later (C++ 301 written 2026-12-01, not run); Supabase 101+201 and the backend-supabase, backend-monolith and backend-microservices capstones written 2026-12-01 (not run); no unit-test lessons for Angular/React/Flutter/Kotlin (AI generates them). Tracking files are per level: `_BRIEF-101/201/301.md`, `_STATE-101/201/301.md` in each `tutorials/<track>` (capstones keep `_BRIEF.md`/`_STATE.md`). **Which lessons ran: [docs/VERIFY-STATUS.md](docs/VERIFY-STATUS.md) (generated from `docs/verify-results.json`; 477 of 505 labs recorded as passed on 2026-12-08, but see "Persona review 2026-12-08": most 201/301 passes were reported by the maintainer or run before logging, and labs edited in the audit are stale), narrative in [docs/VERIFIED.md](docs/VERIFIED.md)). When the user says a lesson or chapter failed: look it up under "Failing now" there (or run `python scripts/verify_state.py failing`), read its step and the log in `verify-logs/`, fix the lesson text and code together, rerun `python scripts/verify_labs.py <lesson path>`; the record updates itself.** Newcomer pages: `docs/START-HERE.md`, `SETUP.md`, `TROUBLESHOOTING.md`, `PROGRESS.md`, `GLOSSARY.md`, `cheatsheets/`, `paths/`; community files: `CONTRIBUTING.md`, `SECURITY.md`, `CODE_OF_CONDUCT.md`, issue templates. |
| Repo | `main`, one commit; everything else uncommitted (user has not asked for commits) |
| Links | 142 supplied; 69 listed in the tiers (26/25/18, recounted 2026-12-07 after the Kotlin links came back), the rest dropped: [docs/LINKS.md](docs/LINKS.md) |
| Agents/skills | Tutorial tooling built; stack bundles still to build per wave (Go, Rust, React, design...): [docs/AGENTS-SKILLS-PLAN.md](docs/AGENTS-SKILLS-PLAN.md) |
| Tutorial tooling | Built in `.github/`: 8 agents, 8 skills (+ `lessons-learned.md`), 4 prompts, copilot-instructions. Scripts: `build_packs.py`, `verify_labs.py` (PATH refresh, bg servers, retries, always-run cleanup), `check_links.py` |
| Art | 549 CC0 icons + 12 loaders + 4 Uee03 brand SVGs in `assets/art` (see its README) |
| Tutorials written | **505 lessons and capstone chapters (431 lessons, 74 capstone chapters; counted from disk 2026-12-08); 109 verified (106 on 2026-11-23, desktop-c 01 and desktop-cpp 01 and 05 on 2026-12-01; the live record is `docs/VERIFY-STATUS.md`):** 101 of Python 12, C# 12, Web 12, Go 12, Rust 12, Docker 8, Databases 12 (80) plus platform 4 and backends python 5, dotnet 5, go 7, rust 5 (26). Everything else is `verified: not yet run`. **Source packs are published in `packs/` (committed, about 20 MB; rebuilt by `python scripts/build_packs.py` and the `Build source packs` workflow).** CI: `.github/workflows/checks.yml` (relative-link check, static lesson/code check informational, weekly external links). |
| Review status | Persona walk-throughs done 2026-12-08 (beginner, intermediate, senior, architecture learner; read-only, no code run): findings in "Persona review 2026-12-08" below. Earlier: only Python 101 phase 1 had a beginner walk-through. |
| Capstones | `platform` verified (TDD 390 lines, OpenAPI 3.1.1 27 operations, schema + 3 stored functions, Keycloak 26.8.2 realm, conformance script 18 checks). **Backends: python (5 chapters), go (7), rust (5), dotnet (5): all pass the final phase at 18/18 conformance; I re-ran the four final phases myself, all PASS, Docker clean.** Client TDDs written (angular/react 400 lines, flutter 404; Mermaid diagrams parse). `capstones/_practice/` P01-P10 TDDs + README. Contract v1.1 backlog (12 items found by the backends) is in `capstones/platform/TDD.md` section 12.1, to be applied once after the clients report. `openapi.yaml` (1,200 lines) is shown section by section in its lesson: the one disclosed exception to "show every line". |

## What I learned (facts to reuse, do not re-derive)

- The user's existing library (`Git\Claude\AgenticAssisstance\templates`) already covers Python, .NET (incl.
  FastEndpoints), Angular, C/C++, Flutter, SQL (Postgres, SQL Server, SQLite, EF Core, stored procedure
  scripts), Supabase, Keycloak (1 skill), Docker basics,
  diagrams (Mermaid, draw.io, UML, SVG). Missing: Go, Rust, React, Web Foundations,
  Authentik, general design patterns/SOLID, API craft, architecture principles.
- Existing conventions: skills = `SKILL.md` with `name`, `description` and a "Best model" tier line; agents
  = `*.agent.md` with `tools` and a `model` fallback list; four model tiers (Quick, Plan, Act, Deep) in the
  `model-routing` skill; workspace rules: plan before act, read-only reviewers, stop after two failed fixes.
- Link check: 107 of 141 URLs return 200; 32 are 403 (sites blocking scripts, mostly Medium) and 2 timed out.
- Machine (Windows): has Python 3.15.2, .NET 11.0.100, Node 26.13.1, npm 11.20.0, Flutter 3.50.1, JDK 25,
  **Go 1.27.4, Rust 1.100.0 (stable-msvc, clippy, fmt, rust-analyzer; verified compile+run), WSL 3.0.5 with Ubuntu-26.04 (WSL2), Docker CLI 29.9.3
  (Docker Desktop installed but the engine was NOT running when checked), MSVC Build Tools (VS 18)**.   Still missing: gcc, psql, Angular CLI,
    Supabase CLI. CMake 4.3.1 and vcpkg (VS-bundled, `VCPKG_ROOT` set; no git history, so prefer a full clone for baselines) were put on the user PATH 2026-12-02. Per-track/capstone tool lists: `docs/REQUIREMENTS.md`. No `.wslconfig` yet (WSL VM defaults to about 16 GB; suggest `memory=8GB`). Tool PATH changes need a new shell.
- **Art repo (`F:\Projects\Git\Art`):** 29 GB with node_modules. Its LICENSE is proprietary (no redistribution) EXCEPT `src/saas-icons`,
  which is CC0 (549 plain icons, 24x24, `stroke=currentColor`). Only that CC0 set is bundled. `saas-icons/loaders-colored` has 48k
  generated files: never copy it.
- **Windows Python install changed:** python.org ships the "Python install manager" (MSIX), not the old "Add to PATH" installer;
  `python` works after install. Source: https://docs.python.org/3/using/windows.html. Lesson 01 reflects this.
- **Tooling gotchas:** Windows PowerShell 5.1 `Set-Content -Encoding utf8` writes a BOM; `verify_labs.py` flags BOMs (the lesson text won't
  contain U+FEFF). Write files with the editor tools or `[IO.File]::WriteAllText` with `UTF8Encoding($false)`.
- **Machine specs:** Windows 11 Pro 26300, Ryzen 7 5800XT (8c/16t), 31.9 GB RAM, RX 7900 XT, lots of free disk. WSL not installed, so Docker Desktop
  needs `wsl --install` first. winget is available.
- **Verifier filter gotcha:** `verify_labs.py` filters are path substrings and several filters are OR-ed, so `python-101 phase-2` also matched Docker's
  phase-2. Pass one filter per run (e.g. `source/python/`). `build_packs.py` filters on project zip names: `python` rebuilds `packs/python.zip` (all levels).
- **Docker `.env`:** lessons ship `.env.example` only; the verifier creates `.env` in a step. `.env` is git-ignored, so never rely on one in `source/`.
  `bin/`, `obj/`, `target/` are build output created by verification and are git-ignored and excluded from zips.
- Docker engine had to be started by hand once (Docker Desktop); after the full verify Docker had 0 containers, 0 volumes, 0 extra networks. The
  `postgres:17-alpine` image is kept as a cache (about 424 MB).
- **Capstone port lock:** all capstone labs share host ports 8000/8180/5432 and the `tasksteams-net` network. `verify.json` must set `"exclusive": "tasksteams"`;
  `scripts/stack_lock.py` serializes runs across processes (tested: a second holder waits). Debug commands that touch those ports:
  `python scripts/stack_lock.py tasksteams -- <command>`. Mermaid diagrams in capstone docs were all parse-checked with mermaid + jsdom (39 ok, negative test fails correctly).
- **Draft notice:** every lesson written without running carries the notice "Draft: written but not yet run" under its title (rule in `lessons-learned.md`). `python scripts/add_draft_notice.py`
  adds it to any lesson whose front matter says `verified: not yet run` (idempotent); `--remove` strips it from lessons that got a real verified date. Run it after each writing wave.
- Verifier proven to fail on tampered code (negative test done) and pass on correct code.

## Restructure 2026-12-07

- **Removed:** the `mobile-kotlin` capstone (Flutter is the only mobile capstone and reference mobile client); the `platform-authentik` capstone (Authentik 101 stays as the swap-provider guide: `tutorials/authentik`).
- **Kotlin track restored the same day (user decision):** Kotlin 101 (12) and 201 (10) are back (`tutorials/kotlin`, `source/kotlin`, `docs/cheatsheets/kotlin-compose.md`, docs and indexes). There is **no Kotlin capstone** and a Kotlin 301 is not planned. The Gradle wrapper that the verifier lends to Kotlin labs now lives in `scripts/gradle-wrapper`. The verification record entries for Kotlin were pruned while it was removed and must be re-created: run `python scripts/verify_labs.py source/kotlin` (Android Studio JDK and Android SDK needed). Kotlin 101/201 passed before (2026-12-02 to 2026-12-06). Text inside `tutorials/kotlin` that still points to the deleted `mobile-kotlin` capstone is being fixed by another agent.
- **Merged:** `patterns` + `architecture` became one track, `design` (60 lessons: 101 19, 201 22, 301 19; `tutorials/design`, `source/design`). Old-to-new lesson numbers: read the note in `tutorials/design/README.md`.
- **Web 301 is one general level (16 lessons)** with Angular and React parts in the merged lessons (07, 09, 10, 11, 12, 15, 16); the Angular and React 301 levels no longer exist (those two tracks have 101 and 201 only).
- **Ollama track deleted (user decision, 2026-12-07):** 25 lessons (101 8, 201 9, 301 8), never run: `tutorials/ollama`, `source/ollama`, `docs/cheatsheets/ollama.md`, `packs/ollama-*.zip` and every link to them. The AI path was removed with it; practice capstone P06 (document search and RAG) is now provider-neutral (any embedding and chat model behind an interface). Databases 301 lesson 09 (pgvector) never needed Ollama.
- **Counts (from disk, updated 2026-12-08):** 15 tracks, 431 lessons (474 minus Ollama's 25 and Supabase's 18), 13 capstones with 74 chapters, 505 lessons and chapters in all, 10 practice capstones.
- **Supabase tutorial track deleted (user decision, 2026-12-08: the official Supabase docs are enough):** 18 lessons (101 8, 201 10), never run: `tutorials/supabase`, `source/supabase`, `packs/supabase.zip`, their entries in `docs/verify-results.json` (report rebuilt) and their `verify-logs`. The `backend-supabase` capstone stays and now links to the official docs at supabase.com/docs. Packs: 28 projects (15 tracks + 13 capstones).
- **Packs:** now ONE zip per project (15 tracks + 13 capstones = 28 projects, plus `code101-art-assets.zip`), built with `python scripts/build_packs.py`: `packs/<track>.zip` holds `<track>/<level-folder>/<phase-folder>/<lesson>/...`, `packs/<capstone>.zip` holds `<capstone>/<phase-folder>/<chapter>/...`. The old per-phase and `-all` zips were removed; PACK-READMEs, capstone READMEs and TDDs, the source-packs skill, README and CONTRIBUTING now name the project zip.
- **Verification record** re-keyed: design and web lessons that moved keep their PASS; the 6 merged Web 301 lessons and lesson 15 are not yet run.
- **Not changed (decision):** Flutter 201 and Angular 201 are NOT shortened. About 80 percent of their lines are code that the show-every-line rule requires, and there are no repeated blocks to cut.
- **Later items from the user:** make explanations correct and tutorials engaging; practice capstones are usable at any level; Docker-mode capstone work stays paused (below).
- **2026-12-08:** backend-dotnet (5/5) and backend-monolith (6/6) now pass on the host. Root causes fixed: Docker Desktop stopped (the verifier now starts it, `vd.ensure_engine`, and reports UNVERIFIED if it cannot), `expect_contains` now also reads stderr, monolith bugs (Xunit global using, `Idempotency` name clash with FastEndpoints, `curl -o /dev/null`, nested compiler types in an architecture test, two missing usings). The same patterns were scanned for in every other capstone: only backend-microservices has the Idempotency clash and its run is the next check.
- **Requirements are generated:** `python scripts/gen_requirements.py` writes `tutorials/<track>/REQUIREMENTS.md` and `capstones/<name>/REQUIREMENTS.md` (tools with check commands, pinned versions, packages, Docker images, host ports, all read from the source) and the index in `docs/REQUIREMENTS.md`; `--check` exits 1 when a page is stale. README status banners are generated too: `python scripts/verify_state.py sync-status`.

## Documentation audit 2026-12-08 (user: every step, nothing vague, draw.io, install/config clear, no bloat)

- **Done by about 90 agents** (rules in the session brief; summary): every track level (101/201/301, 46 agent runs) and every built capstone (13, then a second adversarial pass) was re-read in full. Each lesson/chapter now has a "What to install" or "Before you start" with exact versions and check commands, explicit folder/file/command steps, and stale maintainer text removed. Track READMEs got a per-OS install table; Web 101 lesson 01 now installs VS Code, a browser and Node (other tracks link to it).
- **Diagrams:** structure diagrams are draw.io (`.drawio`, uncompressed) in `capstones/<name>/diagrams/`, `capstones/_practice/<Pxx>/diagrams/` and `tutorials/<track>/diagrams/`; sequence/state/small flows stay Mermaid. 192 `.drawio` files, all pass `validate-drawio.ps1` (in `F:\Projects\Git\Claude\AgenticAssisstance\templates\workspace\.github\skills\designing-diagrams\scripts`). Each diagram is linked from the doc with a "How to read it" text. Tutorial diagrams are not in the source packs (they live in the repo).
- **Practice capstones P01-P10:** every TDD was rewritten as a complete spec (decisions table, setup with pinned versions and every config file, full data model, interfaces, state machines, rules with worked numbers, security matrix, 20-95 acceptance tests, traceability matrix, hour-exact sprint plan) and then second-pass reviewed (about 25-55 defects each fixed). P03 is WebSockets only, P09 Dear ImGui + SDL3 only, P10 SDL3 only, P01/P02 API first (UI is a stretch goal). `.github/skills/writing-tdds` templates, the Technical Design Author agent and `designing-capstones` now say so. The `_practice/README.md` table, the Design 201/301 lessons that cite P07 and other citations were reconciled.
- **Removed as bloat:** capstone `evidence/`, `captures/`, `verification/`, `tools/` folders, `ACCEPTANCE.md`, `CONTRACT-NOTES.md` (web-angular, merged into its TDD), `IMPLEMENTATION-NOTES.md`, `REFERENCES.md`, run dumps, "For maintainers" blocks in PACK-READMEs; `README.md` "Documents" table reduced to a contributors line. Kept: `_BRIEF*`, `_STATE*`, `VERSIONS.md`, `GLOSSARY`, `toolchain/`.
- **Code changes (text and source kept equal; labs need a rerun before sharing):** `withFetch()` removed in Angular 101/201 and Web 301 `app.config.ts`; Rust 201 lesson 09 test; Docker 201 Trivy pinned to 0.77.0 (labs 04, 09); Rust 301 `supply-chain.yml`; Flutter 201 `offline_banner.dart` import, Flutter capstone `tasks_screen.dart`/`sync_screen.dart`; supabase capstone `config.ts` (`db` host) and `.gitignore` (`.env.production`); microservices `Telemetry.cs` comment.
- **Checks run (no lesson code executed):** `verify_labs.py --static source` 505 ok, `--static capstones` 74 ok, `check_md_links.py` 6696 links 0 broken, `gen_requirements.py --check` clean, packs rebuilt (29 zips).
- **Still open (not done, need decisions or a real run):** (1) every "not confirmed" item the agents listed (winget ids, exact UI labels, typical outputs) is marked "typical" in the text and needs the first real run; (2) `_BRIEF-*`/`_STATE-*` files still say "not run" in places; (3) `docs/PROGRESS.md` (88 KB) and the maintainer docs in `docs/` were not trimmed; (4) generated `REQUIREMENTS.md` lists Python from `verify.json` requires although learners of some labs need none (`web-react`, `web-101`), and backend-monolith lists port 15672 (read from the paused toolchain); (5) verify records for edited lessons are stale until `python scripts/verify_labs.py <path>` is run.

## Persona review 2026-12-08 (read-only walk-throughs after the audit; nothing was changed except two README fixes)

Scores (1-5): **beginner** first 5 minutes 2, install 3, step completeness 4, pick-what-you-want 3, motivation 3. **Intermediate** placement 2, depth 4, exercises 2, capstone realism 3, find-by-topic 2. **Senior** accuracy 3, trade-offs 4, security 3, honest status 2, value 3. **Architecture learner** path coherence 4, depth 3, worked examples 4, cherry-picking 3.

- **Navigation (the user's "nit-pick what to learn" goal):** no topic index, no per-track skills checklist or entry lesson, `docs/paths/*` are 60-90 checkbox lists with no "start here, stop here" and no `docs/paths/README.md`; the architecture lessons are mixed into the code-lesson numbering with no Architect page. Root README is jargon-heavy with no "free, start here, about 12 h" box. Web 101 lesson 01 forces a Node install that lessons 01-07 do not use; Python 101 lesson 01 has 6 setup steps before the first win. `docs/SETUP.md` is a 12-row tool matrix sent to beginners.
- **Status honesty:** README calls unrun lessons drafts while VERIFY-STATUS says 477/505 passed; `docs/CURRICULUM.md` lines 15, 19, 128-129 still say C++ 301 and the monolith/microservices capstones are "not run"; of 100 301-level labs only 17 have a logged `verify_labs.py` run (55 maintainer-reported, 28 pre-logging). Lesson front matter `verified:` looks the same for all. Python 3.15.2 appears as "verified on" while front matter pins 3.12.
- **Senior content findings (fix list):** (1) platform audit log can be forged by `tasks_app` (`capstones/platform/source/.../schema.sql:302` INSERT grant, actor from a session setting; TDD.md:289 claims tamper-proof) -> SECURITY DEFINER trigger owned by an audit role, revoke INSERT; (2) P05 webhook route runs as `p05_system` with all-tenant RLS (`_practice/P05/TDD.md:964,1026`) -> `p05_webhook` insert-only role; (3) Databases 301 lesson 08:469 "RPO 0 with ANY 1 across two zones" is wrong -> `FIRST 1` with the remote standby or three zones; (4) p95 from 25 requests (platform TDD.md:63, copied to microservices TDD.md:70) -> constant-arrival-rate method of P05 section 12; (5) hard procedures are described, never performed (PITR/failover in DB 08, cosign gate in Docker 02, no vulnerability scan in Docker 301, manual microservices drills); (6) no migrations/rollback story (expand/contract, `lock_timeout`, `CREATE INDEX CONCURRENTLY`), Keycloak runs `start-dev` with no backup; small: Docker 02:384 `notation` is current, Go 08:175 add `ReadHeaderTimeout`, `postgres:18` data-dir move, BFF for browser tokens.
- **Intermediate findings:** Go and React capstones ship no tests (backend-go TDD.md:28,285; web-react TDD.md:24,363); Databases 201 lesson 07 uses a 4-row table so no index is ever used (seed 100k rows with `generate_series`); many exercises are one TODO line (Python 201 L09, Go ch01, web-react ch01); setup boilerplate swamps content (one shared lab-setup page); web-react ch01 still has a "Draft: not yet run" banner; missing at 201: transactions/isolation/locking, ORM relationships and N+1, caching and queues, CI, observability.
- **Architecture gaps (ids checked to exist):** ordered path = design 101 01-04, 06, 07, 17-19; 201 13-15, 16-19, 20-22; 301 10-13, 14-19; databases 301 07-08; docker 301 01, 08, 09; then the platform, monolith, microservices TDDs and P05/P07/P08. Missing lessons: quality-attribute workshop and weighted trade-off matrix, event sourcing/CQRS/schema evolution, API versioning and deprecation, standalone threat-modelling workshop, multi-region and DR (RPO/RTO), Conway/team topologies/build-vs-buy, case studies and design-interview katas, fitness functions and governance.
- **Fixed already:** `tutorials/README.md` broken Kotlin/Databases table row and the lesson count (431).

## PAUSED 2026-12-07: capstone Docker mode (resume here)

Goal (user): every service capstone has a compose file that installs its tools and packages, and a verification run leaves nothing behind in Docker. Decisions: a tools container per capstone (SDK + packages; host needs only Docker); a new `verify_labs.py --docker` mode kept next to the host mode (a lab counts as verified in the mode it ran; stored as `<lesson>@docker` in `docs/verify-results.json`); learners and the verifier use the same files; GUI capstones (desktop-c, desktop-cpp, mobile-flutter) are out of scope.

- **Built:** `scripts/verify_docker.py` (Toolchain class, `sweep()`, `remove_new_images()`), `--docker` and `--keep-images` in `scripts/verify_labs.py`, Docker-mode section in `docs/VERIFY-STATUS.md`. Every run sweeps `code101-verify-*` leftovers (stopped containers, volumes, networks) before and after and removes images pulled by the run plus the build cache.
- **How it works:** `capstones/<name>/toolchain/` = `Dockerfile`, `entrypoint.sh` (socat forwarders so `localhost:<port>` and `127.0.0.1:<port>` reach the host's published ports; a token issuer must match exactly), `compose.toolchain.yaml`, `toolchain.json` (`route` = commands run in the container, `forward` = ports, `ports` = server port published only when a routed `bg` step exists). `docker`, `curl` and python steps that mention docker/subprocess stay on the host. A step can force a side with `"on": "host"|"tools"`.
- **Passing in Docker mode:** backend-dotnet 5/5 (incl. the four that failed on the host run), backend-go phases 1 and 2.
- **Toolchains written, NOT yet run:** backend-go phases 3 to 7, backend-rust, backend-monolith, backend-microservices, web-angular, web-react, backend-python, platform. Expect per-capstone fixes (bind address env, extra forwarded ports, Windows-style paths in commands such as `src\x`, `set "K=V"&&` is converted).
- **backend-supabase:** no toolchain yet. The Supabase CLI starts its own Docker stack with host bind-mount paths, so it needs special handling (keep the CLI on the host, or mount the work folder at an identical host path).
- **Still to do:** run each capstone with `python scripts/verify_labs.py --docker capstones/<name>`; add a "Run it all in Docker" section to each capstone README; update `docs/REQUIREMENTS.md` (capstones need only Docker, Git and Python for the verifier); optionally a docs page for the Docker mode.
- **Failing in host mode, to fix later today (user):** backend-monolith 01 to 04 (solution build fails), backend-dotnet 02 to 05 (they pass in Docker mode, so the host failure looks environmental).
- **Docker state when paused:** clean; only the user's `c101-*` and `quicksummary-*` stacks remain.

## Direction 2026-12-11 (user)

- **Capstone verification is finished: no more capstone verification or Docker-mode runs.** The "PAUSED" Docker-mode section above is shelved. The project is considered complete; only minor updates follow.
- **New: Unity section (`unity/`).** Plug-and-play MD guides plus drop-in scripts. Decisions: top-level `unity/` with its own README and zip (`packs/unity.zip`, built by `python scripts/build_packs.py unity`); Unity 6000.0 and newer; **scripts are standalone, no Pretzel dependency** (https://github.com/Uee03/Pretzel is the tested source of truth, linked in each "With Pretzel" box). Layout, style and page template: `unity/STYLE.md`. **Wave 1 (8 topics, `unity/01-foundations/`) written 2026-12-12**, each with a demo-scene builder (`Code101 > Demo Scenes > ...`); all 8 scenes build and play clean in batch mode (183 checks). The generated scenes were copied with their `.meta` files into the user's `test2d` (`Assets/Code101/<Topic>/{Runtime,Editor,Demo}`); this replaced an earlier script-only copy of topics 02 to 06 I had made there. **Rule (user, 2026-12-13): `test2d` holds general scripts that work in 2D and 3D and is the only place they are tested; `test3d` (URP 3D template) is only for 3D-specific behaviours and controllers.** Wave 1 is general, so nothing of it lives in `test3d`.; waves 2 to 5 planned (controllers, world and look, graphics and UI, packages and netcode). The user's test projects `F:\Projects\Local\Unity\test2d` and `test3d` (Unity 6000.6.12f1, editors kept open by the user) are never modified; compile and smoke runs use a throwaway copy `F:\Projects\Local\Unity\code101-ci` in batch mode. Pages say "compiles on 6000.6.12f1, logic smoke-tested, not yet played, not compiled on 6000.0".

- **Unity study done 2026-12-11:** 17 Unity e-books read; links in [unity/SOURCES.md](unity/SOURCES.md) (repo, links only). Notes (paraphrased, page refs, outside the repo) and the topic index live in the Copilot session folder `files/notes/INDEX.md` plus `files/books/` (PDFs never committed); if the session folder is lost, re-download from the SOURCES links and re-read. Pretzel code style notes: `files/notes/pretzel-style.md` (explicit types, braces, `_camelCase`, `string.Equals` with `StringComparison`, read-only collections, one type per file, thin MonoBehaviours with plain C# logic). Static checker copy: `files/tools/Test-CodeStandards.ps1` (Pretzel's line checks; run with `-Path unity/01-foundations`).
- **Unity wave-1 smoke test 2026-12-12:** Unity 6000.6.12f1 batch run in the throwaway CI project `F:\Projects\Local\Unity\code101-ci` (runner `Assets\CI\Editor\Code101Smoke.cs`, outside the repo): 103 checks passed, 0 failed (edit mode only; play-mode behaviour such as tween/coroutine ticking, physics callbacks and live input is untested). Bugs fixed: `HealthBehaviour` ignored modifiers that raise damage, `CharacterStats.Heal` raised `HealthChanged` at full health, `SaveKey` accepted Windows device names (con, nul, com1...), `SaveSlots` accepted an empty or null name. Run without `-quit`, because the async save checks need the editor to keep ticking.

## Next actions (in order)

1. **Navigation and first impression (proposed 2026-12-08, awaiting user go):** `docs/TOPICS.md` (topic -> lesson, time, prerequisites); a 3-line "free, start here, about 12 h" box at the top of the root README; "I want to..." start pages (first website, data, an API, an app, architecture); per-track skills checklist and 3-lesson "starter slice"; `docs/paths/README.md` with "stop here" points; an Architect path page (ids above); make Node optional in Web 101 lesson 01; beginners skip `docs/SETUP.md`. Later: generate `docs/catalog.json` from lesson front matter (goal, level, time, tools) and a small static site with search and filters.
2. **Status honesty:** generate each lesson's `verified:` line from `docs/verify-results.json` (include how the pass was obtained: logged run, maintainer-reported, pre-logging); reconcile README, `docs/CURRICULUM.md` and VERIFY-STATUS counts; then rerun the labs edited in the audit (list in the audit section) and all 301 labs through `python scripts/verify_labs.py <path>`, one filter per run.
3. **Senior fix list** (see Persona review): audit-log forgery, P05 webhook role, DB 301 lesson 08 replication answer, p95 sample size, migrations/rollback chapter, Keycloak production mode.
4. **Exercises and capstone tests:** real 3-rung exercises, 100k-row index lesson, shared lab-setup page, testing chapter for the Go and React capstones.
5. **Gap lessons:** the 201 topics and architecture lessons listed under Persona review; C 301 and Flutter 301 later (user, 2026-12-01).
6. Finish the paused Docker mode (section below) and the 8 failing host-mode labs it lists; user confirms D1 and D10; update the stale `_BRIEF-*`/`_STATE-*` files ("not run"), trim `docs/PROGRESS.md`, fix generated REQUIREMENTS sources (Python for labs that need none, port 15672).
7. Update this file after every block. Authoring rules: general-purpose agents with `docs/WRITING-BRIEF.md`; no code is run unless the user lifts the 2026-11-23 rule.

## Open questions

- D1 (what "101" means) and D10 (extra art to bundle). Everything else in PLAN.md section 2 is decided or defaulted.
- Decided: desktop-cpp and practice P09 use Dear ImGui + SDL3 (no Qt); desktop-c and P10 use SDL3 (no GTK).
- Authentik: decided 2026-12-01: one overall zero-to-hero lesson (`tutorials/authentik`), no full 101/201/301.
- License: MIT for all lesson text and code (user, 2026-11-23); art stays CC0 / brand marks reserved. Learning is free choice: any track, any order; any backend pairs with any client (`capstones/README.md`); prerequisites are recommendations only.

## Verification scope (user instruction 2026-11-23, supersedes the smoke-test rule below): NO smoke tests

Authors write lessons and source code and do **not** execute code, build, start servers or use Docker. Use `python scripts/verify_labs.py --static <filter>`
(executes nothing: compares lesson text with code files and expected output, checks verify.json parses). Mark new lessons `verified: not yet run` and
`written (not run)` in `_STATE-<level>.md`. Lessons written before this instruction (101 tracks, platform and four backend capstones) stay verified.
Earlier text (kept for reference, not the current rule):

Verification proves the **environment works and the code runs once**. It is a smoke test, not a test suite:

- Run each lab's program once with a small input and check its output. Do **not** run unit-test suites, linters or benchmarks as verification
  (lessons may still teach testing; the verifier does not run those tests).
- **Docker / Compose labs are temporary.** The verifier starts them under a throwaway project name (`code101-verify-<lesson>`), probes once, and
  **always cleans up** (`docker compose -p <name> down -v --remove-orphans`) through the `cleanup` list in `verify.json`, even when a step fails.
  Never leave containers, networks or volumes behind. Never publish a fixed host port that another lab uses (see the port table below).
- **Lessons show every Docker configuration** a learner needs: the full `docker-compose.yml`, `Dockerfile`, `.env` / `.env.example`, `.dockerignore`,
  the commands to start, check, view logs and stop, and the expected output. `verify_labs.py` already enforces that every line of every file in `code/`
  appears in the lesson text.

| Host port | Used by |
|-----------|---------|
| 5432 | Databases track (Postgres) |
| 8080 | Docker 101 sample web app |
| 8081 | Docker 101 second service |
| 5173, 4200 | Vite (React) / Angular dev servers |
| 8000 | Capstone backends (one at a time; same contract, same port) |
| 8180 | Keycloak (capstone platform; avoids 8080) |
| 8190, 9100, 5434 | The shared c101 Docker stack on this machine (Keycloak, Authentik, database), chosen because another project uses 8180, 9000 and 5432. Defaults in .env.example are 8180, 9000, 5432. See docs/STACK.md |
| 9000 | Authentik web UI (the shared stack and the Authentik lesson); also the management port of a Keycloak started by another project, so run only one |
| 54321, 54322, 54323 | Supabase local API, database, Studio (ackend-supabase) |
| 5672, 15672 | RabbitMQ and its management UI (ackend-microservices, loopback only) |
| 16686 | Jaeger UI (ackend-monolith and ackend-microservices, compose profile) |
| 8190 | Suggested Keycloak port when 8180 is taken by another project |

Docker 101 labs do not publish Postgres to the host (apps reach it by service name), so they never clash with the Databases track.

## Verifier features

- `requires`: tools that must exist, otherwise the lesson is UNVERIFIED (never a pass).
- `steps`: commands run in a clean copy; `cleanup`: commands that **always** run afterwards (use for `docker compose down -v`, killing servers).
- On Windows the verifier reloads PATH from the registry first, so tools installed after a terminal opened (Go, Rust, Docker) are found.

## Working protocol (saves tokens)

1. Read this file, then only the relevant track `_STATE-<level>.md` and `_BRIEF-<level>.md`.
2. Search, then view line ranges. Never reload `docs/LINKS.md` in full; use the per-track brief.
3. One lesson per author-agent run; reviewers use the checklist, not free reading.
4. Record decisions here (one line each), not in chat.
5. Never write unverified code into a lesson; mark and log it in `_STATE-<level>.md` if a toolchain is missing.
6. Run `python scripts/verify_labs.py <filter>` after any code or lesson change; `python scripts/build_packs.py <filter>` to rebuild zips.

## Decision log

| Date | Decision |
|------|----------|
| 2026-11-23 | Link tiers: official docs first; Medium and duplicate listicles dropped. |
| 2026-11-23 | Level codes 101/201/301; Angular and React lessons are parallel. |
| 2026-11-23 | User: security, identity and API craft taught inside capstones, no separate tracks. |
| 2026-11-23 | User: WebGL dropped. |
| 2026-11-23 | User: show all steps; "refer to previous steps" only when genuinely identical. |
| 2026-11-23 | User: source packs per level of every track, split into phases (zips via `build_packs.py`). |
| 2026-11-23 | User (credits nearly exhausted): finish lessons only; no start-here pages. Angular, React, Flutter, Kotlin written at 101 (12 each) and 201 (10 each); 301 not planned for these four. Platform primers, Docker 101/Databases 101 fixes and the cross-link pass are done. **Nothing since the "no smoke tests" instruction has been run or checked; run `verify_labs.py` before sharing.** | Start-here pages done: `docs/START-HERE.md` and `docs/paths/{backend,web,mobile}.md`. Capstone readiness checklists were skipped by request. Not started: C 201/301, C++ 201/301, Supabase. Written (not run): C 101 and C++ 101 (12 lessons each) and capstones `desktop-c` and `desktop-cpp` (5 chapters each; they need a `tasks-desktop-client.json` Keycloak client, a platform v1.1 backlog item). Zips are now published in `packs/`. |
| 2026-11-23 | User: capstones are modular: one `platform` contract + backends Python, ASP.NET, Go, Rust + web Angular and React + mobile Flutter and Kotlin (mobile on ASP.NET/Python/Go only). Every capstone has a TDD first. |
| 2026-11-23 | User: also TDD-only practice capstones, 1 to 3 month sprints in weekly phases (planned in `capstones/_practice/`; now 10, the Unity one was removed 2026-12-01). Android Studio + SDK 37.2 are installed (Kotlin can be verified). |
| 2026-12-01 | User: C/C++/Flutter/Kotlin 301 later; Supabase 101+201 and the backend-supabase, backend-monolith and backend-microservices capstones written 2026-12-01 (not run); no client-framework unit-test lessons; one Authentik zero-to-hero lesson; publish source packs as zips in packs/ with the repo; add newcomer, help and community docs. |
| 2026-12-01 | User: Keycloak capstones + Authentik capstones; learner picks one. Authentik guide and capstone written (not run); one provider/client id 	asks-clients (ADR-1 in its TDD, because backends accept one issuer that contains the app slug). Stale dist/ deleted. **Superseded 2026-12-07: the Authentik capstone was removed; the guide and the 101 lesson stay.** |
| 2026-12-01 | Owner allowed running ONLY desktop-c and desktop-cpp: both build and run on Windows (MSVC), desktop-cpp has 20/20 Catch2 and ASan clean, desktop-c ran a real PKCE sign-in against Keycloak and the Python backend. Supabase 101+201, backend-supabase, backend-monolith and backend-microservices (C#, YARP, RabbitMQ) written, not run. Unity removed from the plan. |
| 2026-12-01 | Shared Docker stack: root compose.yaml (project c101, profiles data, keycloak, authentik), .env.example (universal keys, the names the capstones use) and scripts/make_env.py; .env is git-ignored. Running and healthy here; akadmin, kcadmin and sample-user logins tested. scripts/verify_unverified.ps1 installs uv, buf, protoc plugins, kind and helm into a temporary .tools folder. Decided 2026-12-01: C (C 101, C 201, desktop-c) is NOT verified by running because its 28 labs call gcc by name and no second compiler is to be installed. The 81 lesson-text-vs-code static failures were handed to fix agents the same day. C++ 301 written. |
| 2026-11-23 | Tutorial tooling lives in `Code101\.github`; stack bundles go to the Claude templates repo in the wave that needs them. |
| 2026-12-11 | User: add a stand-alone Keycloak track like Authentik (lesson + 9-page guide) and make clear the learner may choose Keycloak or Authentik for any capstone, with ASP.NET built-in JwtBearer shown for both. Written (not run): `tutorials/keycloak` (101 lesson, `GUIDE.md`, `guide/01-07`, 4 draw.io diagrams, brief/state/glossary/requirements), `source/keycloak` (`--static` passes), `capstones/IDENTITY-PROVIDERS.md` (+ `capstones/diagrams/identity-provider-choice.drawio`), and Authentik appendices/notes in the capstone chapters corrected (Authentik `roles` mapping returns `realm_access.roles`). **To do before sharing:** `python scripts/build_packs.py keycloak` (`packs/keycloak.zip` missing; README links it), regenerate `tutorials/keycloak/REQUIREMENTS.md` with the generator, full verifier run, check the risks list in `tutorials/keycloak/_STATE-101.md`. |
| 2026-12-07 | User: platform-authentik removed; patterns + architecture merged into `design`; Angular/React 301 replaced by a general Web 301 (see "Restructure 2026-12-07"). The same day: Kotlin and mobile-kotlin were removed, then the Kotlin track (101 and 201 only) was put back by user decision; mobile-kotlin stays deleted (no Kotlin capstone). |
