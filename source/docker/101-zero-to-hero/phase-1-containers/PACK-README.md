# Docker 101, Phase 1: Containers

Source pack for lessons 01 to 04 of **Docker 101 (Zero to Hero)**.

| Folder | What you build |
|---|---|
| `01-what-is-a-container` | Install Docker and run hello-world |
| `02-images-and-containers` | nginx and a complete container lifecycle |
| `03-your-first-dockerfile` | Your own Python web image |
| `04-data-that-survives` | Persistent volume and read-only bind mount |

## Inside each lesson
- `code/`: finished files, identical to the lesson. The `.ps1` files in lessons 01, 02 and 04 are PowerShell command checklists.
  macOS/Linux learners type the Docker commands from the lesson; the bind path substitution is shown there.
- `exercise/starter/`: runnable baseline, with the exercise's target values already listed for the lifecycle drills.
- `exercise/solution/`: finished answer. Try first, then compare; Compose exercises change only the specified file(s).
- `verify.json`: used by the course's own checking script; you can ignore it.

## Unzip and run
1. Install Docker following lesson 01 (Docker Engine/CLI 29.9.3, Compose v5.7.0; any newer 29.x / v5.x works). The engine must be running: `docker info --format "{{.ServerVersion}} | {{.OSType}}"` prints `29.9.3 | linux` (or a newer 29.x).
2. Windows: right-click `packs/docker.zip` > **Extract All**; macOS: double-click; Linux: archive manager > **Extract**
   (or `unzip docker.zip`). Open this pack, the folder `docker/101-zero-to-hero/phase-1-containers/` inside it (or the same folder in the repository), then the lesson's `code` folder.
3. Open a terminal in `code`: PowerShell on Windows, Terminal on macOS/Linux. Do not run from the phase root.
4. Follow that lesson's **Run it** commands in order. Docker commands are identical across systems unless noted.
   Windows uses `curl.exe`; macOS/Linux use `curl`. Ubuntu Engine users prefix Docker commands with `sudo`.
5. Stop the lesson before starting the next: all web lessons use **127.0.0.1:8080** (lesson 02 exercise uses 8081).
   Postgres is never published to the host.
6. Exercises: copy every starter file (including dotfiles/subfolders) into your own `practice` folder;
   open a terminal there, apply the lesson's changes, run, then clean up using the same resource/project names.

## Settings and safety
All .env values and the secret file in this pack are **public demonstration values**, never real credentials.
The pack ships `.env.example`, not `.env`. Before running a lesson's `docker compose` commands, copy it: Windows PowerShell `Copy-Item .env.example .env`; macOS and Linux `cp .env.example .env`.
Your project should track only .env.example, not real .env files or secrets. Do not reuse the demo password.
The `.wslconfig` and `docker.sources` files in lesson 01 are documentation examples: copy them by hand as the lesson says;
do not overwrite an existing machine configuration.

## Cleanup (do not skip)
Lessons 01-04 list exact container names and explicit rm/volume-rm commands in the tutorial.
For Compose, run from the same code/practice folder with the **same -p project name** used at startup:

```text
docker compose -p <project-name-from-the-lesson> down -v --remove-orphans
docker image rm <project-name-from-the-lesson>-web:demo
```

`-v` permanently deletes this project's database data: omit it to preserve valuable data, and back up first.
Do not use global prune to clean one lesson. The `code101-verify-*` names identify temporary course work,
not permission to delete unrelated resources. Base image downloads and the builder's reusable cache are separate.
