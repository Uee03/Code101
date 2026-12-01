# Backend modular monolith, phase 1: Skeleton

The solution at the end of chapter 1: ten projects (SharedKernel, BuildingBlocks, one contracts project and one module project per module, Host, architecture tests), seven architecture tests that enforce the module rules, `/health` and problem documents for every failure. No database and no sign-in yet. Status: **written (not run)**.

| Folder | Chapter | Outcome |
|--------|---------|---------|
| `01-skeleton-and-modules` | Skeleton and module layout with architecture tests | the build passes, seven architecture tests pass, the Host answers `/health` on `127.0.0.1:8000` |

## Prerequisites and extraction
- .NET SDK 11.0.100 or newer 11.0.x (`dotnet --version`). Docker is not needed in this phase.
- Extract `backend-monolith-phase-1-skeleton.zip` (Windows: right-click, Extract All; macOS: double-click; Linux: `unzip backend-monolith-phase-1-skeleton.zip`) and open `01-skeleton-and-modules/code`.
- Host port 8000 must be free.

## Run
**Terminal (PowerShell; folder: `01-skeleton-and-modules/code`)**
```powershell
dotnet build --nologo
dotnet test --nologo
dotnet run --project src/Host
```
In a second terminal: `curl.exe -s http://127.0.0.1:8000/health` (macOS and Linux: `curl`). Expected: `{"status":"ok","version":"1.0.0"}`. Stop the API with Ctrl+C.

## Exercise
`exercise/starter/tests/ArchitectureTests/EndpointRulesTests.cs`: add the rule tests the lesson describes. The solution must pass.

## Safety and cleanup
Nothing is created outside the folder. Delete the `bin` and `obj` folders to remove build output.

## For maintainers
`verify.json` builds, runs the architecture tests, starts the Host on port 8000 under the `tasksteams` lock, calls it with `curl` and runs the exercise solution. Not yet run.
