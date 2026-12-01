# Angular 301 state

Last updated: 2026-12-01. **10 lessons written (not run), three phases.**

No Angular CLI, npm, Node script, browser, server, `curl`, Docker or check script was executed, and the static check (`verify_labs.py --static`) and `build_packs.py` were **not** run (latest user rule). Official documentation and the npm registry were read, and expected outputs were derived from the source. Every lesson carries the mandatory draft notice and `verified: not yet run`. Angular 101 and 201 state is unchanged ([_STATE-101.md](_STATE-101.md), [_STATE-201.md](_STATE-201.md)); only the `_STATE` reference inside the 201 pack READMEs was updated.

| Lesson | Phase | Status |
|---|---|---|
| [01. Feature slices, boundaries and workspace libraries](301-super-hero-to-legendary/phase-1-architecture-and-performance/01-feature-slices-and-boundaries.md) | phase-1-architecture-and-performance | written (not run) |
| [02. A design system with tokens and themes](301-super-hero-to-legendary/phase-1-architecture-and-performance/02-design-system-and-tokens.md) | phase-1-architecture-and-performance | written (not run) |
| [03. Performance: zoneless, OnPush, @defer, budgets and Core Web Vitals](301-super-hero-to-legendary/phase-1-architecture-and-performance/03-performance-zoneless-defer-and-vitals.md) | phase-1-architecture-and-performance | written (not run) |
| [04. SSR, hydration, incremental hydration and render modes](301-super-hero-to-legendary/phase-2-rendering-and-delivery/04-ssr-hydration-and-render-modes.md) | phase-2-rendering-and-delivery | written (not run) |
| [05. Accessibility at scale](301-super-hero-to-legendary/phase-2-rendering-and-delivery/05-accessibility-at-scale.md) | phase-2-rendering-and-delivery | written (not run) |
| [06. Micro frontends with Native Federation](301-super-hero-to-legendary/phase-2-rendering-and-delivery/06-micro-frontends-with-native-federation.md) | phase-2-rendering-and-delivery | written (not run) |
| [07. Observability](301-super-hero-to-legendary/phase-3-production/07-observability.md) | phase-3-production | written (not run) |
| [08. Security: CSP, Trusted Types, token handling and the supply chain](301-super-hero-to-legendary/phase-3-production/08-security-csp-trusted-types-and-supply-chain.md) | phase-3-production | written (not run) |
| [09. Upgrade strategy](301-super-hero-to-legendary/phase-3-production/09-upgrade-strategy-and-schematics.md) | phase-3-production | written (not run) |
| [10. The production review](301-super-hero-to-legendary/phase-3-production/10-production-review.md) | phase-3-production | written (not run) |

Phase packs with a `PACK-README.md`: phases 1 to 3 (`source/angular/301-super-hero-to-legendary/`). Each lesson folder has `code/`, `exercise/starter`, `exercise/solution` (overlay files) and `verify.json`. Lessons and files were written by reading; every code line shown in a lesson was copied from the file in `code/`, but nothing compared them mechanically.

## What a first real run must check (in this order)
1. **Lesson 01:** `npm install`, then `npm run check:boundaries` (expect `Checked 20 files in 7 libraries: 0 violations.`), `npm run build`. Check that the dynamic `import('@tasks/feature-board')` through a path alias builds a lazy chunk, that `override` on a class implementing an abstract class compiles under `noImplicitOverride`, and that the starter overlay fails the check with the quoted message.
2. **Lesson 02:** build; in a browser check `light-dark()` inside custom properties follows `data-theme` and the system setting; `button[dsButton]` host styles and `:host(:disabled)`; `DOCUMENT` imported from `@angular/core`.
3. **Lesson 03:** build and read the real initial size: the 300 kB and 500 kB budgets in `angular.json` are **placeholders** and may warn; replace them from the baseline and update the lesson text. Check `@defer (on viewport; prefetch on idle)` of a component imported in the same file, the dev-server proxy (`proxyConfig`), the `web-vitals` 6.2.3 API (`onCLS`, `onINP`, `onLCP`, `Metric` fields `navigationType`, `rating`), and `navigator.sendBeacon` with a JSON Blob.
4. **Lesson 04:** the highest-risk code of phase 2. Confirm the names in `@angular/ssr/node` and the generated shape of `server.ts`, `BootstrapContext` in `main.server.ts`, the `angular.json` options (`server`, `outputMode`, `ssr.entry`, `security.allowedHosts`), that relative `HttpClient` URLs resolve on the server (the default `fetch` backend; no `withFetch()`), that prerendering `/` (with `afterNextRender`) succeeds, the `curl` expectations (task title present in `/tasks` and absent in `/settings`, a 3xx for the `**` redirect, a 400 for a foreign `Host`), event replay and `hydrate on interaction`, and `import.meta.dirname` with `types: ["node"]`.
5. **Lesson 05:** `<dialog>` `showModal()` with `autofocus` in projected content, focus return, `provideAppInitializer` plus `takeUntilDestroyed(inject(DestroyRef))`, `afterNextRender` with an explicit injector, `import('axe-core')` default export typing under `module: preserve`, the skip link with `<base href>` (and that `z-index: 1` keeps it above the sticky header).
6. **Lesson 06:** the most uncertain lesson. The federation files were hand-written from the adapter documentation: compare with `ng g @angular-architects/native-federation:init` output (builder option names, `tsconfig.federation.json`, `port: 0` plus `serve-original` ports, `polyfills: ["es-module-shims"]`, assets for `federation.manifest.json`, `fromPackageJson()` without arguments since 22.3.0). The shell now threads the `NativeFederationResult` through `bootstrap(federation)`, `appConfig(federation)` and `routes(federation)`: check that `loadRemoteModule<T>` is typed as in the docs, that a stopped remote only fails the route (not `initFederation`), and the CORS behaviour between ports 4200 and 4201.
7. **Lesson 07:** the collector output lines (span `"status":0` for success, `2` for errors), `console[level]` typing, the trace JSON shape accepted by a real OpenTelemetry Collector (`/v1/traces`), `hidden` source maps (no `sourceMappingURL` comment, `.map` files present), and that `GlobalErrorHandler` receives errors from event listeners.
8. **Lesson 08:** `inlineCritical: false` nested under `optimization.styles`, that the production `index.html` has no inline script and keeps `ngCspNonce`, the CSP/Trusted Types behaviour in a Chromium browser (no violation on load; **Trust it** blocked, with the real console text), `serve.options.headers`, and `npm run check:deps` printing 11 dependencies.
9. **Lesson 09:** `ng update --migrate-only --from=1.0.0 --to=2.0.0` against a `file:` linked package, the collection `$schema` path, the `factory` `path#export` form with a CommonJS file, and the real log lines (the lesson shows only its own two).
10. **Lesson 10:** `npm run gate` totals (12 passed, 1 skipped on `code/`; 10 passed, 2 failed, 1 skipped on the starter) and column alignment of the printed table.
After a real run, set `verified:` to the real date in every lesson, remove the draft notice (`python scripts\add_draft_notice.py --remove`), replace the budget placeholders in lesson 03 and 10, and update this file.

## Known uncertainties (not facts)
- Package versions are exact-pinned teaching versions read from the registry on 2026-12-01 (the exact 22.3.0, 6.2.3, 4.14.1, 5.3.0, 2.8.4 releases exist); transitive resolution, peer ranges and advisories were not checked.
- Lesson 04: the exact wording of the dev-mode hydration console message and of the HTTP-redirect status (302 is typical). Whether the prerender step of `ng build` copes with the lazy `Home` route was not run.
- Lesson 06: whether a plain `ng serve` of the remote sends CORS headers that let the shell load it from another port (the Vite default allows `localhost` origins); whether the default skip list keeps `es-module-shims` out of `fromPackageJson()`; whether `ng serve` re-reads `federation.config.mjs` after an edit.
- Lessons 05 and 08: the exact browser console texts of Trusted Types and CSP violations are labelled "typical". Lesson 08: whether Vite's dev client works with `require-trusted-types-for 'script'` in `ng serve` (the Angular security guide documents the `headers` option for it).
- WCAG criteria and Core Web Vitals thresholds quoted in lessons 02, 03 and 05 come from the W3C and web.dev pages. The lesson 02 palette contrast was only hand-checked with the WCAG formula (white or near-black text on each tone is above 4.5:1; the light border is above 3:1): re-check with a tool.
- Lesson 09's migration uses regular expressions; limits are documented in the lesson.
- Source/lesson fidelity of the files of lessons 01 to 10 was compared by reading only (no tool was run, as the user instructed); a later `verify_labs.py --static` run is the mechanical check.

## Review pass 2026-12-01 (reading and documentation only)
Fixed in this pass: deprecated `withFetch()` removed (lessons 04, 07, 08); lesson 06 rewritten to the documented DI-threaded `loadRemoteModule`; transfer-cache and `allowedHosts` descriptions corrected; OTLP success status is now unset (0); skip link `z-index`; hand-checked light border token; exercise starters are now shown in the lessons; several expected results, exercise ramps and Windows PowerShell commands corrected. The number of fixes per category is in the review report, not in this file.

## Open items
- Persona walk-through (senior learner) not yet done for Angular 301.
- No capstone chapter links back to this level yet; lesson 10's checklist is meant to be used on `capstones/web-angular`.
- `docs/CURRICULUM.md`, `CONTEXT.md` and the root README still list Angular as having no 301 level (not edited here).
