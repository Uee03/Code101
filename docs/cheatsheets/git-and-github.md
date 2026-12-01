# Git and GitHub cheat sheet

> **Written for:** Git 2.28 or newer (the lessons need `git init -b` and `git switch`). Official docs: [Git reference](https://git-scm.com/docs), [GitHub Docs](https://docs.github.com/). Look things up here; learn them in the lesson at the bottom.

## The three places

| Place | What it is | Move a change there with |
|-------|------------|--------------------------|
| Working folder | Your files as you edit them | (just save) |
| Staging area | What the next commit will contain | `git add <file>` |
| Repository | Saved commits in the hidden `.git` folder | `git commit -m "Caption"` |

## Daily commands

| I want to | Command |
|-----------|---------|
| Check Git is installed | `git --version` |
| Set who I am (once per computer) | `git config --global user.name "Your Name"` and `git config --global user.email "you@example.com"` |
| Start new repositories on `main` | `git config --global init.defaultBranch main` |
| Make a repository | `git init -b main` |
| See what changed | `git status` or `git status --short` (`??` = untracked, `A` = staged) |
| Stage a file | `git add team-notes.md` (name files; avoid `git add .` until `.gitignore` exists) |
| Save a commit | `git commit -m "Add team notes"` |
| Read the history | `git log --oneline` |
| See line changes | `git diff` |
| Make and enter a branch | `git switch -c add-keycloak-port` |
| Go back to `main` | `git switch main` |
| Merge a branch into the current one | `git merge add-keycloak-port` |
| Connect to GitHub | `git remote add origin https://github.com/YOUR-USER/tasks-notes.git` |
| Upload the first time | `git push -u origin main` |
| Download a copy of a repository | `git clone https://github.com/Uee03/Code101.git` |
| Check a file is ignored | `git check-ignore .env` |
| Unstage a file (keep my edits) | `git restore --staged <file>` |
| Throw away unsaved edits to a file | `git restore <file>` (cannot be undone) |

## Keep secrets out

```text
# .env.example  : committed, fake values only
POSTGRES_PASSWORD=tasks_admin_local_only

# .gitignore    : committed, hides the real file
.env
```

Copy `.env.example` to `.env` (PowerShell `Copy-Item .env.example .env`, macOS/Linux `cp .env.example .env`) and put real values only in `.env`. A secret that was ever pushed is leaked: change it first, then clean the history.

## Common mistakes

> - **`Author identity unknown`** on commit: set `user.name` and `user.email` once, then commit again.
> - **`fatal: not a git repository`**: you are outside the project folder; `cd` into it or run `git init -b main`.
> - **`nothing added to commit but untracked files present`**: you forgot `git add` before `git commit`.
> - **`error: src refspec main does not match any`** on push: there is no commit yet, or the branch has another name (`git branch`).
> - **Committing `.env`** with `git add .`: create `.gitignore` first, and check with `git status --short`.

**Learn it:** [Git and GitHub primer](../../capstones/platform/tutorials/phase-0-primers/01-git-and-github.md) (the only Git lesson; other tracks use these commands in their setup steps).
