---
track: python
level: 201
phase: 2
phase_name: concurrency-and-packaging
lesson: '05'
title: "async/await and asyncio"
time: "65 min"
prerequisites: [201.1.04]
versions: { python: "3.12", dependencies: "standard library only" }
verified: 2026-12-06 on Windows 11, Python 3.15.2
source: source/python/201-hero-to-super-hero/phase-2-concurrency-and-packaging/05-async-and-asyncio/
assets: []
---

# 05. async/await and asyncio

## What you will be able to do
- Distinguish a coroutine object from a scheduled task.
- Collect concurrent task results within a bounded lifetime.
- Test ordering, group failure, timeouts and cancellation cleanup.

## Recap
1. Why did lesson 04 put cleanup in `finally`?
   <details><summary>Answer</summary>A body can exit by exception, not only by reaching its last normal statement.</details>
2. Does a generator run its body immediately when called?
   <details><summary>Answer</summary>No. Its work is deferred until consumption; coroutine creation has a related distinction between creating and executing work.</details>

## Why it matters
Applications often wait on several independent I/O operations. Concurrency lets waiting overlap, but introduces failure and lifetime questions. Async syntax is useful only when the operations cooperate with the scheduler.

## What you will build
A simulated title loader with no external network dependency. It preserves requested order while tasks are scheduled together. The bounded task lifetime prepares you to understand a server's event loop in lesson 08 without turning every function into `async def`.

## Before you start
- **Prerequisites:** [Python 201 lesson 04, decorators and context managers](../phase-1-core-skills/04-decorators-and-context-managers.md).
- Time: 65 min, including typing, reasoning and the exercise.
- Tools: Python 3.12, VS Code and a terminal, installed in [Python 201 lesson 01, What to install](../phase-1-core-skills/01-classes-in-depth.md#what-to-install). Check: `py -3.12 --version` (Windows) or `python3.12 --version` (macOS, Linux) prints `Python 3.12.` and a patch number.
- Source pack (optional): every new file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the course repository https://github.com/Uee03/Code101 under `source/python/201-hero-to-super-hero/phase-2-concurrency-and-packaging/05-async-and-asyncio/` (on that page choose **Code, Download ZIP**, or run `git clone https://github.com/Uee03/Code101.git`). Extract a ZIP first and work in a copy; the extraction steps are in lesson 01.
- New packages: none. This lesson uses only the standard library (`asyncio`, `unittest`); it needs no network service and is a scheduling example, not a speed benchmark.

## Steps
### Step 1. Create the workspace
Open a terminal (VS Code **Terminal > New Terminal**, or any terminal). From anywhere:

**PowerShell - folder: anywhere**
```powershell
New-Item -ItemType Directory -Path "$HOME/code101/python201/lesson05" -Force | Out-Null
Set-Location "$HOME/code101/python201/lesson05"
code .
```

**macOS/Linux - folder: anywhere**
```bash
mkdir -p ~/code101/python201/lesson05
cd ~/code101/python201/lesson05
code .
```
Expected result: no output; VS Code opens the new folder. If `code` is not recognised, use **File > Open Folder** in VS Code. Open **Terminal > New Terminal** there; the prompt must end with `lesson05`.

Create every file below with **Explorer > New File** (create subfolders first), enter the exact filename, paste or type the content and save with **Ctrl+S** (**Cmd+S** on macOS). Paths are relative to this lesson folder; `cd ~/code101/python201/lesson05` returns you here on all three platforms.

### Step 2. Bound the group of asynchronous work
A **coroutine** is a suspendable operation created by calling an `async def` function. `await` waits cooperatively for an awaitable; it does not automatically start every other coroutine you have created. A **task** schedules a coroutine on an **event loop**, the scheduler that resumes ready work. A **TaskGroup** owns related tasks and waits for them when its `async with` block exits.

**File: `~/code101/python201/lesson05/main.py`**
```python
import asyncio


async def fetch_title(note_id: int) -> str:
    if note_id <= 0:
        raise ValueError("note_id must be positive")
    await asyncio.sleep(0)
    return f"note-{note_id}"


async def load_titles(note_ids: list[int]) -> list[str]:
    async with asyncio.timeout(1):
        async with asyncio.TaskGroup() as group:
            tasks = [group.create_task(fetch_title(note_id)) for note_id in note_ids]
    return [task.result() for task in tasks]


if __name__ == "__main__":
    print(asyncio.run(load_titles([2, 1, 3])))
```
`asyncio.run` creates and closes the top-level event loop. Do not call it inside an already running notebook/server loop; there you await the operation instead. `sleep(0)` yields control without claiming a particular timing. The one-second timeout bounds the *whole group*, not each task individually. We never print from racing tasks: we print the collected results once.

### Step 3. Test the failure and cancellation contracts
An **ExceptionGroup** carries multiple failures as one structured exception. A task group cancels siblings when a task fails with an ordinary exception. **Cancellation** asks an asynchronous operation to stop at a suspension point; cleanup still belongs in `finally`.

**File: `~/code101/python201/lesson05/test_main.py`**
```python
import asyncio
import unittest

from main import load_titles


class AsyncTests(unittest.IsolatedAsyncioTestCase):
    async def test_result_order(self) -> None:
        self.assertEqual(await load_titles([2, 1]), ["note-2", "note-1"])

    async def test_empty(self) -> None:
        self.assertEqual(await load_titles([]), [])

    async def test_group_failure(self) -> None:
        with self.assertRaises(ExceptionGroup) as caught:
            await load_titles([1, 0])
        self.assertTrue(any(isinstance(error, ValueError) for error in caught.exception.exceptions))

    async def test_cancellation_runs_cleanup(self) -> None:
        entered = asyncio.Event()
        closed: list[bool] = []

        async def worker() -> None:
            try:
                entered.set()
                await asyncio.Event().wait()
            finally:
                closed.append(True)

        task = asyncio.create_task(worker())
        await entered.wait()
        task.cancel()
        with self.assertRaises(asyncio.CancelledError):
            await task
        self.assertEqual(closed, [True])

    async def test_timeout_cancels_wait(self) -> None:
        with self.assertRaises(TimeoutError):
            async with asyncio.timeout(0):
                await asyncio.Event().wait()
```
`IsolatedAsyncioTestCase` gives each asynchronous test its own event loop. `Event` provides a signal: the cancellation test waits until the worker has definitely entered its protected region instead of sleeping for a guessed duration. The zero timeout interrupts a deliberately unending wait on the next loop turn; the test does not assert wall-clock milliseconds.

### Step 4. Predict before you run
Will the output order be `1, 2, 3` or the original `2, 1, 3`? Does awaiting two coroutines one after the other schedule their waits together? Distinguish result order from completion order.

## Run it
**PowerShell - folder: `~/code101/python201/lesson05`**
```powershell
py -3.12 main.py
```

**macOS/Linux - folder: `~/code101/python201/lesson05`**
```bash
python3.12 main.py
```
Expected output:
```text
['note-2', 'note-1', 'note-3']
```
**PowerShell - folder: `~/code101/python201/lesson05`**
```powershell
py -3.12 -m unittest -v
```

**macOS/Linux - folder: `~/code101/python201/lesson05`**
```bash
python3.12 -m unittest -v
```
Expected outcome: five tests listed with `ok`, then `Ran 5 tests in` and a time, and `OK`. Do not compare elapsed times.

## How it works
The task group schedules each fetch and waits for all group members. Fetching validates IDs before its cooperative pause. Once the group exits successfully, all result calls are ready. Iterating the original `tasks` list preserves request order regardless of completion order. If a child fails, the group does not leave orphan siblings running unnoticed; if the outer deadline expires, cancellation unwinds the managed region.

**Structure (Mermaid):**
```mermaid
flowchart TD
    A[One timeout scope] --> B[TaskGroup]
    B --> C[fetch 2]
    B --> D[fetch 1]
    B --> E[fetch 3]
    C --> F[Wait for group exit]
    D --> F
    E --> F
    F --> G[Read results in input order]
```
> **Why this, not that?** Structured task ownership is easier to reason about than untracked fire-and-forget tasks. Use async for cooperative I/O, not to accelerate CPU-heavy calculations. A synchronous database driver inside `async def` still blocks the event loop; lessons 09 and 11 keep synchronous SQLAlchemy calls in synchronous FastAPI handlers.

Common misconception: `async` means parallel execution. These tasks normally share one event-loop thread and switch at cooperative waits; CPU parallelism is a different design problem. For large inputs, also bound the number of tasks, not just their lifetime.

## Try it
1. **Guided:** schedule all supplied `double` calls in one owned group and preserve the input ordering.
Without the pack, create `try05` inside this lesson folder and create the starter below there. With the pack, **instead** copy the `exercise/starter` folder itself into this lesson folder and rename the copy `try05`. Do not copy it *into* an existing `try05`: the file must be `lesson05/try05/exercise.py`, not `try05/starter/exercise.py`. Keep the original starter unchanged. Run from the lesson root with the command below. Until you finish the TODO it stops with `AssertionError` at `assert result == [6, 2]`.
**File: `~/code101/python201/lesson05/try05/exercise.py`**
```python
import asyncio


async def double(number: int) -> int:
    await asyncio.sleep(0)
    return number * 2


async def doubles(numbers: list[int]) -> list[int]:
    # TODO: schedule all double calls in one TaskGroup; preserve input order.
    return []


result = asyncio.run(doubles([3, 1]))
assert result == [6, 2]
print(result)
```
**PowerShell - folder: `~/code101/python201/lesson05`**
```powershell
py -3.12 try05/exercise.py
```

**macOS/Linux - folder: `~/code101/python201/lesson05`**
```bash
python3.12 try05/exercise.py
```
Expected completed output:
```text
[6, 2]
```
2. **Change:** test empty input and a zero value without adding timing assertions.
3. **Stretch (optional):** explain a design that limits active operations to five. Consult `asyncio.Semaphore` before implementing it; unbounded task creation is not a production queue.

<details><summary>Solution to the guided rung</summary>

**File: `~/code101/python201/lesson05/try05/exercise.py`**
```python
import asyncio


async def double(number: int) -> int:
    await asyncio.sleep(0)
    return number * 2


async def doubles(numbers: list[int]) -> list[int]:
    async with asyncio.TaskGroup() as group:
        tasks = [group.create_task(double(number)) for number in numbers]
    return [task.result() for task in tasks]


result = asyncio.run(doubles([3, 1]))
assert result == [6, 2]
print(result)
```
The group owns all task lifetimes. Results are collected only after its successful exit.
</details>

## Check yourself
1. What happens when you call an async function but neither await nor schedule its coroutine?
   <details><summary>Answer</summary>You have created a coroutine object, not completed the work. It may also cause an unawaited-coroutine warning.</details>
2. Why is output ordered even if tasks complete out of order?
   <details><summary>Answer</summary>The result list follows the task references stored in input order after all have finished.</details>
3. Why should cleanup avoid swallowing `CancelledError`?
   <details><summary>Answer</summary>Task groups and timeouts rely on cancellation propagating to manage their lifetimes correctly. Clean up and normally let it propagate.</details>

## Common mistakes
| Symptom or typical message | Cause | Fix |
|---|---|---|
| Unawaited-coroutine warning | Created an operation without running it | Await it or create an owned task. |
| `asyncio.run` cannot be called from a running event loop | Nested event-loop entry point | Use one top-level runner; await inside an existing loop. |
| Timeout or cancellation seems ignored | Blocking call prevents cooperative progress | Use an asynchronous library or run the blocking call with `await asyncio.to_thread(function, argument)`. |
| Grouped failure instead of one flat `ValueError` | A task group collected a child failure | Inspect its exceptions; preserve group structure when handling real failures. |

## Best practice
Use task groups for related task lifetimes and allow cancellation to propagate after cleanup. Source: Python, [Task cancellation and task groups](https://docs.python.org/3.12/library/asyncio-task.html#task-groups).

## Going further
- [asyncio synchronization primitives](https://docs.python.org/3.12/library/asyncio-sync.html).

## Summary
- You distinguished coroutine creation from scheduling.
- You bounded concurrent tasks and preserved input ordering.
- You specified failure, timeout and cleanup tests without timing guesses.

## Next lesson
[06. Packaging with pyproject.toml, venv and uv](06-packaging-with-uv.md): turn a script into an installable command.
