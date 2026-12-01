# Authentik track state (level 101)

Updated: 2026-12-01. Owner scope: `tutorials/authentik`, `source/authentik`.

| Lesson | Status | Runtime verification |
|---|---|---|
| 101.1.01 Authentik: zero to hero | written (not run) | UNVERIFIED |

## Boundaries of this block
- Nothing was executed: no Docker, no compose, no server, no `verify_labs.py` (not even `--static`), no `build_packs.py`, no Mermaid parse. Official docs and a few GitHub source files were read only.
- Front matter says `verified: not yet run`; the draft notice is under the H1. The two Mermaid diagrams were written by hand and are not parse-checked.
- `verify.json` starts the stack, probes `/-/health/ready/` and `/if/flow/initial-setup/`, and always runs `down -v --remove-orphans`. It cannot click through the admin interface, so groups, users, mappings, provider, discovery script and token steps need a manual run. `requires: ["docker"]`, `exclusive: "authentik"`.
- `packs/` and `dist/packs/` were not rebuilt; the README names `packs/authentik-101-all.zip` for after the next `build_packs.py` run.

## Risks to check on the first real run (in order of likelihood)
1. **Named volume `media` and a non-root worker.** We removed `user: root` and the Docker socket from the worker, and replaced the bind mounts `./data` and `./certs` with a named volume. Docs call the root user and socket optional (outposts), but file permissions on `/data` were not tested.
2. **Admin interface labels and wizard pages** (Create/New, Provider type names, "Subject mode", "Include claims in id_token", redirect URI list with Matching and Type, "Policy / Group / User Bindings") come from the docs, the first-steps guide and the Python model on `main`; 2026.8.7 may word them differently.
3. **Expression** `request.user.groups.all()`: the 2026.8 docs name the property `groups`; older versions used `ak_groups`. Check that `roles` and `realm_access.roles` appear in the access token of alice.
4. **Scope claim**: the three `return {}` mappings are needed: at the tag 2026.8.7 requested scopes are cut down to the scope names of mappings attached to the provider (`check_scope` in `authorize.py`, `check_scopes` in `token/base.py`), and the `scope` claim is the token's scope list (`to_access_token`). Read 2026-12-01, not run.
5. **Health endpoint status** (`200` per docs, source may answer 204) and the `(healthy)` status of server and worker (assumed from the image's built-in healthcheck).
6. **Discovery document fields** (`issuer`, `jwks_uri`, endpoint paths) and **JWKS `kty` spelling** (`RSA`) used by the check scripts; the bash `sed` extraction assumes the key appears once.
7. **PKCE enforcement**: read in the source at the tag 2026.8.7 (2026-12-01): no "require PKCE" switch; the lesson says the client must send `S256`. Further open items of this track were resolved the same day, see the capstone `_STATE.md` ("Open items resolved 2026-12-01").
8. **Issuer from request host**: assumed from `get_issuer(request)`. A backend inside Docker that fetches discovery via `host.docker.internal` would see another issuer; the lesson uses explicit issuer and JWKS settings instead. ASP.NET `Auth__MetadataAddress` with `127.0.0.1` returns an issuer with that host; the lesson assumes `Auth__Issuer` wins. Check with the .NET backend.
9. **CORS for the token endpoint** from redirect URI origins (source only).
10. **Capstone seed data**: team memberships of seeded Keycloak user ids do not map to Authentik users (the backend creates the user row on first use, platform R-03).
11. **Backup command** (`pg_dump -Fc -f /tmp/... ; docker compose cp`) was not run.
12. Image sizes and first-start time ("several hundred megabytes", "several minutes") are estimates; no number is measured.
13. Authentik version **2026.8.7** is the version of 2026-12-01; the official file may have moved on.

## Static and packaging
Not run by instruction. Before sharing: run `python scripts/verify_labs.py --static source/authentik/`, then the full verifier (manual steps need a human), then `python scripts/build_packs.py authentik-101`.

## Capstone follow-ups (not edited here)
- The backend capstone appendices say "Authentik puts groups in `groups`"; this lesson offers the Keycloak-shaped `realm_access.roles` mapping so no backend code changes. Consider linking the appendices to this lesson.
- Desktop capstones register `tasks-desktop` as a Keycloak client; here the desktop uses the shared client ID `tasks-clients` with a Regex redirect (`TASKS_OIDC_CLIENT=tasks-clients`).
