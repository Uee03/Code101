---
title: "Guide 07: Troubleshooting Authentik by symptom"
verified: not yet run
updated: 2026-12-01
---

# Guide 07: Troubleshooting by symptom

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

Back to the [guide](../GUIDE.md). Previous: [06 Operate and harden](06-operate-and-harden.md). Messages marked **typical** are the usual wording of the tool or standard named (OAuth 2.0 error codes are from RFC 6749 section 5.2 and OpenID Connect Core); they were **not captured** on a run of this guide. The "Cause" column lists only causes that the official docs, the library sources or the lesson's reading of the authentik source support; where authentik-specific causes are not documented the row says so.

## First, look in these places

| Where | How |
|---|---|
| Server and worker logs | `docker compose logs --tail 100 server worker` (JSON lines). Error responses from the OAuth endpoints carry a `request_id`; search the **server** log for it to get the detail (machine-to-machine docs). |
| Events | Admin interface **Events > Logs** (login failures, authorizations, configuration changes). |
| The configuration the containers really use | `docker compose run --rm worker ak dump_config` (docs). |
| The discovery document | The address `/application/o/<slug>/.well-known/openid-configuration`: copy `issuer` and `jwks_uri` from it, not from memory. |
| The token's claims | Decode the payload (below). |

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

Read `iss`, `aud`, `exp`, `scope`, `roles` and `groups` and compare them with what your API is configured to expect.

## Sign-in and the admin interface

| Symptom | Typical message | Cause | Check and fix |
|---|---|---|---|
| Authentik shows an error page when the app starts sign-in | wording like "the request fails due to a missing, invalid, or mismatching redirection URI" | The `redirect_uri` in the request is not on the provider's list. **Strict** entries must match character by character (scheme, host, port, path, trailing slash); **regex** entries must match fully, and an unescaped `.` matches any character (docs). | Compare the address in the browser's address bar (the `redirect_uri=` parameter) with the provider's entries. `localhost` and `127.0.0.1` differ. For desktop apps use the regex entry ([03](03-blueprints.md)). |
| `Not Found` on the first-run page | | The address lacks the final slash, or the server is still starting (docs). | Use `/if/flow/initial-setup/`. Wait for `/-/health/ready/`; restart the containers; as a last resort `docker compose exec server ak changepassword akadmin` (docs). |
| **Locked out of the admin account** | | Misconfigured stage, failed flow import, forgotten password (docs). | Create a recovery key: `docker compose run --rm server create_recovery_key 10 akadmin` prints a link valid for 10 minutes that signs you in as `akadmin` (Kubernetes: `kubectl exec -it deployment/authentik-worker -c worker -- ak create_recovery_key 10 akadmin`). **Whoever has the link has direct access**: keep it secret and use it at once. Then fix the flow or set a new password. |
| Endless loading indicator, generic authentication error, or the browser console says mixed content blocked | `Mixed Content: The page at 'https://...' was loaded over HTTPS, but requested an insecure ...` | authentik reads an HTTPS request as HTTP (docs). | The proxy must send `X-Forwarded-Proto: https`; the proxy's address must be in `AUTHENTIK_LISTEN__TRUSTED_PROXY_CIDRS` ([02](02-https-and-proxy.md)). |
| CSRF error when saving an object | | Wrong `Host` or `Origin` header (docs). | Open `/api/v3/admin/system/`: `HTTP_HOST` must equal your domain, no port; the failing POST's `Origin` header must match. |
| A user cannot see or open an application | | With **no** bindings every user has access; once bindings exist, only matching users, groups or policies do. **Policy engine mode** `any` needs one match, `all` needs every one (docs). | Application > **Policy / Group / User Bindings**; check group membership and the mode. |
| Redirect loop on an app behind Traefik/nginx forward auth | | The forward-auth middleware was applied to authentik's own router or entry point (docs). | Remove it from authentik's router ([05](05-beyond-oidc.md)). |
| Outpost shows "disconnected" or proxy provider broken | | WebSocket upgrade headers missing, proxy older than HTTP/1.1, **or a version that differs from the server** (docs). | Add `Upgrade`/`Connection` headers; upgrade the outpost to the server's version; check `AUTHENTIK_HOST` and the token. |
| Everyone signed out after a restart or change | | `AUTHENTIK_SECRET_KEY` changed (it signs cookies; docs). | Restore the old key if the change was by accident. |
| An uploaded icon or background is missing after recreating the containers | | `/data` is not on a persistent volume (docs: uploads live in `/data`). | Mount a volume or use S3; the docs have a troubleshooting page *Image upload*. |

## Token endpoint and OAuth errors

| Symptom | Typical message | Cause | Check and fix |
|---|---|---|---|
| Token request fails for a **public** client | `{"error": "invalid_client"}` | RFC 6749: client authentication failed. In `views/token.py` and `token/base.py` at the tag 2026.8.7 the causes for a public provider are: no provider with that `client_id`, or (authorization code grant) a `redirect_uri` in the token request that does not match a registered **authorization** address. A client secret is not checked for a public provider; a confidential provider with a wrong or missing secret also answers `invalid_client`. A grant type that the provider does not list answers `invalid_grant`, not `invalid_client`. | Check the **client ID**, the `redirect_uri` (exactly the one of the authorize request) and the **client type** of the provider; configure the library as a public client (no secret, `client_id` in the body; for `openid-client` use `client.None()`); read the server log entry for the `request_id`. |
| Token request fails after the redirect | `{"error": "invalid_grant"}` | The code was already used or expired (one-time, short-lived; the lesson read about one minute), or `redirect_uri` or `code_verifier` differ from the authorization request. | Start the sign-in again; make the client send the same `redirect_uri` and the stored verifier; do not retry a code. |
| `invalid_grant` right after sign-in, or `unsupported_grant_type` | | At the tag 2026.8.7 a grant type that the provider does not list answers `invalid_grant` (log cause `grant_type_not_configured`); `unsupported_grant_type` appears only for a grant type authentik does not know. Grant types are selectable on the provider (the docs say all are selected by default). | Enable `authorization_code` or `refresh_token` as needed. Prefer disabling the ones you do not use. |
| `invalid_scope` or a claim that is simply missing | | A scope that is not selected on the provider is not granted (at authorize and token time requested scopes are cut down to the ones on the provider, silently); a custom scope needs a scope mapping (docs). A **refresh** request that sends a `scope` without `offline_access` answers `invalid_scope`; leave `scope` out or include it. | Provider > Scopes: add the mapping; request the scope. |
| No refresh token in the response | | The client did not request `offline_access`, or the provider lacks the `offline_access` scope mapping (docs, since 2024.2). | Request the scope; add the mapping. |
| PKCE seems optional | | Read at the tag 2026.8.7: the server checks the verifier only if a challenge was sent, a challenge without `code_challenge_method` counts as `plain`, and there is no switch that makes PKCE mandatory. | Make every client send `code_challenge_method=S256`. |
| **Browser reports CORS** on the token or discovery request | `Access to fetch at '.../application/o/token/' from origin '...' has been blocked by CORS policy` | Read at the tag 2026.8.7 (`views/token.py`, `userinfo.py`, `provider.py`, `utils.py` `cors_allow`): the discovery, token and userinfo views answer cross-origin requests only for origins whose scheme, host name and port equal those of one of the provider's redirect URIs (authorization and logout entries; a preflight `OPTIONS` is answered for any origin). The JWKS answers `*`. A token request with an unknown `client_id` has no provider, so the error answer has **no** CORS headers and the browser shows CORS instead of `invalid_client`. A proxy or WAF that strips or adds `Origin`/CORS headers also causes this. | The app's origin must equal the origin of one redirect URI (scheme, host and port); check the client ID; test with the proxy bypassed; for discovery only, give `oidc-client-ts` the `metadata` by hand. |

## Claims and roles

| Symptom | Cause | Check and fix |
|---|---|---|
| `groups` missing | The client did not request `profile`, or the `profile` mapping is not selected on the provider, or **Include claims in id_token** is off (claims reach ID and access tokens only then; docs). | Request `profile`; provider > Scopes; the toggle. |
| `roles` missing | Same four causes for the `roles` mapping, or the user's groups have no role attribute (blueprint of [03](03-blueprints.md)). | Request `roles`; check group attributes in **Directory > Groups**. |
| `roles` contains duplicates or extra entries | Several mappings return the same claim: lists are merged without duplicates; the built-in `entitlements` scope also returns `roles` (docs). | Do not request `entitlements` if you use your own `roles` mapping, or use only entitlements. |
| `sub` is a long hash, not a UUID | `sub_mode` is the default hashed user ID. | Set **Subject mode** to the user UUID **before** users exist in your database. |
| Claims correct in the ID token, missing in the access token | Reading the wrong token, or the toggle above is off. | Decode both ([above](#first-look-in-these-places)). |
| `email_verified` is `false` | Default since 2025.10 (docs). | Docs page *Verify email addresses*. |

## The API says 401 or 403

401 means "I cannot trust this token" (missing, malformed, bad signature, wrong issuer or audience, expired); 403 means "valid, but not allowed" (missing scope or role).

| Symptom | Typical message (by library) | Cause | Check and fix |
|---|---|---|---|
| Issuer mismatch | Python: `Invalid issuer`; ASP.NET: `IDX10205: Issuer validation failed`; Go: `oidc: id token issued by a different provider, expected "..." got "..."` or, at start, `oidc: issuer URL provided to client ("...") did not match the issuer URL returned by provider ("...")` | The configured issuer differs from the token's `iss`: trailing slash, `http` against `https`, `localhost` against `127.0.0.1`, wrong slug, or a second provider with its own issuer. | Copy `issuer` from the discovery document. Accept several issuers explicitly if you have several providers ([04b](04b-apis-and-server-apps.md)). |
| Audience mismatch | Python: `Audience doesn't match`; Go: `oidc: expected audience "..." got [...]` | The API expects an API name; by default authentik sets `aud` to the **client ID** of the provider that issued the token (a scope mapping can replace it at 2026.8.7, undocumented: [04](04-connect-your-project.md) section 7). | Set the audience to the client ID(s), or decode a token and use what its `aud` really holds. |
| Wrong algorithm or no key | `The specified alg value is not allowed` (PyJWT); the JWKS is empty | The provider has **no signing key**, so tokens are HS256 (client secret as key) and no public key is published (docs). | Select a certificate as the **Signing key**; pin RS256 in the API. |
| Key not found after a certificate change | Python: `Unable to find a signing key that matches`; others: unknown `kid` | The API cached the old JWKS. | Let the library refetch, or restart the API; plan certificate rotation ([06](06-operate-and-harden.md)). |
| Token expired or not yet valid | `Signature has expired`, `ImmatureSignatureError`, `token is expired` | The access token lived out (a short lifetime is normal: refresh it), **or the clocks of the API host and authentik differ**. Library leeway defaults I read: `jsonwebtoken` 60 s, PyJWT 0 s (you set `leeway`). | Synchronise time on all hosts (authentik works in UTC; do not mount host time files into the containers, docs); add a small leeway (30 s); refresh tokens earlier. |
| JWKS download fails | Connection refused, 403, a CAPTCHA or HTML page instead of JSON | In a container `localhost` is the container; or a CDN/WAF challenges the server-to-server request; the docs warn that interactive challenges on the OpenID configuration and JWKS endpoints break validation. | Use an address the API container can reach for the key download; add a narrow allow rule for those endpoints. |
| Discovery or JWKS returns 404 | | Wrong slug, or the application or provider is missing. | Open the discovery address in a browser. |
| Angular: discovery rejected, no redirect | A console message about the discovery document | `strictDiscoveryDocumentValidation` requires `authorization_endpoint`, `end_session_endpoint`, `userinfo_endpoint` and `jwks_uri` to start with the issuer (library source); authentik serves authorize and userinfo under `/application/o/` without the slug, so the check fails with the default issuer mode (the trailing slash of the issuer is not the cause). | Set it to `false` ([04a](04a-clients-spa-mobile-desktop.md)). |
| 403 for an admin | | Role claim not read: ASP.NET `RoleClaimType` still default, or the client did not request `roles`. | Decode the token; fix the claim name or request the scope. |

## Platform

| Symptom | Cause | Check and fix |
|---|---|---|
| **The worker is not running or not healthy.** Symptoms: e-mails and notifications do not arrive, blueprints are not applied, outposts are not deployed or updated, synchronisation does not run, **Dashboards > System Tasks** is empty or stale | Background work runs only in the worker (architecture and background-tasks pages). | `docker compose ps`; `docker compose exec worker ak healthcheck` (docs); `docker compose logs --tail 100 worker`; the worker needs the same database and `AUTHENTIK_SECRET_KEY` as the server. Restart it. |
| **E-mail does not send** | The worker sends it. Wrong SMTP host, port or credentials; `USE_TLS` and `USE_SSL` both true (never both) or the wrong one for the port (587 with STARTTLS, 465 with implicit TLS); the provider blocks outgoing SMTP ports (docs); a private CA that the container does not trust. | `docker compose exec worker ak test_email you@example.com` (docs; with `-S <stage name>` for a stage with its own settings); read the worker log; use a relay on another port; for a private CA mount the CA and set `SSL_CERT_FILE` ([05](05-beyond-oidc.md)). |
| `required variable PG_PASS is missing a value` | `.env` missing in the folder or without the key (the `:?` text of the Compose file). | Run Compose in the folder that holds `.env`; add the key ([01](01-install.md)). |
| `Bind for ...:9000 failed: port is already allocated` | Another program or the lesson's lab uses the port. | Stop it or change `COMPOSE_PORT_HTTP`. |
| Server never becomes healthy | Database not ready or unreachable (`/-/health/ready/` fails when PostgreSQL cannot be reached), wrong DB password after `.env` changed, TLS mode of PostgreSQL. | `docker compose logs postgresql server`; remember the PostgreSQL image reads `POSTGRES_PASSWORD` only when the data directory is first created. |
| Upgrade finished but the version did not change | A migration problem; the docs say to search the server logs for `migration inconsistency`. | Restore the backup and upgrade release by release ([01](01-install.md)). |
| Admin pages slow after an upgrade | Outdated PostgreSQL statistics (docs). | Run `ANALYZE;` ([01](01-install.md)). |
| A blueprint is not applied | The file is not under `/blueprints` in the **worker**; discovery runs on file events and every 60 minutes; one failing entry rolls back the whole blueprint (atomic). | Customization > Blueprints: status of the instance and **Apply**; worker log. |
| Sign-in seems to loop or you are "signed out" after switching address | The session cookie belongs to the host you used (by default the domain you access authentik under, configuration page), so `localhost` and `127.0.0.1` do not share a session; or `AUTHENTIK_COOKIE_DOMAIN` is set to a domain that does not include your host. | Always use one spelling of the host; check the cookie domain setting. |

## When you are stuck

1. Reproduce with the smallest client (the lesson's check script, or the desktop script in [04a](04a-clients-spa-mobile-desktop.md)); a working token proves authentik and the provider are fine.
2. Compare the three values that must match between provider, client and API: issuer, client ID/audience, redirect URI.
3. Read the **server log** around the failing request and the matching **event**.
4. Ask with: the authentik version, how you installed it, the exact (secret-free) error text, and what the decoded token's `iss`, `aud` and `scope` say. Never post tokens, `.env` files or recovery links.

Back to the [guide](../GUIDE.md), or practise with the [lesson](../101-zero-to-hero/phase-1-identity-with-authentik/01-authentik-zero-to-hero.md).
