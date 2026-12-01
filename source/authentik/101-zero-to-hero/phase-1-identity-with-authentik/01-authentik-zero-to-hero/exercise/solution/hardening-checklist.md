# Hardening checklist: my own Authentik instance

Exercise rung 2: one possible answer for a small team of ten with one server. Yours may differ.

| Item | Status | What exactly I do or why not |
|---|---|---|
| Replace the akadmin account with named admin accounts | planned | Create one named admin per person in a group with superuser rights, then deactivate akadmin. |
| HTTPS in front of authentik | planned | A reverse proxy with a real certificate on port 443; authentik is published only to the proxy. |
| Secrets (PG_PASS, AUTHENTIK_SECRET_KEY) stay out of Git | done | Only .env.example is committed; the real .env lives on the server and in the team password manager. |
| Backup of the PostgreSQL data and a restore test | planned | A nightly pg_dump copied to another machine, and a restore into a throwaway project every month. |
| Second factor (MFA) for administrators | planned | Add an authenticator validation stage that forces every administrator to set up WebAuthn. |
| Brute-force and rate limiting | planned | A reputation policy with a CAPTCHA stage on the login flow, plus a request limit on the proxy. |
| Upgrade policy (pinned tag, release notes, backup first) | done | The tag stays pinned in .env; we upgrade one release at a time after reading the notes and taking a backup. |
| Access token lifetime | done | minutes=5 on the provider, because backends cannot revoke a token before it expires. |
