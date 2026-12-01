# Contract notes (backend-monolith)

For the platform maintainers and for anyone comparing the five backends. The contract file `openapi.yaml` is **unchanged** (byte-identical copy of the platform's). The items below are where this backend's behaviour or implementation differs from the single-project [backend-dotnet](../backend-dotnet/README.md), or where it repeats a gap that the platform's section 12.1 already lists. Nothing here was run: statements about behaviour are derived by reading the code against `scripts/conformance.py`.

## Behaviour that clients can notice
| Topic | This backend | Why | Suggested contract note |
|-------|--------------|-----|-------------------------|
| Audit trail timing | `GET /v1/audit-log` delivers pending outbox messages first, so it includes the caller's own recent writes. Writes by other users that are still in flight may appear a moment later | The audit trail is written by the Notifications module from events (eventual consistency) | The platform may state that the audit log is eventually consistent; a microservice backend cannot offer the drain |
| Seed audit rows | The seed writes no audit rows (the platform seed writes 21) | Seed data is inserted by migrations, not through the endpoints that publish events | Clients must not expect any audit rows on a fresh database |
| Audit of cascaded deletes | Deleting a project or team audits the project, not the tasks and comments removed by the database cascade (the platform trigger audits every row) | A trigger across tables is replaced by explicit events | Audit completeness for cascades is not part of the conformance checks |
| Delete team | `204` immediately; the team's projects disappear a moment later (event `TeamDeleted`). Meanwhile they are unreachable (the team is gone, so access gives 404) | No foreign key across modules | None for clients |
| Error `detail` texts | Same wording as backend-dotnet, except messages that came from stored functions are now written by the module | Stored functions were replaced by module code | None |

## Gaps repeated from the platform backlog (section 12.1), with this backend's decision
| Gap | Decision here |
|-----|---------------|
| No 413 problem type | Body over 1 MiB gives 413 `application/problem+json`, type ends `payload-too-large` |
| 405 and 415 | `application/problem+json` with the `bad-request` type slug (as backend-dotnet) |
| 503 on `/v1` routes | A database outage is a 500 problem here (`/health` answers 503); a `Retry-After` 503 mapping for `/v1` is **not** implemented (recorded risk) |
| Unknown JSON fields | 400 with `errors[].pointer` |
| `If-None-Match` | Tasks only, as in `openapi.yaml` |
| Last lead demoted or removed | 409 with code `last_lead` |
| `RateLimit-*` on `/health` | `/health*` is exempt from the limiter and has no `RateLimit-*` headers (the check `me` is the only one that needs them) |
| `tasks_app` password variable | `TASKS_APP_PASSWORD` in this capstone's `.env.example` (same workaround as backend-dotnet) |
| Header name case | The server writes `ETag`, `RateLimit-Limit` and so on as in the contract; clients must still compare case-insensitively |
| Replayed idempotent responses | Replays return the stored JSON (a `jsonb` document), so key order may differ from the first answer |

## Implementation differences worth knowing
| Platform or backend-dotnet | This backend |
|----------------------------|--------------|
| One schema (`public`), `db/schema.sql` identical in every backend | Four schemas created by per-module SQL migrations; the platform schema is the reference, not a copy |
| `create_team`, `complete_task`, `reassign_task` stored functions | C# in the owning module, EF Core concurrency token, contract calls |
| `tasks_app` cannot edit the audit log | Same, enforced by the grants of `notifications.audit_log` (`SELECT` and `INSERT` only) |
| One container, one connection string | Two connection strings (runtime and migration); the API container holds only the runtime one |
| `GET /v1/me` in the single endpoint set | Composed in the Host from `IIdentityApi` and `ITeamsApi` |

If you run the conformance script against this backend and a check disagrees with the "predicted" results in the README, trust the real output and update this file.
