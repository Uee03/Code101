---
track: python
level: 201
phase: 3
phase_name: apis-and-data
lesson: '08'
title: "Your first FastAPI service"
time: "90 min"
prerequisites: [201.2.07]
versions: { python: "3.12", dependencies: "exact direct pins in source manifests" }
verified: 2026-12-06 on Windows 11, Python 3.15.2
source: source/python/201-hero-to-super-hero/phase-3-apis-and-data/08-your-first-fastapi-service/
assets: []
---

# 08. Your first FastAPI service

## What you will be able to do
- Define routes with distinct input DTOs, internal entities and response models.
- Inject a repository and return deliberate validation/not-found responses.
- Test an application in process and serve it locally with Uvicorn.

## Recap
1. What can annotations not prove about an incoming title?
   <details><summary>Answer</summary>They do not perform runtime validation of untrusted data; a boundary must check actual contents.</details>
2. What does an application factory gain over shared module-level mutable state?
   <details><summary>Answer</summary>Each created application can own fresh dependencies, which makes independent instances and tests possible.</details>

## Why it matters
An HTTP API is a contract with callers you do not control. Internal attributes should not become public fields by accident. Validation, dependency lifetimes and error status codes deserve the same design attention as the happy-path calculation.

## What you will build
A create/read notes API with in-memory storage, strict title validation and a filtered public response. It deliberately has no authentication yet: bind only to loopback and use no personal data. Lesson 09 introduces persistence; lesson 10 introduces token validation; lesson 11 combines them.

## Before you start
- **Prerequisites:** [Python 201 lesson 07, logging, configuration and secrets](../phase-2-concurrency-and-packaging/07-logging-configuration-and-secrets.md).
- Time: 90 min, including typing, reasoning and the exercise.
- Tools: Python 3.12, VS Code and a terminal, installed in [Python 201 lesson 01, What to install](../phase-1-core-skills/01-classes-in-depth.md#what-to-install). Check: `py -3.12 --version` (Windows) or `python3.12 --version` (macOS, Linux) prints `Python 3.12.` and a patch number. A web browser is needed for the interactive docs page. No Docker, database or uv is needed in this lesson.
- Source pack (optional): every new file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the course repository https://github.com/Uee03/Code101 under `source/python/201-hero-to-super-hero/phase-3-apis-and-data/08-your-first-fastapi-service/` (on that page choose **Code, Download ZIP**, or run `git clone https://github.com/Uee03/Code101.git`). Extract a ZIP first and work in a copy; the extraction steps are in lesson 01.
- Port: the server in "Run it" uses `127.0.0.1:8008`. If the port is taken, see "Common mistakes".

### New in this lesson
| Package | Version | Why you need it | Install command | Check command | Expected output |
|---|---|---|---|---|---|
| fastapi | 0.115.12 | Web framework: routes, validation, generated `/docs` page | Step 2 installs all four packages into this lesson's `.venv` | Windows: `& ./.venv/Scripts/python.exe -m pip show fastapi`<br>macOS, Linux: `.venv/bin/python -m pip show fastapi` | `Version: 0.115.12` |
| pydantic | 2.11.3 | Validates request data and filters responses | same `requirements.txt` | same command with `pydantic` | `Version: 2.11.3` |
| uvicorn | 0.34.2 | ASGI server that listens on a port and calls the app | same `requirements.txt` | same command with `uvicorn` | `Version: 0.34.2` |
| httpx | 0.28.1 | HTTP client that `TestClient` is built on | same `requirements.txt` | same command with `httpx` | `Version: 0.28.1` |

Allow two sittings; pause before Step 5. **HTTP** is the request/response protocol used here. An **API** is an interface another program calls. A **route** maps an HTTP method and path to a handler. **JSON** is the text data format for these request and response bodies. Official docs: https://fastapi.tiangolo.com/.

## Steps
### Step 1. Create the workspace
Open a terminal (VS Code **Terminal > New Terminal**, or any terminal). From anywhere:

**PowerShell - folder: anywhere**
```powershell
New-Item -ItemType Directory -Path "$HOME/code101/python201/lesson08" -Force | Out-Null
Set-Location "$HOME/code101/python201/lesson08"
code .
```

**macOS/Linux - folder: anywhere**
```bash
mkdir -p ~/code101/python201/lesson08
cd ~/code101/python201/lesson08
code .
```
Expected result: no output; VS Code opens the new folder. If `code` is not recognised, use **File > Open Folder** in VS Code. Open **Terminal > New Terminal** there; the prompt must end with `lesson08`.

Create every file below with **Explorer > New File** (create subfolders first), enter the exact filename, paste or type the content and save with **Ctrl+S** (**Cmd+S** on macOS). Paths are relative to this lesson folder; `cd ~/code101/python201/lesson08` returns you here on all three platforms.

### Step 2. Install the framework, server and test client
**File: `~/code101/python201/lesson08/requirements.txt`**
```text
fastapi==0.115.12
pydantic==2.11.3
uvicorn==0.34.2
httpx==0.28.1
```
The commands below create an isolated environment in the `.venv` folder and install into it. Calling the environment's own `python` means nothing has to be activated, so PowerShell's Restricted script policy cannot block them.

**PowerShell - folder: `~/code101/python201/lesson08`**
```powershell
py -3.12 -m venv .venv
& ./.venv/Scripts/python.exe -m pip install -r requirements.txt
```

**macOS/Linux - folder: `~/code101/python201/lesson08`**
```bash
python3.12 -m venv .venv
.venv/bin/python -m pip install -r requirements.txt
```
Expected result: the first command prints nothing and creates `.venv`; the second ends with a line starting `Successfully installed` that lists `fastapi-0.115.12`, `pydantic-2.11.3`, `uvicorn-0.34.2` and `httpx-0.28.1` (other packages vary). If installation fails, read the first error: a network error means retry when online; on Debian/Ubuntu `ensurepip is not available` means `sudo apt install python3.12-venv`. Always use this lesson's `.venv` interpreter, not a global `pip`.

FastAPI defines the application; Pydantic validates data; Uvicorn is an **ASGI server**, the process that connects network requests to the Python application. ASGI is the asynchronous server gateway interface. HTTPX supplies the client machinery used by `TestClient`.

### Step 3. Separate boundary data from internal state
A **DTO** (data transfer object) describes data crossing a boundary. An **entity** is an internal object with an identity, here a note ID. A **response model** defines what may be returned publicly. These are separate responsibilities even if some fields happen to match today.

**File: `~/code101/python201/lesson08/app.py`**
```python
from dataclasses import dataclass
from threading import Lock
from typing import Annotated

from fastapi import Depends, FastAPI, HTTPException
from pydantic import BaseModel, ConfigDict, StringConstraints

Title = Annotated[str, StringConstraints(strip_whitespace=True, min_length=1, max_length=120)]


@dataclass
class Note:
    id: int
    title: str
    audit_label: str = "internal"


class NoteCreate(BaseModel):
    model_config = ConfigDict(extra="forbid")
    title: Title


class NoteRead(BaseModel):
    model_config = ConfigDict(from_attributes=True)
    id: int
    title: str


class Repository:
    def __init__(self) -> None:
        self.notes: dict[int, Note] = {}
        self.lock = Lock()

    def add(self, title: str) -> Note:
        with self.lock:
            note = Note(id=len(self.notes) + 1, title=title)
            self.notes[note.id] = note
            return note

    def get(self, note_id: int) -> Note | None:
        with self.lock:
            return self.notes.get(note_id)


def create_app() -> FastAPI:
    app = FastAPI(title="Notes, first service")
    repository = Repository()

    def get_repository() -> Repository:
        return repository

    @app.post("/notes", response_model=NoteRead, status_code=201)
    def create_note(payload: NoteCreate, repo: Annotated[Repository, Depends(get_repository)]) -> Note:
        return repo.add(payload.title)

    @app.get("/notes/{note_id}", response_model=NoteRead)
    def read_note(note_id: int, repo: Annotated[Repository, Depends(get_repository)]) -> Note:
        note = repo.get(note_id)
        if note is None:
            raise HTTPException(status_code=404, detail="note not found")
        return note

    return app
```
Read the code in layers:
1. `Title` combines a string annotation with runtime constraints. Whitespace is stripped before checking 1-120 characters.
2. `NoteCreate` accepts only `title`; `extra="forbid"` rejects caller-supplied internal fields.
3. `NoteRead` permits `id` and `title`, not `audit_label`. `from_attributes=True` lets Pydantic read these fields from an entity's attributes.
4. The repository owns storage. A lock makes assigning the next ID plus inserting a note one protected operation within this process. This does **not** make memory durable or shared across processes.
5. The factory gives every app its own repository. **Dependency injection** supplies an implementation to a handler instead of making it construct one. Pass the dependency function to `Depends`, do not call it yourself.
6. `POST` creates and returns status 201. `GET` reads; a missing ID raises an intentional HTTP 404. Invalid request data is rejected with HTTP 422 before the handler's business work.

The handlers are ordinary `def`: there is no asynchronous I/O here. FastAPI runs synchronous path handlers in its thread pool. An async server does not require every handler to be async. Keep this one-process memory demo small; real persistence and concurrent updates need database rules, not more global dictionaries.

### Step 4. Specify API behavior next to the feature
**File: `~/code101/python201/lesson08/probe.py`**
```python
from fastapi.testclient import TestClient

from app import create_app


if __name__ == "__main__":
    with TestClient(create_app()) as client:
        created = client.post("/notes", json={"title": " Read docs "})
        print(created.status_code, created.json())
        missing = client.get("/notes/999")
        print(missing.status_code, missing.json()["detail"])
        print(client.post("/notes", json={"title": " "}).status_code)
```
`TestClient` calls the application in process without binding a network port. Its context manager also supports application startup/shutdown. `json=` encodes a request body; `.status_code` and `.json()` inspect the response.

**File: `~/code101/python201/lesson08/test_app.py`**
```python
import unittest

from fastapi.testclient import TestClient

from app import create_app


class ApiTests(unittest.TestCase):
    def test_create_read_and_output_filter(self) -> None:
        with TestClient(create_app()) as client:
            response = client.post("/notes", json={"title": " Read docs "})
            self.assertEqual(response.status_code, 201)
            self.assertEqual(response.json(), {"id": 1, "title": "Read docs"})
            self.assertEqual(client.get("/notes/1").json(), response.json())

    def test_missing(self) -> None:
        with TestClient(create_app()) as client:
            self.assertEqual(client.get("/notes/1").status_code, 404)

    def test_invalid_input(self) -> None:
        with TestClient(create_app()) as client:
            for payload in ({"title": " "}, {"title": "x" * 121}, {"title": "A", "audit_label": "public"}):
                with self.subTest(payload=payload):
                    self.assertEqual(client.post("/notes", json=payload).status_code, 422)

    def test_factories_do_not_share_data(self) -> None:
        with TestClient(create_app()) as first, TestClient(create_app()) as second:
            first.post("/notes", json={"title": "Private to first app"})
            self.assertEqual(second.get("/notes/1").status_code, 404)
```
`subTest` reports each invalid payload separately within one unittest method. We assert the complete response shape, so leaking an internal field is a failing contract, not just an unnoticed extra key. Factory isolation is checked explicitly.

### Step 5. Predict before you run
Will the POST response contain `audit_label`? Will the blank-title request reach `Repository.add`? What does a brand-new second application know about the first app's note?

## Run it
First inspect deterministic behavior without a server:
**PowerShell - folder: `~/code101/python201/lesson08`**
```powershell
& ./.venv/Scripts/python.exe probe.py
```

**macOS/Linux - folder: `~/code101/python201/lesson08`**
```bash
.venv/bin/python probe.py
```
Expected output:
```text
201 {'id': 1, 'title': 'Read docs'}
404 note not found
422
```
**PowerShell - folder: `~/code101/python201/lesson08`**
```powershell
& ./.venv/Scripts/python.exe -m unittest -v
```

**macOS/Linux - folder: `~/code101/python201/lesson08`**
```bash
.venv/bin/python -m unittest -v
```
Expected outcome: four test methods listed with `ok` (the input test runs three subcases inside it), then `Ran 4 tests in` and a time, and `OK`.

Now start one local server; keep this terminal open:
**PowerShell - folder: `~/code101/python201/lesson08`**
```powershell
& ./.venv/Scripts/python.exe -m uvicorn app:create_app --factory --host 127.0.0.1 --port 8008
```

**macOS/Linux - folder: `~/code101/python201/lesson08`**
```bash
.venv/bin/python -m uvicorn app:create_app --factory --host 127.0.0.1 --port 8008
```
Expected result: the terminal stays busy (no prompt) and prints startup lines ending with `Uvicorn running on http://127.0.0.1:8008 (Press CTRL+C to quit)`. Process IDs and log formatting vary. `app:create_app` selects the module and factory; `--factory` calls it once to obtain an app. Loopback (`127.0.0.1`) prevents LAN exposure. There is deliberately no `--reload` or multi-worker configuration. If it prints an error that the address is already in use, another program owns port 8008: see "Common mistakes".

In a browser open `http://127.0.0.1:8008/docs`. Expand **POST /notes**, choose **Try it out**, replace the request body with the following and choose **Execute**.

**Request body - Swagger editor for `POST /notes`:**
```json
{"title": "Read docs"}
```
Expected response in this fresh server process: HTTP 201 and `{"id":1,"title":"Read docs"}` (whitespace formatting may differ). Expand **GET /notes/{note_id}**, choose **Try it out**, enter `1` and execute: expect the same public fields with HTTP 200. Try ID `999`: expect HTTP 404 with `{"detail":"note not found"}`. Try a blank title (`" "`) in POST: expect HTTP 422 and a JSON body whose `detail` list names the failing field; its exact text depends on the Pydantic version, so do not compare it. Reloading the browser does not reset storage; restarting this server does.

The interactive documentation is a framework-provided page, not part of this lesson's code. Return to the server terminal and press **Ctrl+C** to stop it. Expected result: it prints shutdown lines and returns to the prompt. This also discards its in-memory notes.

## How it works
FastAPI parses the path/body and resolves dependencies before invoking the handler. Pydantic rejects invalid input. The repository produces an entity; the response model validates and filters its public representation. HTTP exceptions describe expected client-facing outcomes without exposing a Python traceback.

**Structure (Mermaid):**
```mermaid
flowchart LR
    A[HTTP JSON] --> B[NoteCreate DTO]
    B --> C[Route and injected repository]
    C --> D[Note entity]
    D --> E[NoteRead response model]
    E --> F[Public JSON]
```
> **Why this, not that?** Returning a dedicated response model protects the external contract from internal changes. Returning the entity's entire `__dict__` would couple storage details to clients. A DTO is not automatically a rich business model; keep domain rules separate when the application grows. Use a simple function instead of HTTP when no remote boundary is needed.

Common misconception: a correct input model is also the correct output model. Creation does not accept a server-owned ID, while a response should include it. Internal metadata should appear in neither input nor output just because it exists on an entity.

## Try it
1. **Guided:** complete a small route's explicit found/missing behavior. The starter fails safely until implemented.
Without the pack, create `try08` inside this lesson folder and create the starter below there. With the pack, **instead** copy the `exercise/starter` folder itself into this lesson folder and rename the copy `try08`. Do not copy it *into* an existing `try08`: the file must be `lesson08/try08/exercise.py`, not `try08/starter/exercise.py`. Keep the original starter unchanged. Run from the lesson root with the command below. Until you finish the TODO it stops with `NotImplementedError: complete the route`.
**File: `~/code101/python201/lesson08/try08/exercise.py`**
```python
from fastapi import FastAPI, HTTPException
from fastapi.testclient import TestClient

app = FastAPI()
notes = {1: "Read docs"}


@app.get("/notes/{note_id}")
def read_note(note_id: int) -> dict[str, str]:
    # TODO: return a title or raise HTTPException with status 404.
    raise NotImplementedError("complete the route")


with TestClient(app) as client:
    assert client.get("/notes/1").json() == {"title": "Read docs"}
    assert client.get("/notes/2").status_code == 404
print("found: 200; missing: 404")
```
**PowerShell - folder: `~/code101/python201/lesson08`**
```powershell
& ./.venv/Scripts/python.exe try08/exercise.py
```

**macOS/Linux - folder: `~/code101/python201/lesson08`**
```bash
.venv/bin/python try08/exercise.py
```
Expected completed output:
```text
found: 200; missing: 404
```
2. **Change:** request `/notes/abc` (a noninteger path value) and assert its status code is 422. Do not compare a full version-sensitive error message.
3. **Stretch (optional):** design a public output DTO if the internal note later stores an owner and an audit timestamp. State which fields should remain internal and why.

<details><summary>Solution to the guided rung</summary>

**File: `~/code101/python201/lesson08/try08/exercise.py`**
```python
from fastapi import FastAPI, HTTPException
from fastapi.testclient import TestClient

app = FastAPI()
notes = {1: "Read docs"}


@app.get("/notes/{note_id}")
def read_note(note_id: int) -> dict[str, str]:
    if note_id not in notes:
        raise HTTPException(status_code=404, detail="note not found")
    return {"title": notes[note_id]}


with TestClient(app) as client:
    assert client.get("/notes/1").json() == {"title": "Read docs"}
    assert client.get("/notes/2").status_code == 404
print("found: 200; missing: 404")
```
The route raises a deliberate not-found response rather than letting dictionary lookup become an internal server error.
</details>

## Check yourself
1. Why are `NoteCreate`, `Note` and `NoteRead` different classes?
   <details><summary>Answer</summary>They describe accepted input, internal identity/state, and allowed public output, respectively.</details>
2. What is wrong with `Depends(get_repository())` here?
   <details><summary>Answer</summary>It calls the function at definition time instead of giving FastAPI the callable to resolve per request.</details>
3. Does TestClient prove Uvicorn is reachable on port 8008?
   <details><summary>Answer</summary>No. It tests the in-process application, not network binding, proxies or deployment setup.</details>

## Common mistakes
| Symptom or typical message | Cause | Fix |
|---|---|---|
| `Error loading ASGI app. Could not import module "app"` | Ran from the wrong folder or named the file differently | Return to `lesson08`, save `app.py` and use the exact import string. |
| Browser cannot connect | Server stopped, wrong port or failed startup | Read the server terminal's output; open the page only after the `Uvicorn running on` line appears. |
| `[Errno 10048]` (Windows) or `[Errno 98] Address already in use` (Linux, macOS: `[Errno 48]`) | Another program uses port 8008, often an earlier server you did not stop | Press Ctrl+C in the old terminal, or find the owner: `Get-NetTCPConnection -LocalPort 8008` (PowerShell) or `lsof -i :8008` (macOS, Linux). As an alternative use `--port 8009` and open `/docs` on that port. |
| HTTP 422 for a seemingly valid title | Unknown input field or overlength/blank text | Send only the declared DTO fields and inspect the response's field location. |
| Notes disappear after restart | Memory is not persistent storage | This is deliberate; lesson 09 introduces a database. |

## Best practice
Declare an explicit output contract and filter internal fields rather than returning everything stored. Source: FastAPI, [Response model](https://fastapi.tiangolo.com/tutorial/response-model/) and [Dependencies](https://fastapi.tiangolo.com/tutorial/dependencies/).

## Going further
- [FastAPI testing](https://fastapi.tiangolo.com/tutorial/testing/); [Uvicorn 0.34.2 official settings](https://github.com/encode/uvicorn/blob/0.34.2/docs/settings.md).
- The full [Python backend capstone](https://github.com/Uee03/Code101/tree/main/capstones/backend-python) adds a larger contract, real identity and deployment boundaries.

## Summary
- You separated request DTOs, entities and response models.
- You injected storage and returned deliberate validation/not-found responses.
- You specified in-process tests and a local Uvicorn workflow.

## Next lesson
[09. Data with SQLAlchemy 2 and a stored procedure](09-sqlalchemy-and-stored-procedures.md): persist data and own transactions explicitly.
