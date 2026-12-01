# Backend modular monolith, phase 5: Events, outbox and Notifications

The outbox dispatcher (background service with `FOR UPDATE SKIP LOCKED`, backoff and dead letter), inbox tables for idempotent handlers, the Notifications module (notifications, audit trail, pluggable sender) and `GET /v1/audit-log` with read-your-writes. Status: **written (not run)**. Predicted conformance (not run): `18 passed, 0 failed`.

| Folder | Chapter | Outcome |
|--------|---------|---------|
| `05-events-and-notifications` | Events, outbox and the Notifications module | assigning or completing a task creates a notification; every change is in the audit log; a repeated delivery changes nothing |

## Prerequisites and extraction
- .NET SDK 11.0.100 or newer, Docker and Python 3.10+.
- Extract `backend-monolith-phase-5-events.zip` and open `05-events-and-notifications/code`.
- Host ports 5432, 8180 and 8000 must be free.

## Run
**Terminal (PowerShell; folder: `05-events-and-notifications/code`)**
```powershell
Copy-Item .env.example .env
docker compose -p monolith up -d --wait db keycloak
dotnet run --project src/Host
```
In a second terminal: `python scripts/conformance.py`. Expected last line (predicted): `18 passed, 0 failed`.

## Exercise
`exercise/starter/src/Notifications/Sending/WebhookNotificationSender.cs`: implement a sender that posts to a webhook URL, and register it in `NotificationsModule.cs` (the solution shows how). The solution must build.

## Safety and cleanup
The webhook sender in the exercise must only call URLs you control. Remove everything with:
```powershell
docker compose -p monolith down -v --remove-orphans
```

## For maintainers
`verify.json` runs under the `tasksteams` lock and runs the conformance script. Cleanup: `docker compose -p {project} down -v --remove-orphans`. Not yet run.
