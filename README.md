# Code101

From zero to hero, to super hero, to legendary: tutorials for people from any field who want to become
senior-level developers. Every lesson shows every step, and every project ships one unzippable **source pack**
(a zip split into phases).

**Free choice:** learn any track in any order, then apply it in a capstone with any backend and any client (for
example ASP.NET + Flutter or Go + React). Start at [docs/START-HERE.md](docs/START-HERE.md) or the
[capstones](capstones/README.md).

> **Status:** 431 lessons and 74 capstone chapters across 15 tracks and 13 capstones (plus 10 practice projects). Which lessons have been run is recorded in [docs/VERIFY-STATUS.md](docs/VERIFY-STATUS.md); the rest are carefully sourced drafts that have not been run yet.

## The three levels

| Level | Name | Audience |
|-------|------|----------|
| **101** | Zero to Hero | Never coded before |
| **201** | Hero to Super Hero | Junior to advanced/intermediate developer |
| **301** | Super Hero to Legendary | Intermediate to senior level |

## Tracks

Browse them all in [tutorials/](tutorials/README.md).

Python, C#, C, C++, Go, Rust, HTML + CSS + TypeScript, Angular, React, Flutter, Kotlin + Jetpack Compose,
Databases (PostgreSQL), Docker, Software Design (patterns, SOLID and architecture) and Authentik.
**Capstones** combine them into full-stack and desktop projects and teach API craft, identity
(Keycloak) and security as chapters. Kotlin has lessons (101 and 201) but no capstone: the mobile capstone is Flutter.
Web 301 is one general level for Angular and React. Planned for later: 301 for C and Flutter.

## New here?

1. [docs/START-HERE.md](docs/START-HERE.md): where to start, by experience and by goal.
2. [docs/SETUP.md](docs/SETUP.md): set up your machine, [docs/REQUIREMENTS.md](docs/REQUIREMENTS.md): what each track, level and capstone needs installed, and [docs/STACK.md](docs/STACK.md): one shared Docker stack (database, Keycloak, Authentik) from a single `.env`.
3. Pick a [learning path](docs/paths) or a [capstone](capstones/README.md).
4. Stuck? [docs/TROUBLESHOOTING.md](docs/TROUBLESHOOTING.md), the [cheat sheets](docs/cheatsheets/README.md) and the [glossary](docs/GLOSSARY.md). Track your progress in [docs/PROGRESS.md](docs/PROGRESS.md).

## Source packs

Ready-made zips are in [`packs/`](packs), so you do not need to download the whole repository or run anything to get a lesson's code. There is **one zip per project**: unzip it once and open the phase folder.

| Zip | Contains |
|-----|----------|
| `packs/python.zip` (one per track: `python`, `design`, `web`, ...) | `python/<level>/<phase>/<lesson>/`: every phase of every level, with each lesson's finished code, exercise starters and solutions |
| `packs/backend-go.zip` (one per capstone) | `backend-go/<phase>/<chapter>/`: every phase of the capstone (capstone names have no level) |
| `packs/code101-art-assets.zip` | the CC0 icon library (549 icons) for UI lessons |

The same folders are in the repository under `source/` and `capstones/*/source/`. There are 28 project zips (15 tracks, 13 capstones) plus the art zip, rebuilt by `python scripts/build_packs.py` (and by the `Build source packs` workflow on every push to `main`).
To check that a lesson's code runs, see [CONTRIBUTING.md](CONTRIBUTING.md): `python scripts/verify_labs.py <filter>`.

## For contributors

[CONTRIBUTING.md](CONTRIBUTING.md) (report a problem, add a lesson), [SECURITY.md](SECURITY.md), [CODE_OF_CONDUCT.md](CODE_OF_CONDUCT.md), [CONTEXT.md](CONTEXT.md) (live project state), [docs/PLAN.md](docs/PLAN.md), [docs/CURRICULUM.md](docs/CURRICULUM.md), [docs/LINKS.md](docs/LINKS.md), [.github/](.github) (tutorial agents, skills, prompts) and [assets/art/README.md](assets/art/README.md) (icons and licenses).

## Layout

```
tutorials/<track>/<level>/phase-<n>-<slug>/NN-slug.md     lesson text
tutorials/<track>/{_BRIEF,_STATE}-<level>.md, README.md   per-level plan and status, track overview
source/<track>/<level>/phase-<n>-<slug>/NN-slug/          code, exercises, verify.json
capstones/                                                full-stack projects
assets/art/                                               icons, loaders, brand marks
packs/                                                    ready-made source-pack zips, one per project (built by scripts/build_packs.py)
docs/                                                     start here, setup, paths, cheat sheets, troubleshooting
scripts/                                                  build_packs.py, verify_labs.py, check_links.py, check_md_links.py
reviews/                                                  learner walk-through logs
```

## License

MIT for all lesson text and code: see [LICENSE](LICENSE). Art in `assets/art/icons` and `assets/art/loaders` is CC0; see `assets/art/README.md`.
