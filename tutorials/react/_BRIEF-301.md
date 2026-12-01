# React 301 - Super Hero to Legendary

Audience: finished React 201 (hooks, TanStack Query, typed client, OIDC, forms, performance, accessibility, the task board) and ideally the [web-react capstone](../../capstones/web-react/README.md). Ten standalone lessons in three phases; numbering restarts at 01. Voice: trade-offs, failure modes, "when not to use", measurements to take (never invented numbers), ADR-style decisions and production checklists. Every lesson follows the template (outcomes, recap, predict-before-run, three-rung exercise with starter and solution, check yourself, common mistakes, best practice with source, summary) and adds "When not to use this", "Failure modes to review", "Measurements to take" and a production checklist.

## Delivery and honesty policy
Policy of 2026-11-23 (and the no-checks rule of 2026-12-01): nothing is installed, built, linted, served, scanned, audited or opened in a browser while authoring, and no verifier or packer was run. All lessons carry `verified: not yet run`, the verbatim draft notice under the H1 and status `written (not run)`. Expected outputs are derived by reading the code; error texts are "typical message" unless known exactly; no timing or size number is promised. There are no unit-test lessons or exercises in this track.

Edits are restricted to `tutorials/react`, `source/react/301-super-hero-to-legendary` and the 201 pack READMEs (the `_STATE` link). No art (`assets: []`), no secrets (every token, password and payload in lesson 09 is a labelled fake), no `package-lock.json`: `npm install` creates it. All text is UTF-8 without BOM.

## Sequence
| Phase | Lesson | Build / guided exercise | Time |
|---|---|---|---|
| phase-1-architecture-and-systems | [01. Feature slices and enforced boundaries](301-super-hero-to-legendary/phase-1-architecture-and-systems/01-feature-slices-and-boundaries.md) | slices, layers, generated ESLint boundary rules, ADR / register and fix a new `notes` slice | 70-85 min |
| phase-1-architecture-and-systems | [02. Design tokens and a shared component library](301-super-hero-to-legendary/phase-1-architecture-and-systems/02-design-tokens-and-components.md) | npm workspace: tokens to CSS, contrast checker, `Button`, `TextField`, themes / fix a failing `warning` colour | 80-95 min |
| phase-1-architecture-and-systems | [03. Accessibility at scale](301-super-hero-to-legendary/phase-1-architecture-and-systems/03-accessibility-at-scale.md) | `jsx-a11y`, dev-only `axe-core`, announcer, focus rule, manual checklist / fix three lint findings | 70-85 min |
| phase-1-architecture-and-systems | [04. Micro-frontends with Module Federation](301-super-hero-to-legendary/phase-1-architecture-and-systems/04-micro-frontends.md) | host and remote, shared singletons, failure boundary, ADR / wrap the remote in boundary and `Suspense` | 80-100 min |
| phase-2-performance-and-rendering | [05. React Compiler, memoization and transitions](301-super-hero-to-legendary/phase-2-performance-and-rendering/05-react-compiler-and-transitions.md) | compiled and uncompiled builds, `useTransition`, 2 by 2 observation table / fix a prop mutation | 75-95 min |
| phase-2-performance-and-rendering | [06. Virtualization, code splitting and bundle budgets](301-super-hero-to-legendary/phase-2-performance-and-rendering/06-virtualization-and-bundle-budgets.md) | 20,000 virtual rows, lazy report, manifest-based budget script / make the report lazy again | 70-90 min |
| phase-2-performance-and-rendering | [07. Server rendering, hydration and Server Components](301-super-hero-to-legendary/phase-2-performance-and-rendering/07-server-rendering-and-server-components.md) | Next.js App Router: Server Component, Server Action, streaming, `server-only` / fix a hydration mismatch | 85-105 min |
| phase-3-production | [08. Observability: errors, Web Vitals and traces](301-super-hero-to-legendary/phase-3-production/08-observability.md) | `report()`, root error callbacks, `web-vitals`, `traceparent`, stand-in collector / redaction and rate limit | 80-100 min |
| phase-3-production | [09. Security and the supply chain](301-super-hero-to-legendary/phase-3-production/09-security-and-supply-chain.md) | XSS demo, CSP and headers, token storage, `.npmrc`, `npm ci` workflow, Dependabot / sanitize the "sanitized" mode | 80-100 min |
| phase-3-production | [10. Upgrades and the production review](301-super-hero-to-legendary/phase-3-production/10-upgrades-and-production-review.md) | React 19 upgrade scan, review scan, review record (two sittings) / add a scan rule | 100-130 min |

## Version and API decisions
Core versions are those of `capstones/web-react/TDD.md` and React 201: Node 26.13.1, npm 11.20.0, React 19.3.1, Vite 8.3.8 with `@vitejs/plugin-react` 6.3.0, TypeScript 5.9.3, `@types/react` 19.3.0, `@types/react-dom` 19.3.0, `@types/node` 26.6.6. Every package below was read from the npm registry (`dist-tags`) on 2026-12-01 and is pinned exactly; these are **teaching versions**, not a claim that they are newest or advisory-free. The capstone itself pins react-router 8.5.2 (the registry showed 8.5.3 on this date); this level does not use react-router.

| Package | Version | Lesson | Note |
|---|---|---|---|
| eslint, @eslint/js | 9.39.5 | 01, 03, 05 | the `maintenance` dist-tag; `eslint-plugin-jsx-a11y` 6.10.2 declares peers only up to ESLint 9 (read from its package.json) |
| typescript-eslint | 8.74.0 | 01, 03, 05 | peer ranges not read; first thing to check |
| eslint-plugin-react-hooks | 7.1.1 | 01, 03, 05 | `configs.flat.recommended` (includes the compiler rules); peer range includes ESLint 10 |
| eslint-plugin-jsx-a11y | 6.10.2 | 03 | `flatConfigs.recommended` |
| globals | 17.14.0 | 01, 03, 05 | |
| axe-core | 4.14.1 | 03 | `axe.run(context, { runOnly: { type: 'tag', values } })` |
| @module-federation/vite | 1.25.1 | 04 | docs list Vite 5 to 8; config shape from the plugin README and the module-federation.io page |
| babel-plugin-react-compiler | 1.0.0 | 05 | stable tag `latest` |
| @rolldown/plugin-babel | 0.3.2 | 05 | peer: Vite ^8, `@babel/core` ^7.29.0 or ^8 |
| @babel/core, @types/babel__core | 7.29.16, 7.20.5 | 05 | Babel 7 chosen on purpose (the `@vitejs/plugin-react` README names Babel 7 types); Babel 8 (`latest` 8.1.4) not tried |
| @tanstack/react-virtual | 3.14.31 | 06 | `useVirtualizer` |
| next, server-only | 16.4.6, 0.0.1 | 07 | App Router; `connection()` from `next/server`; at or above the line releases that fix CVE-2025-55182 and later RSC advisories |
| web-vitals | 6.2.3 | 08 | `onCLS`, `onINP`, `onLCP`, type `Metric` |
| dompurify | 3.5.0 | 09 | `sanitize(dirty, { USE_PROFILES: { html: true } })` |
| actions/checkout, actions/setup-node | @v7 | 09 | major tags read from GitHub releases; pin hashes in production |

API facts checked in documentation: React Compiler installation for Vite (`reactCompilerPreset`, `compilationMode: 'annotation'`, `"use no memo"`) on react.dev and the `@vitejs/plugin-react` README; `createRoot` options `onCaughtError`, `onUncaughtError`, `onRecoverableError` on react.dev; React Router's RSC page states that RSC support is experimental (read 2026-12-01), which is why lesson 07 uses Next.js; Next.js Server and Client Components and Mutating Data guides (Server Functions are public POST endpoints); the React Server Components security post of 2025-12-03; the React 19 upgrade guide for the removed APIs and the codemod commands; `npm audit signatures` in the npm 11 documentation; OpenTelemetry's browser page says client instrumentation is experimental, so lesson 08 builds a small reporter and a hand-made `traceparent` instead.

Added in the review pass of 2026-12-01 (documentation only): the `@vitejs/plugin-react` README also documents an experimental `compiler` option (an Oxc port of the compiler that needs `oxc-transform-react`); lesson 05 deliberately uses the Babel route (`reactCompilerPreset` with `@rolldown/plugin-babel`). The current Next.js caching guide says new apps made with `create-next-app` have Cache Components on (`cacheComponents: true`, `'use cache'`); lesson 07's hand-written `next.config.ts` leaves it off (the previous model, where `await connection()` opts a page into per-request rendering) and says so. A per-request CSP nonce in Next.js 16 lives in `proxy.ts` (formerly `middleware.ts`) and forces dynamic rendering; lesson 09 teaches CSP on a Vite preview server and links the Next.js guide. Focus rings use `light-dark()` so the 3:1 non-text contrast holds in both colour schemes.

Known uncertainties for the first real run (also in `_STATE-301.md`): the exact Module Federation config shape with Vite 8.3.8 and plugin-react 6.3.0; `reactCompilerPreset` with `@rolldown/plugin-babel` 0.3.2; the `no-restricted-imports` gitignore-style patterns for `@/features/*/*`; whether Next.js 16.4.6 accepts React 19.3.1 and rewrites `tsconfig.json` as described; Vite manifest keys read by `check-budget.mjs`; typed `Connect` export in Vite 8 (`vite.config.ts`, lesson 08); the exact CSP console wording per browser; the exact hand-derived output of `scan.mjs`.

## Tier 1 sources checked
- [react.dev: React Compiler, Installation](https://react.dev/learn/react-compiler/installation) and [Incremental Adoption](https://react.dev/learn/react-compiler/incremental-adoption)
- [react.dev: createRoot](https://react.dev/reference/react-dom/client/createRoot), [useTransition](https://react.dev/reference/react/useTransition), [Server Components](https://react.dev/reference/rsc/server-components), [Server Functions](https://react.dev/reference/rsc/server-functions)
- [react.dev: Critical Security Vulnerability in React Server Components](https://react.dev/blog/2025/12/03/critical-security-vulnerability-in-react-server-components)
- [react.dev: React 19 Upgrade Guide](https://react.dev/blog/2024/04/25/react-19-upgrade-guide)
- [@vitejs/plugin-react README](https://github.com/vitejs/vite-plugin-react/tree/main/packages/plugin-react) and [vite.dev: Backend integration (manifest)](https://vite.dev/guide/backend-integration.html)
- [eslint-plugin-react-hooks README](https://github.com/facebook/react/tree/main/packages/eslint-plugin-react-hooks), [ESLint: no-restricted-imports](https://eslint.org/docs/latest/rules/no-restricted-imports)
- [Module Federation: Vite integration](https://module-federation.io/integrations/build-tool/vite)
- [Next.js: Installation](https://nextjs.org/docs/app/getting-started/installation), [Server and Client Components](https://nextjs.org/docs/app/getting-started/server-and-client-components), [Mutating Data](https://nextjs.org/docs/app/getting-started/mutating-data)
- [React Router: React Server Components](https://reactrouter.com/how-to/react-server-components) (experimental, read 2026-12-01)
- [web.dev: Web Vitals](https://web.dev/articles/vitals) and [Incorporate performance budgets into your build process](https://web.dev/articles/incorporate-performance-budgets-into-your-build-tools); [web-vitals README](https://github.com/GoogleChrome/web-vitals)
- [W3C Trace Context](https://www.w3.org/TR/trace-context/); [OpenTelemetry JS in the browser](https://opentelemetry.io/docs/languages/js/getting-started/browser/)
- [W3C WCAG 2.2](https://www.w3.org/TR/WCAG22/), [Understanding SC 1.4.3 Contrast (Minimum)](https://www.w3.org/WAI/WCAG22/Understanding/contrast-minimum.html), [WAI: evaluation tools and easy checks](https://www.w3.org/WAI/test-evaluate/)
- [MDN: Content Security Policy](https://developer.mozilla.org/en-US/docs/Web/HTTP/Guides/CSP)
- [OWASP: XSS Prevention Cheat Sheet](https://cheatsheetseries.owasp.org/cheatsheets/Cross_Site_Scripting_Prevention_Cheat_Sheet.html) and [NPM Security Cheat Sheet](https://cheatsheetseries.owasp.org/cheatsheets/NPM_Security_Cheat_Sheet.html)
- [npm docs: workspaces](https://docs.npmjs.com/cli/using-npm/workspaces) and [npm audit](https://docs.npmjs.com/cli/v11/commands/npm-audit)
- [TanStack Virtual](https://tanstack.com/virtual/latest)

## Scope boundary
[capstones/web-react](../../capstones/web-react/README.md) owns the full Task/Teams client (Keycloak sign-in, generated API client, screens, nginx and CSP in chapter 05). Lessons 04, 08 and 09 point there instead of duplicating it; lesson 10's Step 7 table is the review tool to use against that capstone. This level's labs are small standalone projects (a slice app, a workspace, a host and a remote, a Next.js app, a scanner); do not combine their manifests with the capstone's. Lesson 07's Next.js app is a separate application from the capstone's React Router SPA on purpose.
