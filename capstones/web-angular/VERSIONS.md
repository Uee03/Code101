# Versions and where each pin comes from

Every version below is pinned in `package.json`, `Dockerfile` or `docker-compose.yml`. Use these exact versions; the chapters were written against them (checked 2026-11-23).

| Tool/library | Pin and official source |
|---|---|
| Angular, CLI, build, compiler | 22.3.0. Node `^26.0.0`, TypeScript `>=6.0.0 <6.1.0` and RxJS `^7.4.0` are accepted: https://angular.dev/reference/versions. Local setup: https://angular.dev/tools/cli/setup-local |
| Angular architecture | Standalone components, OnPush, functional interceptors; zoneless is the default since v21: https://angular.dev/style-guide, https://angular.dev/guide/zoneless, https://angular.dev/guide/http/interceptors |
| Node / npm | 26.13.1 / 11.20.0: https://nodejs.org/en/download. `npm ci` installs exactly what the lockfile says: https://docs.npmjs.com/cli/v11/commands/npm-ci |
| TypeScript | 6.0.3: https://github.com/microsoft/TypeScript |
| RxJS | 7.8.2: https://github.com/reactivex/rxjs |
| tslib | 2.8.1: https://github.com/Microsoft/tslib |
| ng-openapi-gen | 1.1.0; generates 27 operations and 33 models from the OpenAPI 3.1.1 contract: https://github.com/cyclosproject/ng-openapi-gen |
| angular-oauth2-oidc | 22.0.2 (peer Angular >=22). The chapters call `initCodeFlow`, `tryLoginCodeFlow`, `refreshToken` and `logOut`; the protected `createLoginUrl` is never called directly: https://github.com/manfredsteyer/angular-oauth2-oidc/tree/22.0.2 |
| tsx | 4.23.15 (Node >=18), runs the smoke scripts: https://github.com/privatenumber/tsx |
| Node builder image | `node:26-alpine`: https://hub.docker.com/_/node |
| nginx runtime image | `nginxinc/nginx-unprivileged:1.30-alpine` (runs as user 101). Docker Hub marks this repository archived and points to `nginx/nginx-unprivileged`; see TDD section 12.1 item 2: https://hub.docker.com/r/nginxinc/nginx-unprivileged |

The Python, Postgres and Keycloak pins (`python:3.14.10-slim-trixie`, `postgres:17-alpine`, `quay.io/keycloak/keycloak:26.8.2`) are copied unchanged from the final phase of the Python backend capstone.
