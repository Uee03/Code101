# Decision: one provider for all Tasks and Teams clients, or one per client?

Exercise rung 3 (stretch): one possible answer. Another answer with good reasons is just as valid.

## Context
All clients sign in the same people with the same scopes and roles, and the backends accept exactly one audience value (`TOKEN_AUDIENCE`). Authentik puts the client ID of the provider into `aud`, so every extra client ID is another audience a backend would have to learn.

## Options
1. One provider and one client ID for all clients (what this lesson built).
2. One provider per kind of client (web, mobile, desktop), each with its own client ID.

## Decision
Keep one provider while the clients are equally trusted and the backends accept one audience. Redirect URIs already separate the clients from each other, and all of them are public clients without a secret. Split the provider when one kind of client needs different token lifetimes or a different set of scopes.

## Consequences
Benefit: one place to change scopes and lifetimes, and no backend code change. Cost: a web client and a desktop client cannot have different token lifetimes, and one too-wide redirect URI entry weakens every client.
