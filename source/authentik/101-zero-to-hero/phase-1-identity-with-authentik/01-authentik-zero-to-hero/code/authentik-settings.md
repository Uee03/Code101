# Authentik settings for Tasks and Teams (local practice)

Instance: `http://localhost:9000`, project `code101-authentik`, authentik 2026.8.7.
Always open it as `localhost`, never `127.0.0.1`: the issuer is built from the address you used.

## Groups and users
| Group | Members | Role claim |
|---|---|---|
| tasks-admins | alice | admin |
| tasks-members | bob, carol | member |

Users are internal users with a throwaway password that you choose. Never reuse a real password.

## Scope mappings (Customization, Property Mappings)
| Name | Scope name | Expression |
|---|---|---|
| Tasks scope tasks:read | tasks:read | `return {}` |
| Tasks scope tasks:write | tasks:write | `return {}` |
| Tasks scope tasks:admin | tasks:admin | `return {}` |
| Tasks scope roles | roles | the file `roles-scope-mapping.txt` |

## Application
| Setting | Value |
|---|---|
| Name | Tasks and Teams |
| Slug | tasks-teams |
| Policy engine mode | any |
| Bound groups | tasks-admins, tasks-members |

## OAuth2/OpenID provider
| Setting | Value |
|---|---|
| Name | Tasks and Teams provider |
| Authorization flow | default-provider-authorization-implicit-consent |
| Invalidation flow | default-provider-invalidation-flow |
| Client type | Public (no client secret) |
| Client ID | tasks-clients |
| Signing key | authentik Self-signed Certificate |
| Grant types | authorization code, refresh token |
| Access token validity | minutes=5 |
| Refresh token validity | hours=8 |
| Subject mode | Based on user UUID |
| Include claims in id_token | on |
| Issuer mode | each provider has a different issuer (default) |
| Scopes | openid, profile, email, offline_access, roles, tasks:read, tasks:write, tasks:admin |

## Redirect URIs of the provider
| Matching | Type | URI | Used by |
|---|---|---|---|
| Strict | Authorization | http://localhost:4200/auth/callback | Angular client |
| Strict | Authorization | http://localhost:5173/auth/callback | React client |
| Strict | Authorization | com.code101.tasks:/oauth2redirect | Flutter clients |
| Regex | Authorization | http://127\.0\.0\.1:\d+/callback | C and C++ desktop clients (any port) |
| Strict | Post Logout | http://localhost:4200/login | Angular client |
| Strict | Post Logout | http://localhost:5173/login | React client |
| Strict | Post Logout | com.code101.tasks:/logout | Flutter clients |
