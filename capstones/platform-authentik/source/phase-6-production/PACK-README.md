# Platform identity with Authentik, phase 6: Production

The production checklist as files: a settings template and a checker, an example reverse proxy, a Keycloak-to-blueprint converter with a sample realm file, and the claim-parity exercise. The pack holds the whole project at the end of the capstone. Status: **written (not run)**.

| Folder | Chapter | Outcome |
|--------|---------|---------|
| `06-hardening-and-migration` | Hardening and migration from Keycloak | `prod_check.py` prints `3 passed, 4 failed` on the template; the converter prints a blueprint for the sample users |

## Prerequisites and extraction
- Python 3.10+. Docker only for the optional backup commands. The proxy files need a real host name and are **examples**, not part of the lab.
- Extract the zip as in phase 1; open `06-hardening-and-migration/code`.

## Run
**Terminal (PowerShell; folder: `06-hardening-and-migration/code`)**
```powershell
python scripts/prod_check.py
python scripts/keycloak_to_blueprint.py production/sample-realm.json
```
Use `python3` on macOS and Linux. The first command exits with code 1 on purpose (the template contains placeholders and lab leftovers).

## Exercise
`exercise/starter/parity_checklist.py` compares Keycloak users with Authentik claims after a migration (plain Python, no Docker).

## Safety and cleanup
Copy `production/production.env.example` to `production/production.env` before you edit it, and never commit that copy. A production instance has no smoke grant and no demo users.
```powershell
docker compose -p platform-authentik down -v --remove-orphans
```

## For maintainers
`verify.json` repeats the identity checks, runs the converter on the sample realm file (`expect_contains`) and the exercise solution (exact output). `prod_check.py` is not run by the verifier because its exit code is 1 by design. Files of chapters 01 to 05 are in `skip_lesson_check`.
