# Platform identity with Authentik, phase 4: Web switch

The configuration deltas for the Angular and React capstones (issuer, client id, `offline_access`, and one Angular flag) and a checker that reads your client folder. The pack holds the whole project so far. Status: **written (not run)**.

| Folder | Chapter | Outcome |
|--------|---------|---------|
| `04-web-clients-switch` | Web clients switch: Angular and React | `check_web_config.py angular <folder>` prints `7 passed, 0 failed`; `react <folder>` prints `3 passed, 0 failed`; a real sign-in and sign-out |

## Prerequisites and extraction
- The stack of chapter 02, a backend with the settings of chapter 03, and your own **copy** of the web-angular or web-react capstone (phase 2 or later). Ports 9000, 8000 and 4200 or 5173.
- Extract the zip as in phase 1; open `04-web-clients-switch/code`.

## Run
**Terminal (PowerShell; folder: `04-web-clients-switch/code`)**
```powershell
python scripts/check_web_config.py angular ..\..\..\..\web-angular-copy
python scripts/check_web_config.py react ..\..\..\..\web-react-copy
```
(Replace the paths with your client folders; use `/` and `python3` on macOS and Linux.) The files `clients/angular/environment.ts` and `clients/react/.env.example` are the finished settings to copy.

## Exercise
`exercise/starter/discovery_rules.py` shows why Angular's strict discovery check fails with Authentik (plain Python, no Docker).

## Safety and cleanup
Open the apps only as `http://localhost:4200` or `http://localhost:5173`. Tokens stay in memory in both capstones; do not change that.
```powershell
docker compose -p platform-authentik down -v --remove-orphans
```

## For maintainers
`verify.json` repeats the identity checks and runs the exercise solution; the checker needs a client project, so it is not run by the verifier. Files of chapters 01 to 03 are in `skip_lesson_check`.
