# Capstones: pick any backend and any client

Every capstone builds the same product, **Tasks and Teams**, against one shared contract ([platform](platform/README.md)). Because of that, **any backend works with any client**. Learn whatever you like, in any order, then apply it here.

You are never required to finish a track first. The "Recommended before you start" column is advice based on current practice, not a gate.

## Choose a pair

**Then choose a backend shape.** The backends are the same contract in different shapes: a plain service (Python, ASP.NET, Go, Rust), a [modular monolith](backend-monolith/README.md), [microservices](backend-microservices/README.md) or [Supabase](backend-supabase/README.md). Doing the monolith and then the microservices capstone back to back shows the trade-offs.

**Identity provider: your choice, Keycloak or Authentik.** **Keycloak** is the default: the [platform](platform/README.md) capstone sets it up and every client and backend README is written against it. **Authentik** is an equal alternative, and either one plugs into any backend and any client: [IDENTITY-PROVIDERS.md](IDENTITY-PROVIDERS.md) holds the shared identity contract, a Keycloak-or-Authentik decision table, the settings of every backend and client, ASP.NET Core JwtBearer for both, and a plug-it-in checklist. Each provider has its own standalone track: the [Keycloak guide](../tutorials/keycloak/GUIDE.md) and the [Authentik guide](../tutorials/authentik/GUIDE.md), with the one-lesson [Authentik 101](../tutorials/authentik/101-zero-to-hero/phase-1-identity-with-authentik/01-authentik-zero-to-hero.md) for the swap. The API contract stays the same: a backend needs only three configuration values and no code change, a client needs a few settings (and for some clients one or two code lines; Step 15 of the lesson lists them), and the 18-check conformance script still gets its test tokens from Keycloak, so run it against the Keycloak stack.

| | Angular (web) | React (web) | Flutter (mobile) |
|---|:---:|:---:|:---:|
| **Python** (FastAPI) | yes | yes | yes |
| **ASP.NET Core** | yes | yes | yes |
| **Go** | yes | yes | yes |
| **Rust** (Axum) | yes | yes | no |
| **ASP.NET modular monolith** | yes | yes | yes |
| **ASP.NET microservices** | yes | yes | yes |
| **Supabase** (Postgres + Edge Functions) | yes | yes | yes |

The mobile capstone targets the Python, ASP.NET and Go backends only. **Kotlin has lessons ([Kotlin 101](../tutorials/kotlin/101-zero-to-hero) and [201](../tutorials/kotlin/201-hero-to-super-hero)) but no capstone:** the Flutter app is the only mobile client here, and a Kotlin learner can build the same Tasks and Teams client in Kotlin as a [practice project](_practice/README.md) against the contract. The desktop clients ([desktop-c](desktop-c/README.md) and [desktop-cpp](desktop-cpp/README.md)) work with every backend that passes the conformance script. Every pair needs the [platform](platform/README.md) contract, which each capstone README explains how to copy or run.

Examples: ASP.NET + Flutter = [backend-dotnet](backend-dotnet/README.md) then [mobile-flutter](mobile-flutter/README.md). Go + React = [backend-go](backend-go/README.md) then [web-react](web-react/README.md). A client capstone can also run against any finished backend in this folder, so you can build only the half you want.

## The capstones

| Capstone | Builds | Recommended before you start |
|----------|--------|------------------------------|
| [platform](platform/README.md) | OpenAPI contract, Postgres schema, Keycloak realm, conformance script | Primers in the capstone (Git, HTTP and REST, OpenAPI, OAuth2 and OIDC); [Docker 101](../tutorials/docker/101-zero-to-hero); [Databases 101](../tutorials/databases/101-zero-to-hero) |
| [backend-python](backend-python/README.md) | FastAPI service | [Python 101](../tutorials/python/101-zero-to-hero) and [201](../tutorials/python/201-hero-to-super-hero), optionally [301](../tutorials/python/301-super-hero-to-legendary); Databases 101 and 201 |
| [backend-dotnet](backend-dotnet/README.md) | ASP.NET Core service | [C# 101](../tutorials/csharp/101-zero-to-hero) and [201](../tutorials/csharp/201-hero-to-super-hero), optionally [301](../tutorials/csharp/301-super-hero-to-legendary); Databases 101 and 201 |
| [backend-go](backend-go/README.md) | net/http service | [Go 101](../tutorials/go/101-zero-to-hero) and [201](../tutorials/go/201-hero-to-super-hero), optionally [301](../tutorials/go/301-super-hero-to-legendary); Databases 101 and 201 |
| [backend-rust](backend-rust/README.md) | Axum service | [Rust 101](../tutorials/rust/101-zero-to-hero) and [201](../tutorials/rust/201-hero-to-super-hero), optionally [301](../tutorials/rust/301-super-hero-to-legendary); Databases 101 and 201 |
| [backend-supabase](backend-supabase/README.md) | The same contract on Supabase: migrations, RLS, an Edge Function API, token hook | the [Supabase docs](https://supabase.com/docs/guides/getting-started); Databases 101 and 201; the [platform](platform/README.md) contract |
| [backend-monolith](backend-monolith/README.md) | ASP.NET Core modular monolith: module boundaries, outbox, architecture tests | [C# 101](../tutorials/csharp/101-zero-to-hero), [201](../tutorials/csharp/201-hero-to-super-hero) and [301](../tutorials/csharp/301-super-hero-to-legendary); [backend-dotnet](backend-dotnet/README.md) first is a good warm-up |
| [backend-microservices](backend-microservices/README.md) | ASP.NET Core microservices: YARP gateway, RabbitMQ, outbox/inbox, saga, observability | The monolith capstone, [Docker 201](../tutorials/docker/201-hero-to-super-hero), [Design 301](../tutorials/design/301-super-hero-to-legendary) (scale, resilience and evolution lessons 11 to 19) |
| [web-angular](web-angular/README.md) | Angular client | [Web 101](../tutorials/web/101-zero-to-hero); [Angular 101](../tutorials/angular/101-zero-to-hero) and [201](../tutorials/angular/201-hero-to-super-hero); optional depth: [Web 301](../tutorials/web/301-super-hero-to-legendary) (Angular parts) |
| [web-react](web-react/README.md) | React client | Web 101; [React 101](../tutorials/react/101-zero-to-hero) and [201](../tutorials/react/201-hero-to-super-hero); optional depth: [Web 301](../tutorials/web/301-super-hero-to-legendary) (React parts) |
| [mobile-flutter](mobile-flutter/README.md) | Flutter app | [Flutter 101](../tutorials/flutter/101-zero-to-hero) and [201](../tutorials/flutter/201-hero-to-super-hero) |
| [desktop-c](desktop-c/README.md) | Native C17 desktop client (SDL3, Nuklear, libcurl) | [C 101](../tutorials/c/101-zero-to-hero) and [201](../tutorials/c/201-hero-to-super-hero) |
| [desktop-cpp](desktop-cpp/README.md) | Native C++20 desktop client (SDL3, Dear ImGui) | [C++ 101](../tutorials/cpp/101-zero-to-hero) and [201](../tutorials/cpp/201-hero-to-super-hero) |

Newer to coding? Add the 101 lessons of your track and the [platform primers](platform/tutorials/phase-0-primers). Already experienced? Skim the capstone TDD (`TDD.md` in each folder) and start building. Not sure which tools to install? [REQUIREMENTS](../docs/REQUIREMENTS.md) lists what every capstone needs (tools, versions and host ports); [SETUP](../docs/SETUP.md) explains how to install them.

## What "done" means

Each capstone is done when it meets its own requirements and the shared checks. [RUBRIC](RUBRIC.md) says what done means for every kind of capstone. Track what you finished in [PROGRESS](../docs/PROGRESS.md). A backend is done when the conformance script prints `18 passed, 0 failed`.

## Recommendations (current practice)

- Use Docker for Postgres and Keycloak; the capstones ship the Compose files.
- Build the backend before the client so you can see real responses, or run a finished backend from this folder.
- Read the capstone's `TDD.md` first. It lists the requirements you are building.
- Pass the conformance script (`18 passed, 0 failed`) before calling a backend done.
- Do one backend and one client first. Come back and swap in another language to compare.

## Practice capstones

[`_practice/`](_practice/README.md) holds ten projects with a design document and no source code. Pick the one that fits your goal and level. P01, P02, P03, P05, P07 and P08 offer a choice of stacks; P04, P06, P09 and P10 fix one stack and one setup that the document specifies completely.

## Learning paths

The [paths](../docs/paths) pages are optional suggested orders: [backend](../docs/paths/backend.md), [web](../docs/paths/web.md), [mobile](../docs/paths/mobile.md), [desktop](../docs/paths/desktop.md) (C or C++) and [identity](../docs/paths/identity.md) (Keycloak, Authentik and OIDC sign-in). The others are [data and DevOps](../docs/paths/data-and-devops.md) and [design](../docs/paths/design.md). For your own checklist see [PROGRESS](../docs/PROGRESS.md), and for what done means see [RUBRIC](RUBRIC.md).
