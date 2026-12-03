# Code101

From zero to hero, to super hero, to legendary: tutorials for people from any field who want to become
senior-level developers. Every lesson shows every step, and every level ships an unzippable **source pack**
split into phases.

**Free choice:** learn any track in any order, then apply it in a capstone with any backend and any client (for
example ASP.NET + Flutter or Go + React). Start at [docs/START-HERE.md](docs/START-HERE.md) or the
[capstones](capstones/README.md).

> **Status:** about 560 lessons and capstone chapters across 18 tracks and 15 capstones (plus 10 practice projects) are written.
> **109 of them have been run and verified** (Level 101 of Python, C#, Web, Go, Rust, Docker and Databases, the platform plus four backend capstones, and three desktop-capstone chapters); everything else is a well-sourced draft that has not been run yet.
> See [docs/VERIFIED.md](docs/VERIFIED.md) for the exact list, [CONTEXT.md](CONTEXT.md) for live status and [docs/PLAN.md](docs/PLAN.md) for the plan.

## The three levels

| Level | Name | Audience |
|-------|------|----------|
| **101** | Zero to Hero | Never coded before |
| **201** | Hero to Super Hero | Junior to advanced/intermediate developer |
| **301** | Super Hero to Legendary | Intermediate to senior level |

## Tracks

Browse them all in [tutorials/](tutorials/README.md).

Python, C#, C, C++, Go, Rust, HTML + CSS + TypeScript, Angular, React, Flutter, Kotlin + Jetpack Compose,
Databases (PostgreSQL), Supabase, Docker, Ollama, System Architecture, Design Patterns + SOLID and Authentik.
**Capstones** combine them into full-stack and desktop projects and teach API craft, identity
(Keycloak, Authentik) and security as chapters.
Planned for later: 301 for C, Flutter and Kotlin.

## New here?

1. [docs/START-HERE.md](docs/START-HERE.md): where to start, by experience and by goal.
2. [docs/SETUP.md](docs/SETUP.md): set up your machine, [docs/REQUIREMENTS.md](docs/REQUIREMENTS.md): what each track, level and capstone needs installed, and [docs/STACK.md](docs/STACK.md): one shared Docker stack (database, Keycloak, Authentik) from a single `.env`.
3. Pick a [learning path](docs/paths) or a [capstone](capstones/README.md).
4. Stuck? [docs/TROUBLESHOOTING.md](docs/TROUBLESHOOTING.md), the [cheat sheets](docs/cheatsheets/README.md) and the [glossary](docs/GLOSSARY.md). Track your progress in [docs/PROGRESS.md](docs/PROGRESS.md).

## Source packs

Ready-made zips are in [`packs/`](packs), so you do not need to download the whole repository or run anything to get a lesson's code:

| Zip | Contains |
|-----|----------|
| `python-101-phase-1-foundations.zip` | one phase: every lesson's finished code, exercise starters and solutions |
| `python-101-all.zip` | every phase of the level |
| `backend-go-all.zip` | every phase of a capstone (capstone names have no level) |
| `code101-art-assets.zip` | the CC0 icon library (549 icons) for UI lessons |

The same files are in the repository under `source/` and `capstones/*/source/`. The zips are rebuilt by `python scripts/build_packs.py` (and by the `Build source packs` workflow on every push to `main`).
To check that a lesson's code runs, see [CONTRIBUTING.md](CONTRIBUTING.md): `python scripts/verify_labs.py <filter>`.
## Documents

| File | Purpose |
|------|---------|
| [CONTEXT.md](CONTEXT.md) | Live state: what is done, what is next, decisions. Read first. |
| [docs/PLAN.md](docs/PLAN.md) | Master plan, decisions, waves, capstones, token rules |
| [docs/CURRICULUM.md](docs/CURRICULUM.md) | Topics per track and level, coverage matrix |
| [docs/AGENTS-SKILLS-PLAN.md](docs/AGENTS-SKILLS-PLAN.md) | Existing vs missing agents/skills |
| [docs/LINKS.md](docs/LINKS.md) | Ranked, pruned source links |
| [docs/RECOMMENDATIONS.md](docs/RECOMMENDATIONS.md) | Ideas to make learning easier |
| [docs/REQUIREMENTS.md](docs/REQUIREMENTS.md) | What to install for each track, level (101, 201, 301) and capstone |
| [docs/VERIFIED.md](docs/VERIFIED.md) | Which lessons were run and verified, and on what |
| [CONTRIBUTING.md](CONTRIBUTING.md), [SECURITY.md](SECURITY.md), [CODE_OF_CONDUCT.md](CODE_OF_CONDUCT.md) | Report a problem, contribute, report a vulnerability |
| [.github/](.github) | Tutorial agents, skills and prompts |
| [assets/art/README.md](assets/art/README.md) | Icons and licenses |

## Layout

```
tutorials/<track>/<level>/phase-<n>-<slug>/NN-slug.md     lesson text
tutorials/<track>/{_BRIEF,_STATE}-<level>.md, README.md   per-level plan and status, track overview
source/<track>/<level>/phase-<n>-<slug>/NN-slug/          code, exercises, verify.json
capstones/                                                full-stack projects
assets/art/                                               icons, loaders, brand marks
packs/                                                    ready-made source-pack zips (built by scripts/build_packs.py)
docs/                                                     start here, setup, paths, cheat sheets, troubleshooting
scripts/                                                  build_packs.py, verify_labs.py, check_links.py, check_md_links.py
reviews/                                                  learner walk-through logs
```

## License

MIT for all lesson text and code: see [LICENSE](LICENSE). Art in `assets/art/icons` and `assets/art/loaders` is CC0; see `assets/art/README.md`.
