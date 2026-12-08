# React glossary

| Term | First lesson | Meaning |
|---|---|---|
| Node / npm | 101.01 | Node runs JavaScript outside the browser; npm downloads packages into your project |
| Vite / dev server | 101.01 | The tool that serves your project while you work, converts TypeScript and JSX and refreshes the page when you save |
| `package.json` | 101.01 | The project's manifest: its name, its scripts and the packages it needs |
| Component | 101.02 | A function that returns JSX; name starts with a capital letter |
| JSX | 101.02 | HTML-like syntax inside TypeScript, turned into function calls by Vite |
| Props | 101.03 | Inputs a parent passes to a component |
| key | 101.03 | Stable unique value that identifies a list item |
| State | 101.04 | Memory a component keeps between draws (`useState`) |
| Controlled input | 101.05 | An input whose value comes from state |
| Effect | 101.06 | Code React runs after drawing to sync with the outside world (`useEffect`) |
| Dependency array | 101.06 | List of values that decide when an effect runs again |
| Router / Outlet | 101.07 | Maps addresses to components; Outlet is where the child route appears |
| Lifting state up | 101.08 | Moving state to the closest common parent |
| Context | 101.08 | A shared value any component below a provider can read |
| TanStack Query | 101.09 | Library that fetches, caches and refreshes server data |
| Custom hook | 101.11 | Your own `use...` function that shares logic, not data |
| Reducer | 201.01 | Pure function `(state, action) => newState` used with `useReducer` |
| Ref | 201.01 | Mutable box (`useRef`) that does not cause a redraw |
| memo / useMemo / useCallback | 201.01 | Tools that keep references stable so redraws can be skipped |
| Server state | 201.02 | Data owned by a server and cached in the client |
| Invalidation | 201.02 | Marking cached data stale so it is refetched |
| Optimistic update | 201.02 | Showing the expected result first and rolling back on failure |
| Zustand store / selector | 201.03 | Small external store; a selector picks the value a component reads |
| OpenAPI contract | 201.04 | Machine-readable description of the API |
| Problem details | 201.05 | RFC 9457 `application/problem+json` error body |
| Error boundary | 201.05 | Class component that shows a fallback when a child throws while rendering |
| OIDC / PKCE | 201.06 | Sign-in standard; PKCE protects the code with a one-time verifier |
| Public client | 201.06 | An app that cannot keep a secret (a browser app) |
| Single-flight refresh | 201.06 | All callers share one token refresh request |
| Error summary | 201.07 | List of form problems that takes focus after a failed submit |
| Idempotency key | 201.07 | Header value that makes a retried create return the first result |
| Render vs commit | 201.08 | Render: React calls your component; commit: React applies the difference to the page |
| Profiler | 201.08 | React DevTools tab and `<Profiler onRender>` that report how long components took to draw |
| Code splitting / lazy | 201.08 | `lazy(() => import(...))` makes a separate file that loads when first drawn |
| Suspense / use | 201.08 | A boundary that shows a fallback while a child waits; `use(promise)` reads a cached promise while drawing |
| useDeferredValue | 201.08 | A copy of a value that lags behind so urgent updates (typing) stay fast |
| Skip link / landmark | 201.09 | First link that jumps past the menu; `header`, `nav`, `main` regions screen readers can jump to |
| Live region | 201.09 | An element (`role="status"` or `alert`) whose text changes are announced; it must exist before the message |
| Focus management | 201.09 | Moving keyboard focus on purpose after navigation, a move or a delete |
| Native dialog | 201.09 | `<dialog>` with `showModal()`: focus trap, Esc and inert background built in |
| Accessible name | 201.09 | The text assistive technology reads for a control (label, `aria-label`) |
| Infinite query | 201.10 | `useInfiniteQuery`: pages joined by `nextCursor`, loaded with "Load more" |
| If-Match / 412 | 201.10 | Request header with the version being changed; the server answers 412 when it is stale |
| Feature slice | Web 301.07 | A folder that owns one feature end to end and is used only through its `index.ts` |
| Public API (of a module) | Web 301.07 | The names a module exports on purpose; everything else is private |
| Barrel file | Web 301.07 | An `index.ts` that re-exports names from other files; keep it small and explicit |
| Boundary lint | Web 301.07 | An ESLint rule (`no-restricted-imports`) that makes a forbidden import fail the build |
| npm workspace | Web 301.05 | Several packages in one repository, installed once and linked to each other (`"workspaces"`) |
| Package `exports` map | Web 301.03 | The `exports` field of `package.json`: the only paths another package may import |
| Peer dependency | Web 301.05 | A dependency the library expects the app to provide (for example React), so there is one copy |
| Design token | Web 301.04 | A named design decision (colour, space, size) stored as data and turned into CSS variables |
| Contrast ratio | Web 301.04 | WCAG number comparing text and background brightness: at least 4.5 for normal text, 3 for borders and focus rings |
| Dependency confusion | Web 301.13 | Installing a public package with the same name as an internal one |
| Layered checks | Web 301.11 | Types, lint, a runtime audit and manual checks, each catching what the others miss |
| axe-core | Web 301.11 | A library that audits the rendered page against WCAG rules and lists violations |
| Visually hidden | Web 301.11 | CSS that hides text from the screen but keeps it for assistive technology |
| Micro-frontend | Web 301.15 | A part of a page built and deployed by another team and loaded at run time |
| Module Federation (host, remote) | Web 301.15 | A way to load separately built code at run time; the host loads what a remote exposes |
| Shared singleton | Web 301.15 | A dependency forced to exist once across host and remotes (React must be one) |
| React Compiler | Web 301.09 | A build-time tool that adds memoization to components that follow the Rules of React |
| Transition | Web 301.09 | A low-priority update (`startTransition`, `useTransition`) that can be interrupted by urgent work |
| Virtualization | Web 301.08 | Rendering only the rows that are visible (plus a few extra) of a long list |
| Initial vs lazy JavaScript | Web 301.08 | Initial: needed before the page works; lazy: loaded later through `import()` |
| Bundle budget | Web 301.08 | A size limit enforced by a command that fails the build |
| Server-side rendering (SSR) | Web 301.10 | Rendering components to HTML on a server so the first paint has content |
| Hydration | Web 301.10 | React attaching handlers to server HTML and checking that its own render matches |
| Server Component | Web 301.10 | A component that runs only on the server; its code is not sent to the browser |
| `'use client'` | Web 301.10 | Directive that marks the edge of the browser's module graph |
| Server Function / Server Action | Web 301.10 | An async function marked `'use server'` that the browser can call; a public endpoint |
| Streaming | Web 301.10 | Sending HTML in pieces as `Suspense` parts become ready |
| Core Web Vitals (LCP, INP, CLS) | Web 301.12 | Field metrics for loading, responsiveness and visual stability |
| Field vs lab data | Web 301.12 | Field: measured on real users; lab: one controlled run |
| `traceparent` | Web 301.12 | W3C Trace Context header that carries a trace id from the browser to the servers |
| Sampling / rate limit | Web 301.12 | Sending only a share of events, and a maximum per minute, to control cost and storms |
| XSS | Web 301.13 | Cross-site scripting: attacker script running inside your page |
| Sanitizing | Web 301.13 | Removing dangerous parts from HTML before inserting it (for example with DOMPurify) |
| Content Security Policy (CSP) | Web 301.13 | A header that tells the browser which sources of scripts and other resources are allowed |
| BFF (backend for frontend) | Web 301.13 | A small server that holds tokens and gives the browser an HttpOnly cookie |
| Nonce (CSP) | Web 301.13 | A random value, new for every response, put in the CSP header and in a script tag so that exactly that inline script may run |
| Trusted Types | Web 301.13 | A browser feature that lets dangerous sinks such as `innerHTML` accept only values made by a policy you wrote |
| Lockfile / `npm ci` | Web 301.13 | The file that fixes the whole dependency tree, and the command that installs exactly it |
| Provenance | Web 301.13 | A signed statement of which source and build produced a package (`npm audit signatures`) |
| Codemod | Web 301.16 | A script that rewrites code automatically, for example for a React major upgrade |
| Review record | Web 301.16 | A written go or no-go decision with findings, accepted risks, owners and a rollback plan |
