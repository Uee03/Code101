# Glossary: Platform identity with Authentik

| Term | Meaning |
|------|---------|
| access token | A short-lived signed credential the app sends to the API; here a JWT valid for 5 minutes |
| app password | An Authentik token of intent `app_password` that can stand in for a password for non-interactive logins; the smoke script uses one per fixture user |
| application (Authentik) | What the user sees on the dashboard; it needs exactly one provider. Its slug becomes part of the issuer |
| audience (`aud`) | The party a token is meant for; the backends require the value `tasks-api` |
| authorization code flow | The browser-based flow that ends with a one-time code the app trades for tokens; used with PKCE |
| azp (authorized party) | A claim naming the client the token was issued to; needed when `aud` lists several values |
| blueprint | A YAML file that describes Authentik objects; the worker applies it in one transaction and again on every change |
| claim | One statement inside a token, such as `sub` or `realm_access` |
| client credentials grant | A grant for machines without a user; Authentik uses it with a user name and an app password as the smoke grant |
| conformance script | The platform's black-box script that every backend must pass with `18 passed, 0 failed` |
| discovery document | The JSON file at `.well-known/openid-configuration` that lists an OpenID provider's addresses |
| flow, stage | Authentik's building blocks of sign-in: a flow is an ordered list of stages (identification, password, login ...) |
| grant type | The way a client gets a token: authorization code, refresh token, client credentials ... |
| group | A named set of users; here `tasks-admins` and `tasks-members`, which become the roles |
| issuer (`iss`) | The identity of the token's creator; here `http://localhost:9000/application/o/tasks-teams/` with the last slash |
| JWKS | JSON Web Key Set: the public keys that verify a token's signature |
| loopback redirect | A redirect to `http://127.0.0.1:<port>/callback` that a desktop app receives with a one-shot local server (RFC 8252) |
| MFA | Multi-factor authentication: a second proof besides the password, for example WebAuthn |
| offline_access | The scope that makes Authentik issue a refresh token |
| outpost | An Authentik component that proxies or serves other protocols (not used here) |
| parity | The state in which Authentik's tokens carry the same claims, in the same shape, as Keycloak's |
| PKCE | Proof Key for Code Exchange: the app proves it started the flow, which makes a stolen code useless |
| policy binding | The link that attaches a group, user or policy to an application or flow |
| property mapping, scope mapping | Authentik code that turns a user into claims; a scope mapping runs when the client requested its scope |
| provider (Authentik) | The protocol endpoint of an application; here one public OAuth2/OpenID provider |
| public client | An app that cannot keep a secret; it has no client secret and uses PKCE |
| realm (Keycloak) | Keycloak's private user directory with its own clients and settings |
| refresh token | A longer-lived credential that gets a new access token; here valid 8 hours |
| reputation policy | An Authentik policy that scores failed and successful logins to slow down attackers |
| reverse proxy | A server in front of an application that terminates HTTPS and forwards requests |
| role | What a user may do: `admin` or `member` here, carried in `realm_access.roles` |
| scope | A permission label an app asks for, such as `tasks:read` |
| signing key | The key pair Authentik signs tokens with; the Self-signed Certificate gives RS256 |
| smoke grant | The lab-only client_credentials path used by the conformance script; off in production |
| `sub` (subject) | The stable id of the user in the token; equal to `users.id` in the Tasks database |
| trusted proxy networks | The addresses from which Authentik believes `X-Forwarded-*` headers (`AUTHENTIK_LISTEN__TRUSTED_PROXY_CIDRS`) |
| worker (Authentik) | The container that runs background tasks and applies blueprints |
