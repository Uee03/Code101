# Hardening checklist: my own Keycloak instance

Exercise rung 2: one possible answer for a small team of ten with one server. Yours may differ.

| Item | Status | What exactly I do or why not |
|---|---|---|
| Replace the temporary bootstrap admin with a named admin | planned | Create one named admin per person in the master realm with the admin role, enable a second factor for them, then delete the temporary kcadmin user. |
| HTTPS and a fixed public hostname | planned | A reverse proxy with a real certificate on port 443, KC_HOSTNAME set to the https address, KC_HTTP_ENABLED only reachable from the proxy. |
| Secrets (PG_PASS, KEYCLOAK_ADMIN_PASSWORD) stay out of Git | done | Only .env.example is committed; the real .env lives on the server and in the team password manager. |
| Backup of the PostgreSQL data and a restore test | planned | A nightly pg_dump copied to another machine, and a restore into a throwaway project every month. |
| Second factor (MFA) for administrators | planned | Make Configure OTP a default required action for the master realm and require it for every administrator. |
| Brute-force protection and rate limiting | planned | Brute force detection on with 5 failures and a temporary lockout, plus a request limit on the reverse proxy. |
| Upgrade policy (pinned tag, upgrade notes, backup first) | done | The tag stays pinned; before every upgrade we read the upgrading notes of each version in between and take a database backup. |
| Clients: exact redirect URIs, Full scope allowed off, access token lifetime | done | No wildcard redirect URIs except the loopback entry of the desktop app, Full scope allowed off with role scope mappings, access tokens last 5 minutes. |
