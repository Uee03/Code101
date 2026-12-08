# Versions (backend-monolith)

All pins are in `Directory.Packages.props` (packages), `global.json` (SDK), the Dockerfile and `docker-compose.yml` (images). They are aligned with [backend-dotnet](../backend-dotnet/TDD.md) (same .NET, FastEndpoints, EF Core, Npgsql and JwtBearer versions) so this capstone is a restructuring, not a different stack. All six chapters restored, built and ran with these pins on Windows 11 on 2026-12-07. The column "Checked on" is the date the version was read from the registry or the source named.

| Thing | Pin | Source read | Checked on |
|-------|-----|-------------|------------|
| .NET SDK / runtime | 11.0.100 / 11.0.0, `net11.0` | https://dotnet.microsoft.com/platform/support/policy/dotnet-core (supported until 14 November 2028) | 2026-11-23 |
| `mcr.microsoft.com/dotnet/sdk` | `11.0.100-alpine3.24` | backend-dotnet Dockerfile | 2026-11-23 |
| `mcr.microsoft.com/dotnet/aspnet` | `11.0.0-alpine3.24` | backend-dotnet Dockerfile | 2026-11-23 |
| FastEndpoints | 9.0.0 | https://api.nuget.org/v3-flatcontainer/fastendpoints/index.json (newest stable) | 2026-12-01 |
| FluentValidation (transitive of FastEndpoints) | 12.2.0 | https://api.nuget.org/v3-flatcontainer/fluentvalidation/index.json (newest stable); not referenced directly | 2026-12-01 |
| Microsoft.EntityFrameworkCore | 11.0.0 | https://api.nuget.org/v3-flatcontainer/microsoft.entityframeworkcore/index.json | 2026-12-01 |
| Npgsql | 11.0.0 | https://api.nuget.org/v3-flatcontainer/npgsql/index.json | 2026-12-01 |
| Npgsql.EntityFrameworkCore.PostgreSQL | 11.0.0 | https://api.nuget.org/v3-flatcontainer/npgsql.entityframeworkcore.postgresql/index.json | 2026-12-01 |
| Npgsql.OpenTelemetry | 11.0.0 | https://api.nuget.org/v3-flatcontainer/npgsql.opentelemetry/index.json; usage https://www.npgsql.org/doc/diagnostics/tracing.html | 2026-12-01 |
| Microsoft.AspNetCore.Authentication.JwtBearer | 11.0.0 | https://api.nuget.org/v3-flatcontainer/microsoft.aspnetcore.authentication.jwtbearer/index.json | 2026-12-01 |
| OpenTelemetry.Extensions.Hosting, .Instrumentation.AspNetCore, .Instrumentation.Http, .Exporter.Console, .Exporter.OpenTelemetryProtocol | 1.21.0 | https://api.nuget.org/v3-flatcontainer/ (each package, newest stable) | 2026-12-01 |
| NetArchTest.Rules | 1.3.2 | https://api.nuget.org/v3-flatcontainer/netarchtest.rules/index.json; API https://github.com/BenMorris/NetArchTest | 2026-12-01 |
| Microsoft.NET.Test.Sdk | 18.12.0 | nuget.org (newest stable) | 2026-12-01 |
| xunit | 2.9.3 | nuget.org (newest 2.x stable; `xunit.v3` is a different package and not used) | 2026-12-01 |
| xunit.runner.visualstudio | 3.1.5 | nuget.org (newest listed 3.x before 4.0.0; 3.x runs xUnit v2 test projects, 4.x was not read for compatibility) | 2026-12-01 |
| PostgreSQL | `postgres:17-alpine` | platform TDD | per platform (2026-11-23) |
| Keycloak | `quay.io/keycloak/keycloak:26.8.2` | platform TDD and `docker-compose.yml` | per platform (2026-11-23) |
| Jaeger | `jaegertracing/jaeger:2.23.0` | https://hub.docker.com/v2/repositories/jaegertracing/jaeger/tags (newest numbered tag) | 2026-12-01 |
| Docker Engine / Compose | 29.9.3 / 5.7.0 | author's earlier checks of the platform capstone | per platform |
| Python (scripts only) | 3.10 or newer, standard library | platform | per platform |

Notes:
- **Preview versus stable:** no pre-release package is used. The unusual numbers (EF Core 11, FastEndpoints 9) are what the registry reported on the date above.
- **Not pinned in a lock file** on purpose: lock files (`packages.lock.json`) cannot be created without running `dotnet restore`. After the first successful restore, run `dotnet restore --use-lock-file` yourself if you want one.
- **Risk:** a package version can disappear or change behaviour in a later release. If a version does not exist on your machine, take the newest stable of the same major and update `Directory.Packages.props` only.
