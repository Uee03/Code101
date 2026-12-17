# Hardening checklist: my own Keycloak instance

Exercise rung 2. Copy this file, then fill the last two columns for a small team that wants to run Keycloak for real.
Status is one of: done, planned, not needed. Write one concrete sentence in the last column. "Be careful" is not concrete.

| Item | Status | What exactly I do or why not |
|---|---|---|
| Replace the temporary bootstrap admin with a named admin | TODO | TODO |
| HTTPS and a fixed public hostname | TODO | TODO |
| Secrets (PG_PASS, KEYCLOAK_ADMIN_PASSWORD) stay out of Git | TODO | TODO |
| Backup of the PostgreSQL data and a restore test | TODO | TODO |
| Second factor (MFA) for administrators | TODO | TODO |
| Brute-force protection and rate limiting | TODO | TODO |
| Upgrade policy (pinned tag, upgrade notes, backup first) | TODO | TODO |
| Clients: exact redirect URIs, Full scope allowed off, access token lifetime | TODO | TODO |
