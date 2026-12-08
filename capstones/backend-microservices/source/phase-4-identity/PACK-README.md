# Backend microservices, phase 4: identity at the edge and between services

The stand-in identity is replaced by real tokens. Keycloak (realm `tasksteams`, byte copy of the platform realm) joins the stack; the gateway validates the JWT, limits the rate, sets security headers and CORS, and turns an unreachable service into a `503` with `Retry-After`; every service validates the token **again** and the caller's token travels on the one internal call. The platform conformance script is expected to pass `18 passed, 0 failed` from here on.

| Folder | Chapter | Outcome |
|--------|---------|---------|
| `04-identity` | Keycloak in Compose, JWT at the gateway and in each service, rate limit, headers, CORS | Real tokens; `401`, `403`, `404` behave; the conformance script passes |

## Prerequisites and extraction
- Docker with Linux containers; .NET SDK 11.0.100 or newer 11.0.x (only to build the exercise); Python 3.10+; host ports 8000, 8180 and 5432 free.
- Extract `packs/backend-microservices.zip` once (Windows: right-click, Extract All; macOS: double-click; Linux: `unzip backend-microservices.zip`). This pack is the folder `backend-microservices/phase-4-identity/` inside it (or the same folder in the repository). Open `04-identity/code`.

## Run
**Terminal (PowerShell; folder: `04-identity/code`)**
```powershell
Copy-Item .env.example .env
docker compose -p code101-ms up -d --build --wait
python scripts/call.py --as alice GET /v1/me
python scripts/conformance.py
```
Expected: `HTTP 200 OK` with alice's profile, then `18 passed, 0 failed` (not yet run). Keycloak needs about a minute on its first start.

## Exercise
Copy `exercise/starter/src/Gateway/Edge/SecurityHeadersMiddleware.cs` over `code/src/Gateway/Edge/SecurityHeadersMiddleware.cs` and do the TODOs. The solution must build.

## Safety and cleanup
```powershell
docker compose -p code101-ms down -v --remove-orphans
docker image rm code101/ms-gateway:1.0 code101/ms-teams-service:1.0 code101/ms-tasks-service:1.0
```
The test users and their passwords (`alice-local-fake` and so on) exist only in the imported realm for this local practice. The password grant used by `scripts/call.py` is for these fake users; never use it in an application. Keycloak runs in `start-dev` mode, which is not for production.

