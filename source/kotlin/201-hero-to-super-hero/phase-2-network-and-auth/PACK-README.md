# Kotlin 201, Phase 2: Network and auth

Source pack for lessons 04 to 06 of **Kotlin 201 (Hero to Super Hero)**: a generated API client, RFC 9457 problem details, and OIDC PKCE sign-in with AppAuth. The app is **Tasks Mini** (package `com.code101.tasks`, application id `com.code101.tasks.lab`), a small client for the Tasks and Teams platform contract.
The optional source is also available at https://github.com/Uee03/Code101 under `source/kotlin/201-hero-to-super-hero/phase-2-network-and-auth/` (**Code > Download ZIP**). Every file needed is shown in the lessons (the generated client and the copied contract are the exception: they are produced by `openApiGenerate`, see lesson 04).

**Status: written (not run).** Nothing in this pack has been built or run yet.

| Folder | Lesson | You build / exercise |
|---|---|---|
| `04-generated-api-client` | A generated API client with Retrofit and OkHttp | generator task, network module, `/health` line / `callerName()` |
| `05-errors-and-problem-details` | Errors and RFC 9457 problem details | `ApiProblem`, parser, remote repository, field errors / 413 message |
| `06-oidc-pkce-appauth` | OIDC PKCE login with AppAuth and secure token storage | Keycloak sign-in, Keystore vault, bearer interceptor / `needsRefresh` |

Each lesson folder has `code/` (the whole project at the end of the lesson), `exercise/starter/`, `exercise/solution/` (only the changed files, full paths below `app/`) and `verify.json` (maintainer steps for a later run; learners can ignore it).

## Running against the platform

Lessons 04 to 06 need the platform (Keycloak on 8180) and one backend (ASP.NET, Python or Go) on 8000, and therefore Docker Desktop. The shared contract and the Keycloak realm live in `capstones/platform`; the simplest start is a backend folder that already contains the whole stack. In a terminal (Windows PowerShell or macOS and Linux Terminal), from the root of the Code101 repository:

```text
cd capstones/backend-python/source/phase-5-hardening/05-hardening/code
```
Create the configuration file: Windows `Copy-Item .env.example .env`; macOS and Linux `cp .env.example .env`. It holds fake local values; change nothing. Then:
```text
docker compose up -d --build --wait     (Postgres, Keycloak on 8180 and the API on 8000; expect three Healthy lines)
docker compose down -v --remove-orphans (when you are done)
```

Lesson 04 lists the Docker install, the port check and the health check step by step ("Start and stop the platform"). Other backends (`capstones/backend-dotnet`, `capstones/backend-go`) are started as their READMEs describe; run one backend at a time. On an emulator the API is `http://10.0.2.2:8000` (set by `BuildConfig`) and Keycloak is reached with `adb reverse tcp:8180 tcp:8180` (lesson 06, Run it, step 2). The realm allows exactly one redirect URI, `com.code101.tasks:/oauth2redirect`: install only one app that uses it at a time (this lab app or the Flutter capstone app).

## Not in the pack

`gradlew`, `gradlew.bat`, the wrapper jar and `local.properties` (create the wrapper with the Gradle `wrapper` task, see "How to run" in the phase 1 pack README; Studio writes `local.properties`). No keystore, signing key or secrets; the OIDC client is public and uses PKCE.

## Needs

Everything from phase 1 plus Retrofit 3.0.0, OkHttp 5.5.1, OpenAPI Generator CLI 7.27.0 (run by Gradle), AppAuth 0.11.1 and DataStore 1.3.0 (lesson 06).
Lesson text: `tutorials/kotlin/201-hero-to-super-hero/phase-2-network-and-auth/`.

Next: phase 3, Offline and quality.
