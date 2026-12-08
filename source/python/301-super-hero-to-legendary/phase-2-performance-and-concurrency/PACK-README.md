# Python 301 - Phase 2: Performance and concurrency

Three lessons, about 265 minutes including measurements and exercises. Prerequisite: phase 1 and Python 3.14 or newer (install and check steps: [lesson 01, What to install](https://github.com/Uee03/Code101/blob/main/tutorials/python/301-super-hero-to-legendary/phase-1-architecture/01-clean-and-hexagonal-architecture.md#what-to-install)). Lesson 05 lists py-spy 0.4.4 and Docker under [What to install](https://github.com/Uee03/Code101/blob/main/tutorials/python/301-super-hero-to-legendary/phase-2-performance-and-concurrency/05-profiling-and-optimisation.md#what-to-install). Full lessons: https://github.com/Uee03/Code101/tree/main/tutorials/python/301-super-hero-to-legendary/phase-2-performance-and-concurrency . Glossary: https://github.com/Uee03/Code101/blob/main/tutorials/python/GLOSSARY.md . No art is used.

Extract first: Windows **Extract All > Extract**, macOS double-click, Linux archive-manager **Extract**. Open this pack, the folder `python/301-super-hero-to-legendary/phase-2-performance-and-concurrency/` inside the extracted project zip `packs/python.zip` (or the same folder in the repository). Commands state their starting folder; Windows uses `py -3.14`, macOS and Linux `python3.14`. Work in a copy.

| Lesson | Focus | Time |
|---|---|---|
| 04 Concurrency models | GIL, threads, processes, asyncio, free-threaded builds; you measure your own ratios | 85 min |
| 05 Profiling and optimisation | cProfile, a sampling profiler, tracemalloc, lru_cache, TTL cache, optional Redis | 90 min |
| 06 Background work and queues | outbox, retries with backoff and jitter, dead letters, idempotent consumers | 90 min |

## 04, 05 (core) and 06 - standard library only
**PowerShell**
```powershell
Set-Location ./04-concurrency-models/code
py -3.14 gil_check.py
py -3.14 race.py
py -3.14 bench.py io
py -3.14 -m unittest -v
```
**macOS/Linux**
```bash
cd 04-concurrency-models/code
python3.14 gil_check.py
python3.14 race.py
python3.14 bench.py io
python3.14 -m unittest -v
```
Lesson 04's benchmark prints timings that differ on every machine; that is the point of the lesson (record your own table). Lesson 05 core scripts (`compare.py`, `profile_report.py`, `memory_peak.py`, `cache.py`) and lesson 06 (`main.py`, `-m unittest -v`) run the same way from their own `code` folders.

## 05 - the optional Redis step
Needs Docker with Compose v2 and a virtual environment with `redis`:
**PowerShell**
```powershell
Set-Location ./05-profiling-and-optimisation/code
py -3.14 -m venv .venv
& ./.venv/Scripts/python.exe -m pip install -r requirements.txt
docker compose up -d --wait
& ./.venv/Scripts/python.exe redis_demo.py
docker compose down -v --remove-orphans
```
**macOS/Linux**
```bash
cd 05-profiling-and-optimisation/code
python3.14 -m venv .venv
.venv/bin/python -m pip install -r requirements.txt
docker compose up -d --wait
.venv/bin/python redis_demo.py
docker compose down -v --remove-orphans
```
Redis is published on `127.0.0.1:6390` only, with persistence off and a memory limit. Stop and remove the container when you finish.

## Exercises and phase review
In your own lesson workspace create a folder `try04`, `try05` or `try06` and copy that lesson's `exercise/starter/exercise.py` into it; run it from there. Answers are in `exercise/solution`. The phase review is the "Check yourself" set of lesson 06 together with the recap questions of each lesson; the lesson 04 and 05 measurement tables are the evidence you keep. Continue with phase 3 for observability, security and release.
