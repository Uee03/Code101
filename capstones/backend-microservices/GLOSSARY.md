# Glossary (backend-microservices)

Plain words for the terms of this capstone. Terms of the platform contract (ETag, `If-Match`, problem details, cursor, idempotency key) are explained in the [platform TDD](../platform/TDD.md) and are not repeated here, except where this capstone gives them a twist.

## Boundaries and data
| Term | Meaning here |
|------|--------------|
| **Service** | A process that owns some data and one part of the contract and can be built, deployed and restarted on its own: `teams-service`, `tasks-service`, `notifications-service`. |
| **Gateway** | The only public entry point (YARP). It checks the token, limits the rate, sets security headers and CORS, and routes each request to the owning service. It knows no business rule. |
| **YARP** | "Yet Another Reverse Proxy", a Microsoft library that builds a reverse proxy inside an ASP.NET Core app from routes and clusters in configuration. |
| **Data ownership** | Exactly one service writes a table. Others may keep a copy, never write it, never query its database. |
| **Database per service** | Each service has its own database and its own login role that cannot connect to the others. Here: three databases on one PostgreSQL server (a laptop shortcut; production may use a server per service). |
| **Least privilege** | A login role may only do what its service needs: read and write rows, run its functions, no schema changes, no access to other databases. |
| **Replica (local copy)** | Facts owned by another service that this service stores for its own reads (`team_refs`, `member_refs`, `user_refs`), kept fresh by events. |
| **Read-through** | When the local copy cannot answer, ask the owner once, store the answer, and go on. The only synchronous call between services. |
| **`Kit`** | The shared class library with cross-cutting code only (problem details, correlation id, health, telemetry, data helpers, messaging). It holds no business rule; sharing it couples the services' release cycles, a trade-off named in ADR-14. |
| **Eventual consistency** | Different services agree after a short delay, not at the same instant. The delay is the *window* every reader must be designed for. |

## Messaging
| Term | Meaning here |
|------|--------------|
| **Event** | A fact that already happened, named in the past tense (`team.deleted`), published by the service that owns the fact. |
| **Broker** | The server that holds messages between services (RabbitMQ). |
| **Exchange, routing key** | The exchange receives published messages; the routing key (here the event type) decides which queues get a copy. A **topic exchange** matches keys by pattern. |
| **Queue, binding** | A queue holds messages for one consumer; a binding says which routing keys go into it. |
| **Publisher confirm** | The broker's acknowledgement that it took responsibility for a message. Without it a publish may be lost silently. |
| **Acknowledgement (ack/nack)** | The consumer tells the broker "handled" (ack) or "failed" (nack). An unacknowledged message is delivered again. |
| **Prefetch** | How many unacknowledged messages one consumer may hold at a time. |
| **Dead-letter queue (DLQ)** | Where a message goes when it is rejected without requeue (here after three failed attempts). Someone must look at it. |
| **Poison message** | A message that can never be processed (for example a body that is not JSON). Without a DLQ it blocks the queue. |
| **Transactional outbox** | The event is written to a table in the same transaction as the change; a relay publishes it later. It removes the lost-event gap between "saved" and "published". |
| **Relay** | The background worker that reads unpublished outbox rows and publishes them. `FOR UPDATE SKIP LOCKED` lets two instances share the work. |
| **At-least-once delivery** | A message arrives one or more times, never zero (when the outbox and confirms work). The price: duplicates. |
| **Inbox, idempotent consumer** | The consumer stores `(consumer, message id)` in the same transaction as its changes; a second delivery finds the row and does nothing. Together with at-least-once delivery this gives an effectively-once result. |
| **Tolerant reader** | A consumer that reads only the fields it needs and ignores the rest, so a producer may add fields without a lockstep release. |

## Workflows and resilience
| Term | Meaning here |
|------|--------------|
| **Saga** | A workflow across services made of local transactions, each followed by an event, with a compensation for the steps that can be undone. |
| **Orchestration, choreography** | Orchestration: one service (here teams-service) drives the saga. Choreography: every service reacts to the previous one's event with nobody in charge. |
| **Pivot** | The step of a saga that cannot be undone (here deleting the team). Everything that can fail comes before it; everything after it is only retried. |
| **Compensation** | The action that undoes a step (here: make the team visible again and release the hold). |
| **Semantic lock** | A flag (`deleting_since`, `held_at`) that hides data from readers while a saga runs. It replaces the isolation a transaction would give. |
| **Deadline** | How long a saga may wait for a step before it is compensated (`Saga__DeadlineSeconds`). |
| **Timeout** | An upper bound on one attempt and on the whole call. Every other protection needs a call that ends. |
| **Retry with jitter** | Repeat a failed safe call a few times with growing, randomised pauses, so clients do not retry in step. |
| **Circuit breaker** | After too many failures it opens and fails calls at once for a while; then it lets one call through to test the dependency. |
| **Bulkhead** | A limit on concurrent calls to one dependency so that one slow dependency cannot use every thread. |
| **Failure injection** | Breaking something on purpose (stop, pause or slow a container) to see how the system behaves. |

## Observability and tests
| Term | Meaning here |
|------|--------------|
| **Correlation id** | One id (`X-Correlation-Id`) carried through every request, message and log line caused by one client request. |
| **Trace, span** | A trace is the tree of spans that one request caused; a span is one timed step in one process. |
| **`traceparent`** | The W3C header (and message header here) that carries the trace id and the parent span id across a hop. |
| **OTLP** | The OpenTelemetry protocol services use to send traces and metrics to a collector. |
| **Collector** | A process that receives telemetry, batches it and forwards it to backends (here Jaeger and Prometheus), so services know one address only. |
| **Metric, cardinality** | A number over time (counter, gauge, histogram). Cardinality is the number of distinct label combinations; an id in a label makes it explode. |
| **Consumer-driven contract** | A small file written by the *consumer* that lists the fields and types it reads from a message; the producer's build checks its real payload against it. |
| **Runbook** | A short procedure for a known failure: what you see, where to look, what to do. |
| **Footprint** | What the stack uses on a machine (memory, CPU, processes). Here it is measured by the learner, never quoted from the course. |
