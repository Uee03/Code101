---
title: "Guide 07: Troubleshooting Keycloak by symptom"
verified: not yet run
updated: 2026-12-11
---

# Guide 07: Troubleshooting by symptom

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

Back to the [guide](../GUIDE.md). Previous: [06 Operate and harden](06-operate-and-harden.md). Version: **Keycloak 26.8.2**. How to read the **Typical message** column: text marked **(docs)** appears in the Keycloak 26.8 documentation, or is a standard name (OAuth 2.0 error codes are from RFC 6749 section 5.2 and OpenID Connect Core); text marked **typical** is the wording these tools usually print and was **not captured** on a run of this guide, so your exact text may differ. The **Cause** column lists causes that the docs, this repo's capstone realm or the library sources support; where Keycloak documents no cause, the row says so.

## First, look in these places

| Where | How |
|---|---|
| The server log | `docker compose logs --tail 100 keycloak` (add `-f` to follow). Start-up lines, migration progress and errors. With `KC_LOG_CONSOLE_OUTPUT=json` each line is a JSON object. |
| Realm events | Admin Console > **Events**: every failed login has an **error event** (for example `invalid_redirect_uri`, `invalid_user_credentials`). Error events are always logged; successful events only if you turned **Save events** on ([06](06-operate-and-harden.md), section 5). |
| Admin events | Events > **Admin events**: who changed what (needs the setting on). |
| What the server thinks its address is | Start once with `--hostname-debug=true` and open `http://<host>:<port>/realms/<realm>/hostname-debug` (docs). Switch it off afterwards. |
| The discovery document | `/realms/<realm>/.well-known/openid-configuration`: copy `issuer`, `jwks_uri` and the endpoints from it, not from memory. |
| The token Keycloak would issue | Clients > your client > **Client scopes > Evaluate**: pick a user and optional scopes and read the generated access token, ID token or userinfo (docs: *Evaluating client scopes*). |
| The token your app really got | Decode the payload (below). |
| Health | `/health/ready` on the **management port 9000** (not 8080): `curl --head -fsS http://localhost:9000/health/ready` (docs), if 9000 is reachable from where you run it. |

Decode the payload of a token you got for testing (the payload is base64url text, not encryption; **do not paste tokens into websites or chats**):

```powershell
$token = Read-Host "Paste the access token"
$part = $token.Split(".")[1].Replace("-", "+").Replace("_", "/")
while ($part.Length % 4) { $part += "=" }
[Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($part)) | ConvertFrom-Json | ConvertTo-Json -Depth 5
```

```bash
read -r -p "Paste the access token: " TOKEN
printf '%s' "$TOKEN" | python3 -c "import sys,json,base64; p=sys.stdin.read().split('.')[1]; print(json.dumps(json.loads(base64.urlsafe_b64decode(p+'='*(-len(p)%4))), indent=2))"
```

Read `iss`, `aud`, `azp`, `exp`, `scope`, `realm_access` and `resource_access` and compare them with what your API expects. (With the **lightweight access token** option a client's token carries fewer claims on purpose; the docs describe the introspection endpoint for the rest.)

## Sign-in and redirects

| Symptom | Typical message | Cause | Check and fix |
|---|---|---|---|
| The login page shows an error right after the app sends the user there | **typical:** `Invalid parameter: redirect_uri`; the realm event is `invalid_redirect_uri` (docs name this error) | The `redirect_uri` is not in the client's **Valid redirect URIs**. Matching is an **exact, case-sensitive string compare**; a wildcard is allowed **only at the end** (`http://host/path/*`); a URI with a userinfo part or `/../` is never wildcard-matched; a custom scheme must be written into the pattern (a bare `*` does not cover non-http(s) schemes) (docs). | Compare the `redirect_uri=` in the browser's address bar with the client's list, character by character (scheme, host, **port**, path, trailing slash). `localhost` and `127.0.0.1` differ. Desktop and mobile: list the custom scheme or loopback address exactly ([04a](04a-clients-spa-mobile-desktop.md)). Look at the `invalid_redirect_uri` event. |
| Login works in the browser but the app's token request fails with `invalid_grant` | `{"error":"invalid_grant", ...}` (see the next section) | The token request sent a different `redirect_uri` than the authorization request. | Send the identical value in both. |
| The browser blocks a call from the SPA to Keycloak (token, userinfo, discovery) | **typical:** `Access to fetch at '.../protocol/openid-connect/token' from origin '...' has been blocked by CORS policy` | The app's **origin** (scheme + host + port, no path, no trailing slash) is not in the client's **Web Origins** (docs: that field "handles CORS"). Keycloak only allows listed origins. A proxy or WAF that strips or adds `Access-Control-*` or `Origin` headers does the same. | Client > Settings > **Web origins**: add `http://localhost:4200` (the repo realm lists both SPA origins). Test with the proxy bypassed. The `web-origins` scope puts the list into the token as `allowed-origins` for adapters (docs). |
| **403 Forbidden** when the login form is submitted or on requests that "check the origin", only behind a proxy | **typical:** a bare `403` page or JSON | **`proxy-headers` is not set** (docs: "If you are using a reverse proxy ... and do not set the `proxy-headers` option ... you will see 403 Forbidden responses to requests via the proxy that perform origin checking"), or the proxy does not send `X-Forwarded-*` or `Host` correctly. | `KC_PROXY_HEADERS=xforwarded` (or `forwarded`) and make the proxy **overwrite** those headers; add the proxy's IP to `KC_PROXY_TRUSTED_ADDRESSES` ([02](02-https-and-proxy.md)). Check with `hostname-debug`. |
| Links, redirects or discovery contain `http://` while users use `https://`, or the wrong host or port | | `proxy-headers` missing, **trusted addresses do not match** (headers from other addresses are ignored, docs), the proxy does not send `X-Forwarded-Proto`, or `KC_HOSTNAME` is only a host name (scheme and port are then taken from headers). | Set `KC_HOSTNAME` to the **full public URL** (`https://sso.example.com`); fix the headers; read `hostname-debug` ([02](02-https-and-proxy.md)). |
| Everything is under a path such as `/auth` or `/keycloak` and breaks | 404 pages, broken CSS | The proxy path and Keycloak's path differ (docs: use a simple host name with `xforwarded` and the `X-Forwarded-Prefix` header, **or** a full URL in `hostname` including the path, **or** `http-relative-path`). Keycloak 17 and later serve at `/` without the old `/auth` prefix (the oauth2-proxy docs still show `/auth` only for versions below 17). | Pick **one** of the three documented ways and keep it. |
| **`HTTPS required`** | **typical:** `HTTPS required` (login page, or `{"error":"invalid_request","error_description":"HTTPS required"}` from an endpoint) | The realm's **Require SSL** is `external` (the default in the repo realm) or `all`, and the request came over **HTTP from a non-private address** (docs: `external` allows plain HTTP only from private IPv4 addresses such as `localhost`, `10.x`, `192.168.x`, `172.16.x`). Typical cases: a public IP or host name over HTTP; a proxy that terminates TLS but does not send `X-Forwarded-Proto: https`; the **master** realm, which has its own setting. | Use HTTPS (and the proxy headers). Never switch to `none` outside a lab. If you locked yourself out of the master realm console, open it from a private address or `localhost` (`external` allows that) and fix the realm. |
| **Account is not fully set up** | **typical:** `Account is not fully set up` (`invalid_grant` on the password grant; a login page asking to update the account) | A **required action** is pending (Update Password, Verify Email, Update Profile, Configure OTP, Terms) or **Verify Profile** found that the user lacks data the **user profile** requires (first name, last name, e-mail). The repo's capstone says the same for realm-JSON users: "first and last name and e-mail must be present". | Users > user > **Required user actions** and clear them, or complete the missing attributes; check Realm settings > **User profile** for newly required attributes ([05](05-beyond-oidc.md)); for test users set *Email verified*. The password grant cannot complete a required action, so use a browser flow or clear the action. |
| The password is right but the login says wrong user or password | `Invalid username or password` (docs) | Brute force protection **locked** the account; for security the message is the same as for a wrong password (docs). Or the user is disabled, or comes from a failing LDAP provider. | Realm events: `USER_DISABLED_BY_TEMPORARY_LOCKOUT` or `..._PERMANENT_LOCKOUT`; Users > user: enable. For a temporary lock wait. ([06](06-operate-and-harden.md), section 2). |
| One-time codes are rejected | | Phone and server clocks differ more than the OTP **look-around window** (default `1`, about 90 seconds in total for a 30 s period, docs); or the code was already used (codes are not reusable by default). | Fix the time on the server and phone; wait for the next code; widen the window only as a last resort. |
| WebAuthn or passkey stopped working after a host name change | | A credential is bound to the **Relying Party ID**, which defaults to the host part of Keycloak's base URL (docs). | Keep the public host name stable ([02](02-https-and-proxy.md)); after a change users must register again (or set the RP ID explicitly **before** users enrol). |
| "Forgot password" does nothing, or the e-mail never arrives | | **Forgot password** is off, or the realm **Email** tab has no valid host or From, or the SMTP server rejects the connection; the links use `KC_HOSTNAME`. Listener e-mails go only to **verified** addresses (docs). | Realm settings > **Login > Forgot password**; **Email** tab; send a test with Users > user > Credentials > **Credential Reset > Verify Email**; read the server log ([05](05-beyond-oidc.md)). |
| After editing a theme nothing changes | | Theme and template **caching** is on (the default in production, off in `start-dev`). | While developing: `--spi-theme--static-max-age=-1 --spi-theme--cache-themes=false --spi-theme--cache-templates=false`; to clear the cache delete `data/tmp/kc-gzip-cache` (docs). Turn caching back on afterwards. |
| LDAP users cannot sign in, or the user list is slow or fails | | A failing LDAP provider with high priority **does not fail over**; separate several URLs with **spaces**, not commas (`ldap://a,ldap://b` is a connection error; a comma plus space silently drops the first URL; docs); the CA of `ldaps://` is not in the truststore; the bind credentials changed. | Raise `org.keycloak.storage.ldap` to `trace` ([05](05-beyond-oidc.md)); disable the provider with its **Enabled** switch to restore other logins; use the local admin ([06](06-operate-and-harden.md)). |

## Token endpoint and OAuth errors

| Symptom | Typical message | Cause | Check and fix |
|---|---|---|---|
| Token request fails after a successful login | `{"error":"invalid_grant"}` (RFC 6749); **typical** description: `Code not valid` | The authorization **code** was already used or expired (single use; the docs say keep its lifetime **under 10 seconds**, *Client login timeout*), or `redirect_uri` or the PKCE `code_verifier` differ from the authorization request. | Start the sign-in again; send the same `redirect_uri` and the stored verifier; never retry a code. |
| Refresh request fails | `invalid_grant`; **typical** description: `Token is not active` or `Session not active` | The SSO or client session ended (idle or max timeout, sign-out, **Sign out all**), the refresh token expired, or **Revoke Refresh Token** is on and an **old** refresh token was reused (each one is single-use then; docs). | Sign in again; always store the **newest** refresh token; compare the timeouts of [06](06-operate-and-harden.md), section 3. |
| Password grant (`grant_type=password`) fails | `invalid_grant`; **typical:** `Invalid user credentials`, `Account is not fully set up` | Wrong credentials, a pending required action (row above), or the client lacks **Direct access grants**. | Prefer authorization code with PKCE; use the password grant only for scripts, with a test user that has no required actions. |
| `unauthorized_client` | **typical:** `Client not allowed for direct access grants` / `Invalid client or Invalid client credentials` (`invalid_client`) | The flow is not enabled on the client (Standard flow, Direct access grants, Service accounts roles), the client is **public** but sends a secret (or **confidential** and sends none), or the secret is wrong or was rotated. | Client > Settings > **Capability config**; Credentials tab; a secret that was regenerated needs updating in the app ([06](06-operate-and-harden.md), section 4). |
| `invalid_scope` | **typical:** `Invalid scopes: <name>` | A requested scope is not a **client scope** assigned to the client (default or optional). Optional scopes, `offline_access` among them, are granted **only when requested**. | Client > **Client scopes > Add client scope**: add it as **Optional** (or Default); request it in `scope`; the **Evaluate** tab shows what a request would give. |
| No refresh token for an offline use case | | `offline_access` was not requested, the user lacks the realm role `offline_access`, or the client's scope does not include it (docs). | Request `scope=offline_access`; keep the default role and scope. |
| PKCE error | **typical:** `Missing parameter: code_challenge_method` | The client is set to **require PKCE** (Advanced settings) and the request has none, or the verifier is wrong. | Make the client library send `code_challenge_method=S256` ([04a](04a-clients-spa-mobile-desktop.md)). |
| 503 on every request under load | `503 Server not Available` (docs, `http-max-queued-requests`) | The request queue limit is reached, so excess requests are rejected at once (the setting is off by default). | Scale, or raise the limit; look at database latency first ([06](06-operate-and-harden.md), sections 8 and 9). |

## Claims and roles

| Symptom | Cause | Check and fix |
|---|---|---|
| **Roles missing** in the access token | The roles in a token are the **intersection** of the user's roles (direct, via groups, via composites) and the client's **role scope mappings**; with **Full scope allowed** off only roles listed under Client > Client scopes > `<client>-dedicated` > **Scope** appear. Also possible: the user does not have the role; the `roles` client scope was removed from the client; the role mapper's **Token claim name** differs from what your API reads (default `realm_access.roles` for realm roles, `resource_access.<client>.roles` for client roles). Admin roles are never delivered through a protocol mapper (docs). | Run **Evaluate** for the user and client; read the claims; fix the scope mapping or the claim name ([03](03-realm-as-code.md)). |
| **`aud` missing** or not what the API expects | By default Keycloak fills `aud` from the **client roles** in the token (the *audience resolve* mapper), so a realm-role-only user often gets `account` or nothing useful. Your API's name is not added automatically (docs: add it with a client scope or an **Audience** mapper). | Add an **Audience** mapper (*Included Client Audience* or *Included Custom Audience*, **Add to access token** on) to the client or a client scope. The repo realm does this for `tasks-api` ([capstone chapter](../../../capstones/platform/tutorials/phase-3-identity/03-keycloak-identity.md)). Then set the API's expected audience to exactly that value ([04b](04b-apis-and-server-apps.md)). |
| `groups` missing | No group mapper exists by default. | Add a **Group Membership** mapper to a client scope; decide on *Full group path*. |
| A custom attribute is missing in the token | The attribute is not in the **user profile**, or no **User Attribute** mapper exists, or the mapper's *Add to access token* is off; unmanaged attributes may be disabled. | Realm settings > User profile; the mapper's toggles (ID token, access token, userinfo, introspection) ([05](05-beyond-oidc.md)). |
| Claim present in the ID token, absent in the access token (or the reverse) | The mapper toggles are per token type. | Decode both ([above](#first-look-in-these-places)); set the toggles. |
| `email_verified` is `false` | The user's **Email verified** switch is off; for brokered users the provider's claim or **Trust Email** decides (docs). | Verify the e-mail; set *Trust Email* only for providers you trust. |
| `sub` is not what a database expects | `sub` is the Keycloak user **id**. The repo's realm fixes the id of each seed user so it equals the id in the database. | Import users with explicit ids as in the capstone chapter. |

## The API says 401 or 403

401 means "I cannot trust this token" (missing, malformed, bad signature, wrong issuer or audience, expired); 403 means "valid, but not allowed" (missing scope or role).

| Symptom | Typical message (by library) | Cause | Check and fix |
|---|---|---|---|
| **Issuer mismatch** (wrong `iss`, often only inside Docker) | **typical:** Python: `Invalid issuer`; ASP.NET: `IDX10205: Issuer validation failed`; Go: `oidc: id token issued by a different provider, expected "..." got "..."` | The API's configured issuer differs from the token's `iss`. With `KC_HOSTNAME` set to a **full URL** the issuer is that URL for every caller; with only a host name, `hostname-strict=false` or a missing value, Keycloak builds URLs from the **request** (docs), so `localhost:8180`, `127.0.0.1:8180` and `keycloak:8080` give different issuers. Also: trailing slash (Keycloak's issuer has none), `http` against `https`, a wrong realm name. | Set `KC_HOSTNAME=https://sso.example.com` (the repo uses `http://localhost:8180`) and `KC_HOSTNAME_BACKCHANNEL_DYNAMIC=true` so containers can still call `http://keycloak:8080` while `iss` stays the public one ([02](02-https-and-proxy.md)). Configure the API with the `issuer` copied from the discovery document, and let it fetch keys from the address it can reach (the discovery `jwks_uri` shows the backchannel host when you fetch it that way). |
| Audience mismatch | **typical:** Python: `Audience doesn't match`; Go: `oidc: expected audience "..." got [...]` | `aud` lacks your API (row above). | Add the Audience mapper; decode a token and use what `aud` really holds. |
| Wrong algorithm | **typical:** `The specified alg value is not allowed` (PyJWT) | The API pins a different algorithm than the realm signs with (Realm settings > Tokens > **Default signature algorithm**, per-client override). | Pin the algorithm the discovery document lists (`id_token_signing_alg_values_supported`), normally RS256. |
| Key not found after a key rotation | **typical:** Python: `Unable to find a signing key that matches`; others: unknown `kid` | The API cached the old JWKS and a token carries the new `kid`. Keycloak keeps the old key as a passive key during a rotation ([06](06-operate-and-harden.md), section 4), so refetching the JWKS fixes it. | Let the library refetch on an unknown `kid`, or restart the API; rehearse a rotation. |
| Token expired or not yet valid | **typical:** `Signature has expired`, `ImmatureSignatureError`, `token is expired` | The access token is short-lived (normal: refresh it), **or the clocks of the API host and Keycloak differ** (a token can look not yet valid or already expired). Library leeway defaults differ (PyJWT 0 s, `jsonwebtoken` 60 s). | Synchronise time everywhere (NTP; on Docker Desktop the VM clock can drift after the host sleeps, a common cause that the Keycloak docs do not cover); add a small leeway (about 30 s); refresh before expiry. |
| JWKS download fails | Connection refused, 403, or an HTML page instead of JSON | Inside a container `localhost` is the container; or a proxy or WAF blocks server-to-server calls to `/realms/<realm>/protocol/openid-connect/certs`; or Keycloak is not reachable on the backchannel name. | Use an address the API container can reach (`http://keycloak:8080/...`); allow that path through the WAF. |
| Discovery or JWKS returns 404 | **typical:** `{"error":"Realm does not exist"}` | The realm name in the URL is wrong or the realm was not imported (see "Realm import" below). | Open `/realms/<realm>/.well-known/openid-configuration` in a browser. |
| **401 from the Admin REST API** with your own client or service account | HTTP `401 Unauthorized` (docs) | **26.8.2:** the Admin API requires the token's `aud` to contain the realm's Admin API URL **and** the **`kc-admin-api`** client scope; the built-in `admin-cli` and `security-admin-console` have it, your clients do not (docs: *Upgrading*). A rolling update can also cause it for a while (old nodes issue tokens without that audience). | Assign the `kc-admin-api` client scope (default or optional) to the client; do not turn the check off (`--spi-admin--audience-check-enabled=false` is "strongly discouraged"). |
| **401 from the SCIM API** | HTTP `401 Unauthorized` (docs) | The token's `aud` is not the exact SCIM base URL (`.../realms/<realm>/scim/v2` as Keycloak sees it, with scheme, host, port), the client is public, or the service account lacks roles (docs) | Add the Audience mapper with the base URL; assign `manage-users` in **both** the client scope and the service account ([05](05-beyond-oidc.md)). |
| 403 for an admin in your own app | | The role claim is not read (wrong claim path), or the role is not in the token (see "Roles missing"). | Decode the token; fix the claim name or the scope mapping. |
| Angular `angular-oauth2-oidc` rejects the discovery document | A console message about the discovery document | The library's `strictDiscoveryDocumentValidation` requires all endpoints to start with the issuer; Keycloak's endpoints do. If it fails, the issuer the app was given differs from the document's (see "Issuer mismatch"). | Fix the issuer first; only then think about `strictDiscoveryDocumentValidation = false` ([04a](04a-clients-spa-mobile-desktop.md)). |

## Platform

| Symptom | Typical message | Cause | Check and fix |
|---|---|---|---|
| **Realm import ignored** (changed JSON, nothing changes; or the realm is missing) | **typical:** no error | `--import-realm` imports a realm **only if it does not exist yet** ("the import operation is skipped": docs); the flag is missing; the file is not a regular file ending in `.json` directly in `/opt/keycloak/data/import` (subfolders are ignored); the file is not mounted. (The docs name exported files `<realm>-realm.json` and say that convention is required for directory imports and start-up import; the repo's `realm-tasksteams.json` was imported in the capstone run, so check the log before blaming the name.) The server does not finish starting until imports are done. | Dev lab: `docker compose down -v`, then `up -d --wait`. Production: stop Keycloak and run `kc.sh import --dir <dir> --override false` (or `true` to replace; **all nodes stopped**, docs), or change the realm through the Admin API or the console. Read the log line `Realm '...' imported` (the capstone shows it). |
| **Health endpoint not found** or connection refused on 8080 | `404`, `connection refused` | Health is on the **management port 9000**, not 8080/8443 (docs); `KC_HEALTH_ENABLED` is a **build** option (`true` at build time, or on a non-optimized `start`); port 9000 is not published (by design); with HTTPS enabled the management interface is **HTTPS too**, so `http://` fails and the image has no `curl` (docs). | `docker compose exec keycloak bash -c '...'` with the bash TCP form of [06](06-operate-and-harden.md), section 6, or `curl --head -fsS http(s)://localhost:9000/health/ready` from where 9000 is reachable. |
| `/health/ready` is 503 for a long time after an update | `503` | Migration is running; `ready` stays DOWN until initialisation ends (docs); default migration timeout 30 minutes (`--transaction-setup-timeout`). | Read the log; wait; do not restart a migrating server. |
| Container exits at once with `start` (it worked with `start-dev`) | **typical:** a message about missing HTTPS key material or a missing hostname | Production mode "expects a hostname ... and HTTPS/TLS" (docs): either `--hostname` (or `--hostname-strict=false`, discouraged) and an HTTPS certificate, or `--http-enabled=true` behind a TLS proxy. | See [06](06-operate-and-harden.md), section 10. |
| **`--optimized` start fails** about a build option | **typical:** `The following build time options have values that differ from what is persisted - the new values will NOT be used until another build is run: ...` | A build option (database vendor, health, metrics, features, cache and others) has a **different value** at start than at `build` ("if that option has a different value ... an error occurs", docs). Equal values are ignored silently. | Rebuild the image with the value you want, or move the option into the builder stage. Do not pass build options at start when using `--optimized`. In Docker also see the next row. |
| `start --optimized` complains that a **provider JAR changed** | | Docker changed the file timestamps the `build` recorded (docs, *Known issues with Docker*). | Add `RUN touch -m --date=@1743465600 /opt/keycloak/providers/*` before `RUN ... kc.sh build` (the docs' example). |
| **Database connection errors** | **typical:** `Failed to obtain JDBC connection`, `Connection to postgres:5432 refused`, `FATAL: password authentication failed for user "keycloak"` | The host name is not the Compose service name, or the database is not ready (use a health-checked `depends_on`); the password in `KC_DB_PASSWORD` differs from the one the PostgreSQL volume was initialised with (the image reads `POSTGRES_PASSWORD` **only when the data directory is first created**); a password with `$` was mangled (use **`KCRAW_DB_PASSWORD`**, docs); `KC_DB` (the build option) names a different vendor than the server you point at; TLS verification (`db-tls-mode=verify-server`) rejects the certificate; the connect timeout is 10 s (`db-connect-timeout`, docs). | `docker compose logs postgres keycloak`; test the credentials with `docker compose exec postgres psql -U keycloak -d keycloak -c "select 1"`; fix `.env` and recreate. |
| Upgrade stops during migration | MySQL: `Multiple primary key defined (1068)` (docs) | MySQL 8.0.30+ with generated invisible primary keys (docs: set `sql_generate_invisible_primary_key` to `OFF` first). Other causes: a too-short migration timeout; dev-file (H2) databases cannot be migrated at all (docs). | Restore the backup; fix the cause; retry on a copy ([06](06-operate-and-harden.md), section 7). |
| Nobody can sign in to the **Admin Console** (password lost, locked, MFA device lost) | | Forgotten password, **brute force lock** on the admin, an enforced second factor without a usable device, or a misconfigured browser flow in the master realm. | **Recover with a temporary admin** (next section). |
| Admin Console unreachable after setting `KC_HOSTNAME_ADMIN` | **typical:** a start-up validation error | Docs: with `hostname-admin` the `hostname` must be a **full URL**, not just a host name; the admin host must resolve and the proxy must serve it with a valid certificate. | Set both as URLs; test from inside the allowed range. |
| **Everything vanished** after `docker compose down` in the lab | | The repo's `start-dev` uses H2 **inside the container** and no volume: removing the container removes the data (the realm file is imported again at the next start, the rest is gone). | That is by design for the lab; use PostgreSQL and a volume for anything you keep ([06](06-operate-and-harden.md), section 10). |
| Slow admin pages or high CPU | | Few caches for many clients (docs: above 2500 concurrent clients raise `users` and `realms` caches), password hashing CPU (1 vCPU per 15 logins per second), an LDAP provider doing a search per imported user in unfiltered lists (docs), too little memory (heap is 70 % of the container limit). | Measure with `/metrics`; see [06](06-operate-and-harden.md), sections 6 and 9. |

## Locked out of the admin console: recover with a temporary admin

Facts from *Bootstrapping and recovering an admin account*: the **`bootstrap-admin`** command creates a **temporary** administrator (user or service account) in the master realm. **All Keycloak nodes must be stopped** first. Run it with the **same database options** as the server (and add `--optimized` if you use an optimized image). The start-up variables `KC_BOOTSTRAP_ADMIN_*` do **nothing** once the master realm exists, so they cannot recover a lost account.

Against the production-shaped Compose file of [06](06-operate-and-harden.md), section 10 (PowerShell; the password appears on screen, so use a throwaway one and change it at once):

```powershell
$env:RECOVERY_PASSWORD = Read-Host "Temporary admin password"
docker compose stop keycloak
docker compose run --rm --no-deps -e RECOVERY_PASSWORD keycloak bootstrap-admin user --username recovery-admin --password:env RECOVERY_PASSWORD --no-prompt --optimized
Remove-Item Env:RECOVERY_PASSWORD
docker compose up -d keycloak
```

| Part | Meaning |
|---|---|
| `docker compose stop keycloak` | Docs: stop every node before the command. The database container keeps running. |
| `docker compose run --rm --no-deps ... keycloak bootstrap-admin user` | A one-off container of the same image and environment (so the same `KC_DB_*`), running `kc.sh bootstrap-admin user`. |
| `--username recovery-admin --password:env RECOVERY_PASSWORD` | The new account; the password comes from an environment variable instead of the command line (docs). |
| `--no-prompt` | Fail instead of asking questions (docs). |
| `--optimized` | Skip the build check when you use an optimized image (docs). |

Then sign in as `recovery-admin` (the console shows a "temporary admin" warning), repair the real administrator (reset the password, **delete the lost OTP or WebAuthn credential**: Users > user > Credentials, or re-enable a locked user) and **delete the temporary account** ([06](06-operate-and-harden.md), section 1). Expected result of the command: the account exists afterwards (not captured; the output text is not documented).

**An enforced second factor for the whole realm** can lock out even the recovery admin. The docs' route is a temporary **service account** and `kcadm`:

```text
kc.sh bootstrap-admin service --client-id recovery-svc --client-secret:env SECRET_VAR
kcadm.sh config credentials --server http://localhost:8080 --realm master --client recovery-svc --secret <secret>
kcadm.sh get users/{userId}/credentials -r {realm-name}
kcadm.sh delete users/{userId}/credentials/{credentialId} -r {realm-name}
```

(from the docs; run the first line with the server **stopped**, then start it, then use `kcadm.sh`, which talks to a **running** server and lives at `/opt/keycloak/bin/kcadm.sh` in the image; the credential entry to remove has `type` `otp` for OTP.) Delete the service account afterwards.

**The repo's lab stack** (`start-dev`, data inside the container) has nothing worth recovering: run `docker compose down` and `up -d`; the admin from `.env` and the realm from the import file are created again.

## When you are stuck

1. Reproduce with the smallest client (the capstone's check script, or the desktop script in [04a](04a-clients-spa-mobile-desktop.md)); a working token proves Keycloak and the client are fine.
2. Compare the three values that must match between Keycloak, client and API: **issuer**, **client ID / audience**, **redirect URI** (and the **Web origin** for browser apps).
3. Read the **server log** around the failing request and the matching **event** (Events > the error event's `error` field).
4. Ask with: the Keycloak version (`26.8.2`), how you run it (`start-dev` or `start`, proxy), the exact secret-free error text, and what the decoded token's `iss`, `aud` and `azp` say. Never post tokens, `.env` files, client secrets or recovery passwords.

Back to the [guide](../GUIDE.md), or practise with the [lesson](../101-zero-to-hero/phase-1-identity-with-keycloak/01-keycloak-zero-to-hero.md).
