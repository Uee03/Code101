# Capstones: pick any backend and any client

Every capstone builds the same product, **Tasks and Teams**, against one shared contract ([platform](platform/README.md)). Because of that, **any backend works with any client**. Learn whatever you like, in any order, then apply it here.

You are never required to finish a track first. The "Recommended before you start" column is advice based on current practice, not a gate.

## Choose a pair

**Then choose a backend shape.** The backends are the same contract in different shapes: a plain service (Python, ASP.NET, Go, Rust), a [modular monolith](backend-monolith/README.md), [microservices](backend-microservices/README.md) or [Supabase](backend-supabase/README.md). Doing the monolith and then the microservices capstone back to back shows the trade-offs.

**Then choose an identity provider.** Every pair works with **Keycloak** (the [platform](platform/README.md) capstone, the default in every client and backend README) **or Authentik** (the [platform-authentik](platform-authentik/README.md) capstone, which switches the same backends and clients over by configuration). Pick one and practise it; the contract and the 18-check conformance script are the same for both. New to Authentik? Read the [Authentik guide](../tutorials/authentik/GUIDE.md) first.

| | Angular (web) | React (web) | Flutter (mobile) | Kotlin + Compose (mobile) |
|---|:---:|:---:|:---:|:---:|
| **Python** (FastAPI) | yes | yes | yes | yes |
| **ASP.NET Core** | yes | yes | yes | yes |
| **Go** | yes | yes | yes | yes |
| **Rust** (Axum) | yes | yes | no | no |
| **ASP.NET modular monolith** | yes | yes | yes | yes |
| **ASP.NET microservices** | yes | yes | yes | yes |
| **Supabase** (Postgres + Edge Functions) | yes | yes | yes | yes |

The mobile capstones target the Python, ASP.NET and Go backends only. The desktop clients ([desktop-c](desktop-c/README.md) and [desktop-cpp](desktop-cpp/README.md)) work with every backend that passes the conformance script. Every pair needs the [platform](platform/README.md) contract, which each capstone README explains how to copy or run.

Examples: ASP.NET + Flutter = [backend-dotnet](backend-dotnet/README.md) then [mobile-flutter](mobile-flutter/README.md). Go + React = [backend-go](backend-go/README.md) then [web-react](web-react/README.md). A client capstone can also run against any finished backend in this folder, so you can build only the half you want.

## The capstones

| Capstone | Builds | Recommended before you start |
|----------|--------|------------------------------|
| [platform](platform/README.md) | OpenAPI contract, Postgres schema, Keycloak realm, conformance script | Primers in the capstone (Git, HTTP and REST, OpenAPI, OAuth2 and OIDC); [Docker 101](../tutorials/docker/101-zero-to-hero); [Databases 101](../tutorials/databases/101-zero-to-hero) |
| [platform-authentik](platform-authentik/README.md) | The Authentik twin of the platform identity chapter: Authentik stack, blueprint as code, switching backends and clients, hardening and a Keycloak migration | The [platform](platform/README.md) contract and database chapters 01 and 02; the [Authentik guide](../tutorials/authentik/GUIDE.md) and the one-lesson [Authentik 101](../tutorials/authentik/101-zero-to-hero/phase-1-identity-with-authentik/01-authentik-zero-to-hero.md); any finished backend and client |
| [backend-python](backend-python/README.md) | FastAPI service | [Python 101](../tutorials/python/101-zero-to-hero) and [201](../tutorials/python/201-hero-to-super-hero), optionally [301](../tutorials/python/301-super-hero-to-legendary); Databases 101 and 201 |
| [backend-dotnet](backend-dotnet/README.md) | ASP.NET Core service | [C# 101](../tutorials/csharp/101-zero-to-hero) and [201](../tutorials/csharp/201-hero-to-super-hero), optionally [301](../tutorials/csharp/301-super-hero-to-legendary); Databases 101 and 201 |
| [backend-go](backend-go/README.md) | net/http service | [Go 101](../tutorials/go/101-zero-to-hero) and [201](../tutorials/go/201-hero-to-super-hero), optionally [301](../tutorials/go/301-super-hero-to-legendary); Databases 101 and 201 |
| [backend-rust](backend-rust/README.md) | Axum service | [Rust 101](../tutorials/rust/101-zero-to-hero) and [201](../tutorials/rust/201-hero-to-super-hero), optionally [301](../tutorials/rust/301-super-hero-to-legendary); Databases 101 and 201 |
| [backend-supabase](backend-supabase/README.md) | The same contract on Supabase: migrations, RLS, an Edge Function API, token hook | [Supabase 101](../tutorials/supabase/101-zero-to-hero) and [201](../tutorials/supabase/201-hero-to-super-hero); Databases 101 and 201; the [platform](platform/README.md) contract |
| [backend-monolith](backend-monolith/README.md) | ASP.NET Core modular monolith: module boundaries, outbox, architecture tests | [C# 101](../tutorials/csharp/101-zero-to-hero), [201](../tutorials/csharp/201-hero-to-super-hero) and [301](../tutorials/csharp/301-super-hero-to-legendary); [backend-dotnet](backend-dotnet/README.md) first is a good warm-up |
| [backend-microservices](backend-microservices/README.md) | ASP.NET Core microservices: YARP gateway, RabbitMQ, outbox/inbox, saga, observability | The monolith capstone, [Docker 201](../tutorials/docker/201-hero-to-super-hero), [Architecture 301](../tutorials/architecture/301-super-hero-to-legendary) |
| [web-angular](web-angular/README.md) | Angular client | [Web 101](../tutorials/web/101-zero-to-hero); [Angular 101](../tutorials/angular/101-zero-to-hero) and [201](../tutorials/angular/201-hero-to-super-hero); optional depth: [Angular 301](../tutorials/angular/301-super-hero-to-legendary) |
| [web-react](web-react/README.md) | React client | Web 101; [React 101](../tutorials/react/101-zero-to-hero) and [201](../tutorials/react/201-hero-to-super-hero); optional depth: [React 301](../tutorials/react/301-super-hero-to-legendary) |
| [mobile-flutter](mobile-flutter/README.md) | Flutter app | [Flutter 101](../tutorials/flutter/101-zero-to-hero) and [201](../tutorials/flutter/201-hero-to-super-hero) |
| [mobile-kotlin](mobile-kotlin/README.md) | Kotlin + Compose app | [Kotlin 101](../tutorials/kotlin/101-zero-to-hero) and [201](../tutorials/kotlin/201-hero-to-super-hero) |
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

[`_practice/`](_practice/README.md) holds ten projects with a design document and no source code. Build them in your own stack once you have finished a pair.

## Planned

Mobile (Flutter and Kotlin) 301 and C 301 lessons are also planned for later.

## Learning paths

The [paths](../docs/paths) pages are optional suggested orders: [backend](../docs/paths/backend.md), [web](../docs/paths/web.md), [mobile](../docs/paths/mobile.md), [desktop](../docs/paths/desktop.md) (C or C++) and [identity](../docs/paths/identity.md) (Keycloak, Authentik and OIDC sign-in). The others are [data and DevOps](../docs/paths/data-and-devops.md), [AI](../docs/paths/ai.md) and [design](../docs/paths/design.md). For your own checklist see [PROGRESS](../docs/PROGRESS.md), and for what done means see [RUBRIC](RUBRIC.md).
