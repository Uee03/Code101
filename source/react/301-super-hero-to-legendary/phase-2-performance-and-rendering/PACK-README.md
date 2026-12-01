# React 301, Phase 2: Performance and rendering

Source pack for lessons 05 to 07. **Status: written, not yet run.** Prepared by reading the code and the official documentation; nothing has been installed, built, profiled or opened in a browser (see `tutorials/react/_STATE-301.md`). If something behaves differently from the lesson, trust what you see and report it.

| Folder | Lesson | You build |
|---|---|---|
| `05-react-compiler-and-transitions` | React Compiler, memoization and transitions | A 2000-row slow list, a counter, `useTransition`, builds with and without the compiler (`--mode nocompiler`) |
| `06-virtualization-and-bundle-budgets` | Virtualization, code splitting and bundle budgets | 20,000 rows with `@tanstack/react-virtual`, a lazy report chunk, `check-budget.mjs` reading Vite's manifest |
| `07-server-rendering-and-server-components` | Server rendering, hydration and Server Components | A Next.js 16 App Router app: Server Component, Server Action, streamed `Suspense`, `server-only` data layer, hydration fix |

Each lesson folder has `code/` (finished project; **no `package-lock.json`**, no `node_modules`, no `.next`: `npm install` creates the lockfile), `exercise/starter/` and `exercise/solution/` (**overlay files**: copy them over the same paths in your project) and `verify.json` (for a later run). Lessons 05 and 06 are Vite projects (`npm run dev` on 5173); lesson 07 is a Next.js project (`npm run dev` on 3000); **lesson 07 is the only one that is not a Vite app** and Next.js may rewrite `tsconfig.json` and create `next-env.d.ts` on its first run.

Optional files: https://github.com/Uee03/Code101 (**Code > Download ZIP** or `git clone https://github.com/Uee03/Code101.git`), folder `source/react/301-super-hero-to-legendary/phase-2-performance-and-rendering/`. Windows: right-click the ZIP and choose Extract All; macOS: double-click; Linux: `unzip`.

Needs: phase 1 finished (or lessons 01 and 03 at least); Node 26.13.1, npm 11.20.0, React 19.3.1, TypeScript 5.9.3, Vite 8.3.8 (05, 06). **Teaching versions** read from the npm registry on 2026-12-01: `babel-plugin-react-compiler` 1.0.0, `@rolldown/plugin-babel` 0.3.2, `@babel/core` 7.29.16 and `@types/babel__core` 7.20.5 (05); `@tanstack/react-virtual` 3.14.31 (06); `next` 16.4.6 and `server-only` 0.0.1 (07). React DevTools (browser extension) is recommended for lesson 05.

Honest limits: no lesson in this phase was executed. The slow rows (`burn`, 05) and the sleeping `Stats` component (07) are teaching devices; no timing is promised anywhere. First things to check on a real run: the `reactCompilerPreset` plus `@rolldown/plugin-babel` combination with Vite 8.3.8 (05), the manifest keys read by `check-budget.mjs` (06) and Next.js 16.4.6 with React 19.3.1 (07). Art: none (`assets: []`).
