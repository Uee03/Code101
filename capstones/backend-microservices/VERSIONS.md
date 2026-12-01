# Versions (backend-microservices)

All pins are in `Directory.Packages.props` (packages), `global.json` (SDK), the `Dockerfile` and `docker-compose.yml` (images). Read on **2026-12-01** unless the last column says otherwise. They are aligned with [backend-dotnet](../backend-dotnet/TDD.md) and [backend-monolith](../backend-monolith/VERSIONS.md) (same .NET SDK and runtime, EF Core, Npgsql and JwtBearer versions, same Keycloak and PostgreSQL), so the three capstones differ in architecture, not in stack. Nothing was restored or pulled when this file was written.

## Runtime and SDK
| Thing | Pin | Source read | Checked on |
|-------|-----|-------------|------------|
| .NET SDK | 11.0.100 (`global.json`, `rollForward: latestFeature`) | https://dotnet.microsoft.com/download/dotnet/11.0 | 2026-12-01 |
| Target framework | `net11.0` | same | 2026-12-01 |
| Build image | `mcr.microsoft.com/dotnet/sdk:11.0.100-alpine3.24` | https://mcr.microsoft.com/v2/dotnet/sdk/tags/list | 2026-12-01 |
| Runtime image (non-root user `app`) | `mcr.microsoft.com/dotnet/aspnet:11.0.0-alpine3.24` | https://mcr.microsoft.com/v2/dotnet/aspnet/tags/list | 2026-12-01 |

## NuGet packages
| Package | Pin | Used by | Source read |
|---------|-----|---------|-------------|
| Yarp.ReverseProxy | 2.3.0 | gateway | https://www.nuget.org/packages/Yarp.ReverseProxy |
| Microsoft.AspNetCore.Authentication.JwtBearer | 11.0.0 | `Kit` | https://www.nuget.org/packages/Microsoft.AspNetCore.Authentication.JwtBearer |
| Microsoft.EntityFrameworkCore | 11.0.0 | `Kit` | https://www.nuget.org/packages/Microsoft.EntityFrameworkCore |
| Npgsql.EntityFrameworkCore.PostgreSQL | 11.0.0 | `Kit` | https://www.nuget.org/packages/Npgsql.EntityFrameworkCore.PostgreSQL |
| Npgsql.OpenTelemetry | 11.0.0 | `Kit` | https://www.nuget.org/packages/Npgsql.OpenTelemetry |
| RabbitMQ.Client | 7.3.0 | `Kit` (publisher, consumer host) | https://www.nuget.org/packages/RabbitMQ.Client |
| Microsoft.Extensions.Http.Resilience | 11.0.0 (11.0.1 also exists; 11.0.0 matches the runtime pin) | `Kit` (chapter 6) | https://www.nuget.org/packages/Microsoft.Extensions.Http.Resilience |
| OpenTelemetry.Extensions.Hosting | 1.21.0 | `Kit` | https://www.nuget.org/packages/OpenTelemetry.Extensions.Hosting |
| OpenTelemetry.Exporter.OpenTelemetryProtocol | 1.21.0 | `Kit` | https://www.nuget.org/packages/OpenTelemetry.Exporter.OpenTelemetryProtocol |
| OpenTelemetry.Instrumentation.AspNetCore | 1.21.0 | `Kit` | https://www.nuget.org/packages/OpenTelemetry.Instrumentation.AspNetCore |
| OpenTelemetry.Instrumentation.Http | 1.21.0 | `Kit` | https://www.nuget.org/packages/OpenTelemetry.Instrumentation.Http |
| OpenTelemetry.Instrumentation.Runtime | 1.21.0 | `Kit` | https://www.nuget.org/packages/OpenTelemetry.Instrumentation.Runtime |
| Microsoft.NET.Test.Sdk | 18.12.0 | `tests/ContractTests` | https://www.nuget.org/packages/Microsoft.NET.Test.Sdk |
| xunit | 2.9.3 | `tests/ContractTests` | https://www.nuget.org/packages/xunit |
| xunit.runner.visualstudio | 3.1.5 | `tests/ContractTests` | https://www.nuget.org/packages/xunit.runner.visualstudio |

Why a **plain `RabbitMQ.Client`** and no MassTransit, Wolverine or NServiceBus: ADR-05 (every mechanism visible and teachable; MassTransit v9 is commercially licensed). The central package management file lists every package from chapter 1, the `Kit` project references them as it grows.

## Containers
| Image | Pin | Used for | Source read |
|-------|-----|----------|-------------|
| `postgres` | `17-alpine` | the three databases | https://hub.docker.com/_/postgres |
| `quay.io/keycloak/keycloak` | `26.8.2` | identity, the platform realm unchanged | https://quay.io/repository/keycloak/keycloak?tab=tags |
| `rabbitmq` | `4.4.1-management-alpine` | the broker and its management UI | https://hub.docker.com/_/rabbitmq |
| `otel/opentelemetry-collector-contrib` | `0.166.0` | collector with the Prometheus exporter | https://hub.docker.com/r/otel/opentelemetry-collector-contrib |
| `cr.jaegertracing.io/jaegertracing/jaeger` | `2.23.0` | trace storage (in memory) and UI | https://www.jaegertracing.io/download/ |
| `prom/prometheus` | `v3.16.0` | metrics storage and UI | https://hub.docker.com/r/prom/prometheus |

## Facts taken from official documentation
| Fact | Source |
|------|--------|
| `AddStandardResilienceHandler` order: total timeout, retry, rate limiter, circuit breaker, attempt timeout; option names `Retry.MaxRetryAttempts`, `Delay`, `UseJitter`, `BackoffType`, `AttemptTimeout.Timeout`, `TotalRequestTimeout.Timeout`, `CircuitBreaker.FailureRatio`, `MinimumThroughput`, `SamplingDuration`, `BreakDuration`, `RateLimiter.DefaultRateLimiterOptions.PermitLimit` and `QueueLimit` | https://learn.microsoft.com/dotnet/core/resilience/http-resilience |
| Polly publishes its events as the meter `Polly`, counter `resilience.polly.strategy.events` | https://www.pollydocs.org/advanced/telemetry.html |
| YARP routes and clusters from the `ReverseProxy` configuration section; `AuthorizationPolicy` per route; `Order`; `QueryParameters` matching | https://learn.microsoft.com/aspnet/core/fundamentals/servers/yarp/config-files |
| RabbitMQ.Client 7: asynchronous API, `CreateChannelAsync` with `CreateChannelOptions` for publisher confirmations, `BasicPublishAsync`, `AsyncEventingBasicConsumer` | https://www.rabbitmq.com/client-libraries/dotnet-api-guide |
| RabbitMQ publisher confirms and consumer acknowledgements; dead letter exchanges | https://www.rabbitmq.com/docs/confirms, https://www.rabbitmq.com/docs/dlx |
| Collector configuration: `otlp` receiver, `batch` processor, `otlp` exporter with `tls.insecure`, `prometheus` exporter with `resource_to_telemetry_conversion`; contrib default config path `/etc/otelcol-contrib/config.yaml` | https://opentelemetry.io/docs/collector/configuration/ |
| Jaeger 2 accepts OTLP and serves the UI on 16686 | https://www.jaegertracing.io/docs/ |
| Keycloak sizing: about 1250 MB of RAM per pod, 70 percent of the container memory limit used for the heap (quoted in the measurement plan, nowhere else is a figure given) | https://www.keycloak.org/high-availability/single-cluster/concepts-memory-and-cpu-sizing |
| RabbitMQ memory alarm at about 60 percent of the detected RAM (a throttle point, not a footprint) | https://www.rabbitmq.com/docs/memory |

## Conventions
- Compose project name `code101-ms`, network `tasksteams-net`, images `code101/ms-<service>:1.0`.
- A pin is raised only in one place; this file records the reason in the row.
- The first run of the stack is the real test of every pin. Record each correction in [_STATE.md](_STATE.md).
