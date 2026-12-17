# Keycloak glossary

| Term | Plain meaning | First lesson |
|---|---|---|
| Identity provider (IdP) | A program that signs people in and issues tokens, such as Keycloak or Authentik | 01 |
| Keycloak | An open-source identity provider built around realms, clients and roles; the one the Tasks and Teams capstones use | 01 |
| Authentik | The other identity provider of the course, built around flows and stages; the comparison in Step 1 | 01 |
| Realm | A separate world of users, roles and clients; nothing is shared between realms. `master` only manages Keycloak; ours is `tasksteams` | 01 |
| Master realm | The realm that exists from the first start and holds the administrators; never put applications or users in it | 01 |
| Bootstrap admin | The temporary administrator that `KC_BOOTSTRAP_ADMIN_USERNAME` and `KC_BOOTSTRAP_ADMIN_PASSWORD` create at the first start; replace it with a named admin | 01 |
| Admin console | The web interface at `/admin` where you manage realms, clients, scopes, roles and users | 01 |
| Account console | The page of a realm where a user manages their own profile and password (`/realms/<realm>/account`) | 01 |
| User | A person who can sign in to a realm | 01 |
| Realm role | A name assigned to users that says what the user is, such as `admin` or `member` | 01 |
| Client | An application registered in a realm, such as `tasks-web` | 01 |
| Public client | An app that cannot keep a secret (browser, phone, desktop), so it has no client secret and uses PKCE; in the console Client authentication is Off | 01 |
| Confidential client | An app that keeps a client secret on a server; in the console Client authentication is On | 01 |
| Resource server | The API that checks tokens; here `tasks-api`, a client with no flows that only serves as an audience | 01 |
| Bearer-only | The old client switch for a resource server; deprecated and gone from the console, replaced by a client without flows | 01 |
| Client scope | A bundle of protocol mappers and role scope mappings with a name an app can request in the `scope` parameter | 01 |
| Default client scope | A client scope that is always applied to a client's tokens, whatever the `scope` parameter says | 01 |
| Optional client scope | A client scope that is applied only when the app requests it with the `scope` parameter | 01 |
| Include in token scope | The client scope switch that puts the scope's name into the token's `scope` claim | 01 |
| Protocol mapper | A rule that copies one fact into a token, such as the realm roles or a fixed audience | 01 |
| Audience mapper | The protocol mapper that adds a fixed client ID to the `aud` claim | 01 |
| Audience (`aud`) | Who a token is meant for; an API rejects tokens whose `aud` lacks its own name | 01 |
| Role scope mapping | The list of roles a client or client scope may put into a token | 01 |
| Full scope allowed | The deprecated client switch that lets a token carry all roles of the user; switch it off and map roles explicitly | 01 |
| Evaluate | The client scopes sub-tab that shows the token Keycloak would issue for a chosen user | 01 |
| Claim | One fact in a token, such as `realm_access` or `aud` | 01 |
| Scope | A permission label an app asks for, such as `tasks:read` | 01 |
| PKCE | Proof Key for Code Exchange (RFC 7636): the app sends a hash of a secret first and the secret last; `S256` names the SHA-256 method | 01 |
| PKCE Method | The client setting that makes Keycloak require PKCE with `S256` (blank means optional) | 01 |
| Redirect URI | The only addresses Keycloak may send the user back to after sign-in; matched exactly, with a wildcard only at the end | 01 |
| Web origin | A browser origin allowed to call the token endpoint (CORS) | 01 |
| Loopback address | `127.0.0.1`, the address that always means "this computer"; desktop apps use it for the sign-in return (RFC 8252) | 01 |
| Issuer (`iss`) | The name of the server that signed a token; for Keycloak the realm address built from `KC_HOSTNAME`; backends compare it character for character | 01 |
| Discovery document | The JSON file at `.well-known/openid-configuration` that lists all addresses of an OpenID Connect server | 01 |
| JWKS | JSON Web Key Set: the public keys that verify token signatures (`.../protocol/openid-connect/certs`) | 01 |
| Hostname | The public address Keycloak writes into tokens and links; it must be set explicitly in production mode (`KC_HOSTNAME`) | 01 |
| Backchannel | The direct server-to-server endpoints (token, keys); with `KC_HOSTNAME_BACKCHANNEL_DYNAMIC` they follow the request address while the issuer stays public | 01 |
| `start` and `start-dev` | Production mode and development mode of Keycloak; `start-dev` has insecure defaults and uses a development database | 01 |
| Management port | Port 9000 of Keycloak, which serves `/health/ready`; not published in the lab | 01 |
| Healthcheck | A command Docker repeats to ask whether a container is ready | 01 |
| Named volume | Storage managed by Docker that survives container removal; `down -v` deletes it | 01 |
| Compose project | A named group of containers, networks and volumes (`-p code101-keycloak`) removed together | 01 |
| `.env` / `.env.example` | The file with the real values (never committed) and the safe template | 01 |
| Realm export | A JSON file that describes a realm; the command line export (`kc.sh export`) suits moving a realm, the console's partial export does not | 01 |
| Partial export | The admin console export of realm settings with chosen resources; users are not included and secrets are masked | 01 |
| Brute force detection | The realm feature that locks a user temporarily after repeated failed sign-ins; off by default | 01 |
| Refresh token rotation | Each refresh token works once (the realm switch Revoke Refresh Token); a replay is rejected | 01 |
| Access token | The signed JWT a client sends to an API as a bearer token | 01 |
| Pinned version | A fixed tag such as `26.8.2` instead of a moving one, so upgrades happen when you decide | 01 |
