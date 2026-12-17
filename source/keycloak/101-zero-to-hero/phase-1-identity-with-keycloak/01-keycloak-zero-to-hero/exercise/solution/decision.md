# Decision: one public client for all Tasks and Teams apps, or one per kind of app?

Exercise rung 3 (stretch): one possible answer. Another answer with good reasons is just as valid.

## Context
The web apps need two localhost callback addresses, the phone app a private-scheme address and the desktop app a loopback address with any port. The backend gets `tasks-api` from the audience mapper of the client scope `tasks-api-audience`, not from the client ID of the app, so the client ID of an app does not matter to the backends.

## Options
1. One public client for all apps (for example `tasks-clients`).
2. One public client per kind of app (web, mobile, desktop), as this lesson built.

## Decision
Keep one client per kind of app. Each client lists only its own redirect URIs, so the loose loopback entry of the desktop app does not widen the web client. Because the audience does not depend on the client ID, splitting costs the backends nothing.

## Consequences
Benefit: a mistake or a leak in one redirect list affects one kind of app, and each client can get its own scopes and token lifetime. Cost: more objects to create and keep in sync (three clients instead of one, each with scopes and role scope mappings).
