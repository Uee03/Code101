# Contract notes (backend-microservices)

Where this backend differs from the [platform contract](../platform/README.md), adds to it, or must make a choice the contract leaves open. The decisions where the contract is silent follow [backend-dotnet](../backend-dotnet/README.md), so the five backends behave the same on those points. Written by reading the code and the contract; none of it was run. Maintainers of the platform capstone: items 1 to 3 are the ones worth settling in contract v1.1.

## Deviations (behaviour a client could notice)
| # | Contract says | This backend does | Why | Proposal for the contract |
|---|---------------|-------------------|-----|---------------------------|
| 1 | `GET /v1/audit-log` returns every audit entry, filtered by `entityType`, `entityId`, `actorId`, date | With `entityType` the request is routed to the service that owns that kind of entity (`team`, `member` to teams-service; `project`, `task`, `comment` to tasks-service) and everything works. **Without** `entityType` the answer comes from teams-service only (team and member entries) | The audit rows live in the database of the service that wrote them. Merging them needs a fan-out in the gateway or an audit service fed by events, which would make the read eventually consistent and break the read-your-writes check of the conformance script (ADR-15) | Make `entityType` required, or define the unfiltered log as "best effort, eventually consistent" |
| 2 | `DELETE /v1/teams/{teamId}` answers `204`: the team and everything in it is gone | Answers `204` and sets the header `X-Saga-Id`. The team is invisible at once (`404`), but the deletion is a saga that can still be **compensated** after its deadline (default 120 s) when tasks-service does not answer: then the team and its projects reappear | A team's projects and tasks live in another database; one transaction is impossible (ADR-08, ADR-16) | `202 Accepted` with a `Location` pointing to a status resource, or document `204` as "accepted for deletion" |
| 3 | A dependency that is down is not described | `503` problem details with `Retry-After: 5` from the gateway (an unreachable service) and from tasks-service (teams-service unreachable, breaker open, bulkhead full) | The failure is now a normal event, not a bug | Add the `503` response with `Retry-After` to the OpenAPI file for every operation |

## Additions (new, never required of a client)
| Addition | Where | Notes |
|----------|-------|-------|
| `GET /v1/notifications` (with `unread`, paging) and `POST /v1/notifications/{notificationId}/read` | notifications-service, routed by the gateway | Needed because notifications are a service of this design; not part of the 27 operations |
| `GET /v1/admin/sagas`, `GET /v1/admin/sagas/{sagaId}` | teams-service; admin role and the scope `tasks:admin` | Makes the state of a team deletion visible |
| Response header `X-Saga-Id` on `DELETE /v1/teams/{teamId}` | teams-service | The id to look up |
| Response and request header `X-Correlation-Id` | every process | Echoed on every response, including errors; W3C `traceparent` is propagated too |
| `GET /internal/teams/{teamId}/members/{userId}` | teams-service | **Not routed by the gateway**: reachable only inside the Compose network. It is the one synchronous call between services |

## Eventual-consistency windows (what a client can observe)
The contract was written for one database. These windows exist here; none of them is touched by the 18 conformance checks (chapter 7 explains why).
| Window | How long (typical, not measured) | What a client sees |
|--------|----------------------------------|--------------------|
| A member is removed in teams-service; tasks-service still has the member in its local copy | the event lag (the relay polls every 500 ms; seconds under load) | The removed user may still be accepted as an assignee for that moment. Authorization of reads goes through the same copy |
| A team or member is created and tasks-service has not heard of it yet | until the event arrives | Nothing: tasks-service asks teams-service once (the read-through) and stores the answer |
| A team deletion is running (`holding`) | up to the saga deadline | The team is `404`; its projects, tasks and comments are `404`; a request that bypasses the team check on tasks-service's side (a lead creating a project while the saga runs) may still succeed and is removed by the purge |
| A deletion is compensated | after the deadline | The team and its projects reappear; the `ETag` of a held project has changed twice, so a client with the old `ETag` gets `412` and must reload |
| Notifications | seconds after the change | `GET /v1/notifications` lags behind the action that caused the notification |

## Decisions where the contract is silent (same as backend-dotnet)
- Body larger than 1 MB: `413` with the problem type `.../problems/payload-too-large`.
- A JSON body with an unknown field: `400`.
- Removing or demoting the last lead of a team: `409` with the code `last_lead`.
- Idempotency key reused with another body: `422` (the check of the conformance script); replay answers with `Idempotent-Replayed: true`.
- `If-None-Match` is answered with `304` on `GET /v1/tasks/{taskId}` (the OpenAPI file defines it there); the other `GET` by id also send `ETag`.
- `Location` of a created resource is built from `X-Forwarded-Host` and `X-Forwarded-Proto` set by the gateway, so it points at the gateway, not at the service.
- Rate limiting is done **once, by the gateway**: 100 requests per 60 seconds for an authenticated subject, 30 for anonymous. A client that bypasses the gateway on a developer machine is not limited by the services.

## Not changed
The OpenAPI file, the Keycloak realm and the conformance script are byte copies of the platform files (`contract/openapi.yaml`, `keycloak/realm-tasksteams.json`, `scripts/conformance.py`).
