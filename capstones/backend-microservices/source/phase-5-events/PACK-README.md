# Backend microservices, phase 5: events, broker, outbox, inbox and notifications-service

RabbitMQ joins the stack. Services publish the events they wrote to their **outbox** table with publisher confirms; consumers keep an **inbox** table, acknowledge manually, retry with jitter and reject poison messages to a dead-letter queue. tasks-service keeps its copy of team facts fresh from events; the new `notifications-service` turns events into notifications (`GET /v1/notifications`). Status: **written (not run)**; nothing here has been built or started.

| Folder | Chapter | Outcome |
|--------|---------|---------|
| `05-events-and-notifications` | Broker, relay, consumer host, third service and database, `scripts/mq.py` | Assign a task, read the notification; broker-down, duplicate and poison-message drills |

## Prerequisites and extraction
- Docker with Linux containers; .NET SDK 11.0.100 or newer 11.0.x (only to build the exercise); Python 3.10+; host ports 8000, 8180, 5432 and 15672 free.
- Extract the zip (Windows: right-click, Extract All; macOS: double-click; Linux: `unzip backend-microservices-phase-5-events.zip`) and open `05-events-and-notifications/code`.

## Run
**Terminal (PowerShell; folder: `05-events-and-notifications/code`)**
```powershell
docker compose -p code101-ms down -v --remove-orphans
Copy-Item .env.example .env
docker compose -p code101-ms up -d --build --wait
python scripts/mq.py queues
python scripts/call.py --as alice PATCH /v1/tasks/7a500000-0000-4000-8000-000000000004 --body-file requests/update-task.json --if-match 1
python scripts/call.py --as bob GET "/v1/notifications?unread=true"
```
Expected: the four queues (two main, two dead-letter), then `Assigned to you: Run the conformance script` in bob's notifications within a second or two (not yet run). The broker UI is at `http://127.0.0.1:15672` (user and password from `.env`).

## Exercise
Copy `exercise/starter/src/NotificationsService/Messaging/NotificationHandlers.cs` over the file of the same name in `code` and do the TODOs. The solution must build.

## Safety and cleanup
```powershell
docker compose -p code101-ms down -v --remove-orphans
docker image rm code101/ms-gateway:1.0 code101/ms-teams-service:1.0 code101/ms-tasks-service:1.0 code101/ms-notifications-service:1.0
```
Fake passwords only. The broker's AMQP port is not published (only the management UI, on `127.0.0.1`).

## For maintainers
`verify.json` builds the images, runs the conformance script, checks the queues, the happy path, a duplicate delivery (exactly one notification), a poison message (in the dead-letter queue), the broker-down drill (the change succeeds, one unpublished outbox row, the notification arrives after the restart), builds the exercise solution and always cleans up. `exclusive: tasksteams`. Written without running anything: expect small typos in the first run, especially around the RabbitMQ.Client 7 calls (see `_STATE.md`).
