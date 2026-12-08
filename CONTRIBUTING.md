# Contributing to Code101

Thank you for helping. Code101 is a free tutorial library: every lesson shows every step, and every project has one source-pack zip you can unzip. Most lessons are **drafts** (front matter says `verified: not yet run`). Only the 101 lessons of Python, C#, Web, Go, Rust, Docker and Databases, the platform capstone and the four backend capstones have been run. So a broken step is expected, and your report is the most useful thing you can send.

Please read the [Code of Conduct](CODE_OF_CONDUCT.md) first. To report a security problem, use [SECURITY.md](SECURITY.md), not a public issue.

## Quick links

| I want to | Go to |
|-----------|-------|
| Fix a problem on my own computer | [docs/TROUBLESHOOTING.md](docs/TROUBLESHOOTING.md) |
| Report a broken step or a wrong output | [New issue: Lesson problem](https://github.com/Uee03/Code101/issues/new?template=lesson-problem.yml) |
| Suggest a lesson, a topic or an improvement | [New issue: Suggestion](https://github.com/Uee03/Code101/issues/new?template=suggestion.yml) |
| Ask a question or share what I built | [Discussions](https://github.com/Uee03/Code101/discussions) |
| Understand how lessons are built | [Lesson format](#lesson-format) |

## Report a broken step

Before you report, try [docs/TROUBLESHOOTING.md](docs/TROUBLESHOOTING.md). In a draft lesson the expected output was written by reading the code, so if your tool prints something different, **trust your tool**. A report is still welcome when:

- the lesson says one thing and the code file says another,
- a command fails and the lesson does not explain how to fix it,
- a step is missing, in the wrong order, or uses a file that was never shown,
- a link is dead or a version is no longer current.

Use the **Lesson problem** issue form and include:

1. **Lesson path**, for example `tutorials/python/101-zero-to-hero/phase-1-foundations/01-hello-python.md`, and the step number.
2. **Operating system** and version (Windows 11, macOS 15, Ubuntu 24.04, and so on) and whether you use PowerShell, bash or zsh.
3. **Tool versions**: the output of the version command the lesson uses (for example `python --version`, `dotnet --version`, `node --version`, `docker --version`).
4. **The exact command** you typed and the folder you ran it in.
5. **The exact output**, copied as text (not a screenshot). Remove anything private.
6. **What the lesson said you should see.**

Never paste a password, token or real key. The demo credentials in the lessons are fake and labelled as demo only.

## Propose a fix

1. Fork the repository and create a branch (`fix/python-101-01-typo`).
2. Change the **smallest** set of files. A lesson and its source files must say the same thing (see the rules below).
3. Open a pull request with the [pull request template](.github/PULL_REQUEST_TEMPLATE.md). Say which lesson you changed and how you checked it.
4. For a new lesson, a new track or a large rewrite, open a Suggestion issue first so the plan can be agreed before you write.

## Lesson format

Read these three files before you write or change a lesson. They are the source of truth; this page only summarises them.

| File | What it defines |
|------|-----------------|
| [.github/skills/authoring-tutorials/SKILL.md](.github/skills/authoring-tutorials/SKILL.md) | The "show all steps" rule, voice per level, teaching rules |
| [.github/skills/authoring-tutorials/reference/lesson-template.md](.github/skills/authoring-tutorials/reference/lesson-template.md) | Front matter and the order of sections |
| [docs/WRITING-BRIEF.md](docs/WRITING-BRIEF.md) | Layout, allowed and forbidden actions, per-level voices |

The levels are **101 Zero to Hero**, **201 Hero to Super Hero** and **301 Super Hero to Legendary**. One lesson is one idea, about 15 to 25 minutes, with one runnable example and one exercise with a solution.

## The rules

1. **Every step is shown.** Folder creation, file creation, the full content of each file, the command to run (with the folder it runs in and the Windows, macOS and Linux forms when they differ), and the expected output. "As before" is allowed only for genuinely identical steps, and then the differences are listed.
2. **Every code line is in the lesson.** The lesson text and the files in `code/` must match. Copy from the file into the lesson; never retype from memory. The static check enforces this.
3. **Draft notice and `verified:` front matter.** A lesson that has not been run has `verified: not yet run` in its front matter and the draft notice directly under the title (`python scripts/add_draft_notice.py` adds it). Only change `verified:` to a date after the lesson really ran (see [How verification works](#how-verification-works)). Never invent output: when you cannot show the exact text of a tool message, write "typical message".
4. **Source layout.** Each lesson owns a folder:

   ```text
   source/<track>/<level>/phase-<n>-<slug>/NN-slug/
     code/                  the finished code
     exercise/starter/      the exercise with TODOs
     exercise/solution/     the solution
     verify.json            the steps that check the lesson
   tutorials/<track>/<level>/phase-<n>-<slug>/NN-slug.md      the lesson text
   ```

   `<level>` is `101-zero-to-hero`, `201-hero-to-super-hero` or `301-super-hero-to-legendary`. Capstones use `capstones/<name>/{README.md, TDD.md, tutorials/, source/phase-<n>-<slug>/}`. Details: [.github/skills/source-packs/SKILL.md](.github/skills/source-packs/SKILL.md).
5. **Art only from `assets/art`.** Icons are CC0 and are listed in the lesson front matter (`assets: [category/name]`). Do not add images, icons or fonts from anywhere else.
6. **No secrets.** Ship `.env.example` with fake values, never `.env`. Passwords in the lessons are demo only and say so. No tokens, keys or machine-specific paths.
7. **Security by default.** Parameterised queries, hashed passwords, loopback-only ports for databases and identity servers, least privilege, no wildcard CORS. Web and mobile examples show labels, contrast and keyboard use from the first lesson.
8. **UTF-8 without BOM** for every text file. Use your editor. Windows PowerShell 5.1 `Set-Content -Encoding utf8` adds a BOM; the verifier flags it.
9. **Plain language.** Short sentences, each term defined once and added to the track `GLOSSARY.md`, an analogy first at level 101, the why at 201, trade-offs and failure modes at 301.
10. **Best-practice claims need a source.** End a best-practice note with `Source: <title> <link>` from an official or well-known reference.
11. **Docker labs are temporary.** Use a throwaway project name and end with `docker compose down -v --remove-orphans`. Do not publish a host port another lab uses (see the port table in [docs/TROUBLESHOOTING.md](docs/TROUBLESHOOTING.md)).

## How verification works

`scripts/verify_labs.py` reads each lesson's `verify.json`, runs its steps in a clean temporary copy and checks the output. It also checks that every expected output and every non-blank line of every text file in `code/` appears in the lesson markdown.

```text
python scripts/verify_labs.py                       every lesson under source/ and capstones/
python scripts/verify_labs.py python                only paths that contain "python"
python scripts/verify_labs.py --static python       compare lesson text with code only; runs nothing
```

- The filter is a **path substring**, and several filters are combined with OR (for example `python-101 phase-2` also matched Docker's phase 2). Pass one filter per run, such as `source/python/`.
- `--static` executes nothing. It is the only mode to use for a draft lesson that cannot be run on your computer.
- A lesson whose `requires` tool is not installed is reported as **UNVERIFIED**, not as a pass.
- Docker labs are temporary: they start under `code101-verify-<lesson>` and the `cleanup` list in `verify.json` always runs, even when a step fails.
- Verification is a smoke test (run once with small input), not a test suite.
- Every non-`--static` run is recorded in `docs/verify-results.json` and summarised in [docs/VERIFY-STATUS.md](docs/VERIFY-STATUS.md): what is failing (with the step and first output line), what is blocked, what passed and was edited since, what never ran, and everything that passed. Commit both files with your change. `python scripts/verify_state.py failing` prints the failures; full output of a failed run is in `verify-logs/` (local, git-ignored).

## Editing the lesson projects

This repository is a library of tutorials, so the editor does **not** load the hundreds of lesson projects under `source/` and `capstones/*/source/`. `.vscode/settings.json` turns off project discovery for C# Dev Kit, Java and Gradle, Dart and Flutter, rust-analyzer, gopls, C/C++ and CMake, the TypeScript task detectors and Python test discovery. Files stay visible, searchable and editable.

To work on one lesson with full IntelliSense, copy or open that lesson's `code` folder on its own (**File > Open Folder**), as a learner would. Do not re-enable discovery for the whole repository: it makes every language server index thousands of projects.

A lesson becomes "verified" only when the full run passes on a real machine. If you ran a draft lesson end to end, say so in your pull request with the operating system and tool versions; a maintainer updates `verified:`.

## Requirements pages and status banners

The `REQUIREMENTS.md` page of every track and capstone and the verification banner in every README are generated. After changing a `verify.json`, a package manifest, a compose file or a `versions:` line, run:

```text
python scripts/gen_requirements.py            regenerate the requirements pages (--check only reports stale pages)
python scripts/verify_state.py sync-status    regenerate the verification banners from docs/verify-results.json
```

Do not edit those pages or banners by hand.

## Rebuild the source packs

```text
python scripts/build_packs.py --list        show what would be built
python scripts/build_packs.py python        only projects whose zip name contains "python"
python scripts/build_packs.py               every project zip and the art library
```

The zips are written to `packs/`: one zip per project (a track such as `python.zip`, or a capstone such as `backend-go.zip`; 28 projects) plus `code101-art-assets.zip`. A track zip holds `<track>/<level>/<phase>/<lesson>/...`; a capstone zip holds `<capstone>/<phase>/<chapter>/...`. The script leaves out `node_modules`, `bin`, `obj`, `.venv` and `__pycache__`, and copies only the art named in each lesson's `assets:`. Do not edit zips by hand; change the files under `source/` and rebuild. Keep each project zip small (the largest is about 1 MB; GitHub rejects files over 100 MB).

## Pull request checklist

The same list is in the [pull request template](.github/PULL_REQUEST_TEMPLATE.md).

- [ ] I changed only what the pull request describes, and I named the lesson path(s).
- [ ] Every step is shown; every code line is in the lesson and matches `code/`.
- [ ] `python scripts/verify_labs.py --static <filter>` reports 0 failures (or I explain why it cannot run).
- [ ] New or changed lessons keep the draft notice and `verified: not yet run`, unless I ran them and say how.
- [ ] No secrets, no real keys, no machine-specific paths; `.env.example` only.
- [ ] Art only from `assets/art`; the front matter `assets:` lists it.
- [ ] Files are UTF-8 without BOM.
- [ ] New terms are in the track `GLOSSARY.md`.
- [ ] I did not commit zips, `node_modules`, `bin`, `obj`, `.venv` or other build output.

## Licence of contributions

All lesson text and code are MIT licensed (see [LICENSE](LICENSE)). By opening a pull request you confirm that you wrote the change or have the right to share it, and you agree that it is released under the MIT licence. Icons in `assets/art` are CC0. Do not copy text or code from books, courses or sites whose licence does not allow it; link to them instead.
