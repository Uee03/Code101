# Mobile client in Kotlin and Jetpack Compose

Native Android Tasks and Teams, paired with mobile-flutter. Same five chapter numbers, M-xx requirements,
and S1-S10 screen names. Application id: com.code101.tasks.kotlin. Registered redirect:
com.code101.tasks:/oauth2redirect; logout: com.code101.tasks:/logout. Install one mobile twin at a time.

**Status: written (not run).** The user stopped execution during authoring. Every final chapter has
`verified: not yet run`; historical build/error captures are not verification of the final snapshot.
Only static lesson/source comparison and pack building are allowed in this work block.
Static comparison: 5 chapters checked, 0 failed; 0 smoke PASS claims.

## Chapters and complete phase snapshots
| Chapter | Tutorial | Source pack |
|---|---|---|
| 01 Setup and generated client | [01](tutorials/phase-1-setup/01-setup.md) | mobile-kotlin-phase-1-setup.zip |
| 02 Auth (PKCE) and secure storage | [02](tutorials/phase-2-auth/02-auth.md) | mobile-kotlin-phase-2-auth.zip |
| 03 Screens and state | [03](tutorials/phase-3-screens/03-screens.md) | mobile-kotlin-phase-3-screens.zip |
| 04 Offline cache, sync and errors | [04](tutorials/phase-4-offline/04-offline.md) | mobile-kotlin-phase-4-offline.zip |
| 05 Build, run and ship | [05](tutorials/phase-5-ship/05-build-run-ship.md) | mobile-kotlin-phase-5-ship.zip |

Each source/phase-N-slug contains PACK-README.md and NN-slug/{code,exercise/starter,exercise/solution,verify.json}.
code is the whole app at that point. Exercises are small English-UK resource overlays, not duplicate projects;
one future APK build compiles both default English and the answer overlay. The all.zip combines five phases.
Ready-made zips are published in the repository's [`packs/`](../../packs) folder (built by `python scripts/build_packs.py`).

## What is included
- Pinned wrapper/AGP/Kotlin/Compose, generated Retrofit interfaces and DTOs from an unchanged platform contract.
- AppAuth system-browser code + PKCE, a Keystore AES-GCM vault and serialized refresh/persist-before-use.
- MVVM ViewModels, lifecycle-aware StateFlow, typed navigation, localized copy and accessible control semantics.
- Teams, Projects, Task list, Task detail/comments, Create or edit task, Conflict sheet, Settings and Sync queue,
  plus Session check and Login. UI is isolated from Retrofit and Room by domain interfaces.
- Persisted backend preset/root selection, with a custom-host token-destination warning.
- A Room cache and transactional outbox with ordering, immutable sent request bodies, idempotency,
  quoted version ETags, explicit null merge patches, problem details, Retry-After, conflicts and WorkManager.
- APK/AAB configuration, no-backup rules, debug-only local HTTP, release HTTPS guard/R8, private signing guide.
- Ten Android vectors converted only from assets/art CC0 icons; source SVGs/license are added to each pack.

## Start reading
Read [the approved design](TDD.md), [version evidence](VERSIONS.md), [glossary](GLOSSARY.md) and
[status](_STATE.md). The TDD is preserved as the original design snapshot; its original Draft header is not a
statement that this implementation has been executed. The source pack README gives later-run commands.
Do not start a build or server during the current writing-only session.

When a future verification run is authorized, the SDK helper creates ignored local.properties from
ANDROID_HOME or the conventional SDK location. No sdk.dir, build/, .gradle/, .idea/, keystore or private
password configuration is shipped. Reuse the normal Gradle cache. No global Gradle is required.

## Manual platform/backend session
[Chapter 05](tutorials/phase-5-ship/05-build-run-ship.md) shows the complete locked temporary session using
the finished backend-python Compose files by default. ASP.NET and Go use the same local port 8000, one at a
time. Rust is not a mobile target. The helper is human-only and must stay inside
`python scripts/stack_lock.py tasksteams -- ...` while ports 8000/8180/5432 are used. Its finally block removes
only its project/volumes/orphans and built API image. No backend stack was started by this task.

Emulator API: host alias 10.0.2.2. Identity: localhost:8180 through adb reverse to preserve the configured
issuer. USB: reverse 8000 too and use localhost as API root. No emulator, adb server or dev server was started
by the author. All earlier Gradle invocations ended with wrapper --stop before the writing-only update.

## Design clarifications and limits
1. Chapter 02 guards the placeholder; intended feature-route restoration and the delete-offline-data choice
   are integrated in 03 when the real screens/cache boundary exist.
2. A pending create can absorb edits only before sending starts. After an uncertain response its immutable
   body/key must be retried; later edits depend on it. This narrows the TDD wording to preserve idempotency.
3. Outbox seq is SQLite's integer primary key and UUID id has a unique index. SQLite cannot auto-generate a
   second non-primary-key integer alongside a text primary key. Parent id supports dependent comments.
4. The design's OutboxProcessor is the repository's sync() method in this teaching implementation, sharing
   one mutex with Worker callers. RoomStore rewrites a small bounded snapshot transactionally; large caches
   need per-row DAO writes before any performance claim. Startup/performance/durability targets are unmeasured.
5. Reproducible SVG conversion is scripted; equivalent Vector Asset Studio import steps are shown, not claimed
   to have been automated. Generated APIs/wrapper/schema files have explicit skip_lesson_check inventories.
6. M-01's literal http:// search must mean authored Kotlin feature/configuration code: XML namespace URIs,
   the unchanged contract, generated docs and tutorial prose necessarily contain http://.
7. WorkManager's 15-minute minimum is not a delivery deadline; force-stop/Doze/quotas can delay background work.
8. The demonstration example.invalid deep links are not owned/verified Android App Links. A real release needs
   owned HTTPS API/identity origins and a separately registered/verified link deployment if that is desired.

No new platform contract defect was established. Section 12.1 Decision behavior is consumed, not patched:
task-only If-None-Match, case-insensitive headers, JSON replay semantics, 413 and retryable outage handling.
The platform/backends and shared documentation/scripts were not edited.

## Still not run
Final build/Gradle resolution, browser sign-in/sign-out/refresh/deep links, backend interoperability,
TalkBack/contrast/200-percent font, cold-start budgets, process-kill durability, background timing,
private-key signing and Play upload. The future recipes contain no unit/instrumented tests or emulator.
