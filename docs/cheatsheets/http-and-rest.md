# HTTP and REST cheat sheet

> **Written for:** the Tasks and Teams platform contract (OpenAPI 3.1.1, RFC 9457 problem details, RFC 7396 merge patch). Official docs: [MDN HTTP](https://developer.mozilla.org/en-US/docs/Web/HTTP), [RFC 9110 HTTP semantics](https://www.rfc-editor.org/rfc/rfc9110.html), [RFC 9457](https://www.rfc-editor.org/rfc/rfc9457.html), [OpenAPI 3.1.1](https://spec.openapis.org/oas/v3.1.1.html).

## Methods

| Method | Meaning | Platform example | Safe to repeat? |
|--------|---------|------------------|-----------------|
| `GET` | Read | `GET /v1/tasks/{taskId}` | yes |
| `POST` | Create, or run an action | `POST /v1/projects/{projectId}/tasks` | no (two posts make two tasks) |
| `PUT` | Replace, or create at a known address | `PUT /v1/teams/{teamId}/members/{userId}` | yes |
| `PATCH` | Change some fields (JSON Merge Patch: absent stays, `null` clears) | `PATCH /v1/tasks/{taskId}` | usually |
| `DELETE` | Remove | `DELETE /v1/tasks/{taskId}` | yes (second call is 404) |

## Status codes you will meet

| Code | Name | Meaning in the platform |
|------|------|-------------------------|
| 200 / 201 / 204 | OK / Created / No Content | Success / new thing (see `Location`) / deleted, no body |
| 304 | Not Modified | Your copy is current (`If-None-Match`) |
| 400 | Bad Request | Broken request: bad JSON, bad cursor |
| 401 | Unauthorized | No or invalid token ("not signed in") |
| 403 | Forbidden | Signed in but not allowed |
| 404 | Not Found | Unknown, or not visible to you |
| 409 | Conflict | Clashes with current state (duplicate name, key in progress) |
| 412 / 428 | Precondition Failed / Required | Stale `If-Match` / `If-Match` missing |
| 422 | Unprocessable Content | JSON is valid, a field is wrong |
| 429 | Too Many Requests | Wait `Retry-After` seconds |
| 503 | Service Unavailable | A dependency (database) is down |

## Headers

| Header | Direction | Use |
|--------|-----------|-----|
| `Content-Type` | both | Body format: `application/json`; errors `application/problem+json` |
| `Accept` | request | Formats you can read |
| `Authorization` | request | `Bearer <access token>` (exactly one space) |
| `ETag` / `If-Match` | response / request | Version label (`"3"`) / "change only if still this version" |
| `If-None-Match` | request | Conditional read, answer 304 |
| `Location` | response | Address of the thing just created |
| `Idempotency-Key` | request | 8 to 128 chars (a UUID) on a create; a replay returns the first answer plus `Idempotent-Replayed: true` |
| `Retry-After`, `RateLimit-*` | response | Back-off seconds, limit counters |

## Problem details (RFC 9457)

```json
{
  "type": "https://code101.example/problems/precondition-failed",
  "title": "Precondition Failed",
  "status": 412,
  "detail": "The If-Match version is stale.",
  "instance": "/v1/tasks/7a50..."
}
```

Members: `type` (URI), `title`, `status`, `detail`, `instance`. The platform adds `traceId`, an optional `code`, and `errors[]` (`pointer` as JSON Pointer, `detail`) for 422. Read the status first, then `Content-Type`, then the body.

## Safe update with ETag

```text
GET   /v1/tasks/{id}                  -> 200, ETag: "3"
PATCH /v1/tasks/{id}  If-Match: "3"   -> 200, ETag: "4"
PATCH again with "3"                  -> 412 (someone changed it)
PATCH with no If-Match                -> 428
```

## Pagination (cursor, keyset)

`GET /v1/tasks?limit=25&cursor=<opaque>` returns `{ "items": [...], "page": { "limit": 25, "nextCursor": "..." | null } }`. `limit` is 1 to 100 (default 25). Never build or parse the cursor; stop when `nextCursor` is `null`.

## Try it

```powershell
curl.exe -i http://127.0.0.1:8000/health
curl.exe -i -H "Authorization: Bearer practice" -H "Content-Type: application/json" --data "@new-task.json" http://127.0.0.1:8000/v1/projects/<id>/tasks
```

## Common mistakes

> - **`curl` in Windows PowerShell** is an alias for `Invoke-WebRequest`: type `curl.exe`.
> - **Inline JSON loses its quotes** in Windows PowerShell 5.1 (400 Bad Request): send the body from a file with `--data "@file.json"`.
> - **401 despite a header**: write `Authorization: Bearer <token>` exactly, with one space.
> - **JSON errors** such as `Expecting property name enclosed in double quotes`: use double quotes and no trailing comma.
> - **Treating a 4xx as a crash**: the problem body tells you what to fix.

**Learn it:** [HTTP and REST primer](../../capstones/platform/tutorials/phase-0-primers/02-http-and-rest.md), [Reading an OpenAPI file](../../capstones/platform/tutorials/phase-0-primers/03-reading-an-openapi-file.md), [OpenAPI contract](../../capstones/platform/tutorials/phase-1-contract/01-openapi-contract.md), [Go: JSON, DTOs and problems](../../tutorials/go/201-hero-to-super-hero/phase-2-http-and-json/06-json-dtos-and-problems.md), [C#: DTOs, validation, ProblemDetails](../../tutorials/csharp/201-hero-to-super-hero/phase-2-web-apis/06-dtos-validation-result-problemdetails.md), [Angular: interceptors and problem+json](../../tutorials/angular/201-hero-to-super-hero/phase-2-http-and-auth/04-http-interceptors-and-problem-json.md).
