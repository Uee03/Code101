# Backend modular monolith, phase 4: Identity and authorization

Keycloak sign-in with JWT bearer tokens (issuer, audience and the `realm_access.roles` claim exactly as the other backends), authorization policies, team scoping with the single 404/403 rule, user provisioning, rate limits, security headers and CORS. `Auth:Mode` defaults to `Jwt`. Status: **written (not run)**. Predicted conformance (not run): `16 passed, 2 failed` (the 403 and audit checks need phase 5).

| Folder | Chapter | Outcome |
|--------|---------|---------|
| `04-identity-and-authorization` | Identity and authorization | tokens from Keycloak are accepted, wrong or missing tokens give problem documents, roles and teams are enforced |

## Prerequisites and extraction
- .NET SDK 11.0.100 or newer, Docker and Python 3.10+.
- Extract `backend-monolith-phase-4-identity.zip` and open `04-identity-and-authorization/code`.
- Host ports 5432, 8180 and 8000 must be free.

## Run
**Terminal (PowerShell; folder: `04-identity-and-authorization/code`)**
```powershell
Copy-Item .env.example .env
docker compose -p monolith up -d --wait db keycloak
dotnet run --project src/Host
```
In a second terminal: `python scripts/call.py --as alice GET /v1/me` (the script gets a token from Keycloak) and `python scripts/conformance.py`.

## Exercise
`exercise/starter/src/Host/Middleware/SecurityHeadersMiddleware.cs`: add the response headers the lesson lists. The solution must pass the header test.

## Safety and cleanup
Keycloak here is a local development server with the sample realm and fake passwords: never expose it. Remove everything with:
```powershell
docker compose -p monolith down -v --remove-orphans
```

## For maintainers
`verify.json` runs under the `tasksteams` lock with a temporary Compose project; cleanup is `docker compose -p {project} down -v --remove-orphans`. Not yet run.
