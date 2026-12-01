# Platform identity with Authentik, phase 3: Backend switch

Per-backend settings (Python and Rust, Go, ASP.NET), a token inspector, and `conformance_authentik.py`, which runs the platform's own conformance checks with Authentik tokens. The pack holds the whole project so far (stack, blueprint, scripts); `scripts/conformance.py` is an unchanged copy of the platform script. Status: **written (not run)**.

| Folder | Chapter | Outcome |
|--------|---------|---------|
| `03-backend-switch` | Backend switch and conformance | `inspect_token.py --user alice` prints `all parity checks passed`; `conformance_authentik.py` prints `18 passed, 0 failed` with a backend on 8000 |

## Prerequisites and extraction
- Docker running; Python 3.10+; ports 9000 (Authentik), 8000 (your backend), 5432 (the platform's Postgres) for the full run. Without a backend you can run `--identity-only`.
- Extract the zip as in phase 1; open `03-backend-switch/code`.

## Run
**Terminal (PowerShell; folder: `03-backend-switch/code`)**
```powershell
python scripts/make_env.py
docker compose -p platform-authentik up -d --wait
python scripts/inspect_token.py --user alice
python scripts/conformance_authentik.py --identity-only
```
Then copy the lines of **one** file in `backends/` into your backend's own settings, restart the backend and run `python scripts/conformance_authentik.py`.

## Exercise
`exercise/starter/claims_parity.py` compares a Keycloak token and an Authentik token (plain Python, no Docker): finish `missing_claims` and `audience_list`.

## Safety and cleanup
The smoke grant gives tokens to anybody who has the two generated app passwords of your `.env`; the stack listens on loopback only. Never copy the `backends/*.env.example` lines into this lab's `.env`.
```powershell
docker compose -p platform-authentik down -v --remove-orphans
```

## For maintainers
`verify.json` runs the identity checks (exact expected output of `--identity-only`), the token inspector for bob and the exercise solution. The full 18 checks need a backend and are run by hand (see `_STATE.md`). Files shown in earlier chapters and `conformance.py` are in `skip_lesson_check`.
