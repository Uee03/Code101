# Python cheat sheet

> **Written for:** Python 3.12 or newer (the author machine runs 3.15.2). Level 201 pins: uv 0.6.14, mypy 1.15.0, Pydantic 2.11.3, FastAPI 0.115.12, Uvicorn 0.34.2, SQLAlchemy 2.0.40, psycopg 3.2.6, PyJWT 2.10.1, pytest 8.3.5. Official docs: [Python docs](https://docs.python.org/3/), [uv](https://docs.astral.sh/uv/), [FastAPI](https://fastapi.tiangolo.com/), [SQLAlchemy 2.0](https://docs.sqlalchemy.org/en/20/).

## Run, environments, tools

| I want to | Command |
|-----------|---------|
| Run a file | `python app.py` |
| Make a virtual environment | `python -m venv .venv` |
| Use it without activating | `.venv\Scripts\python.exe -m pip install <pkg>` (Windows) / `.venv/bin/python -m pip install <pkg>` |
| Lock, install, run with uv | `uv lock`, `uv sync`, `uv run --locked pytest -q` |
| Build a package | `uv build` (or `python -m build`) |
| Unit tests (101) / pytest (201) | `python -m unittest discover` / `python -m pytest -q` |
| Type check / lint | `python -m mypy src` / `python -m ruff check` |
| Start a FastAPI app | `python -m uvicorn app:create_app --factory --host 127.0.0.1` |

## Everyday syntax

```python
name = input("Name: ")              # always a str; convert with int(), float()
total = sum(x * 2 for x in nums if x > 0)
scores = {"ana": 3}                 # dict
scores.get("bo", 0)                 # default instead of KeyError
for i, item in enumerate(items, start=1): ...
print(f"{name!r}: {total:.2f}")     # f-string, 2 decimals

def area(w: float, h: float = 1.0) -> float:    # type hints are checked by mypy, not at run time
    return w * h

try:
    n = int(text)
except ValueError as err:
    raise ValueError("amount must be a number") from err
```

| Need | Use |
|------|-----|
| Read/write a file | `with open(path, encoding="utf-8") as f:` or `pathlib.Path(p).read_text(encoding="utf-8")` |
| Data holder | `@dataclass(frozen=True)` |
| Structural interface | `typing.Protocol` |
| Optional value | `str \| None`, then check before use |
| Wrap a function | `@functools.wraps(fn)` on the inner wrapper |
| Setup/cleanup | `with` or `@contextlib.contextmanager` |
| Lazy sequence | generator: `yield` |

## async

```python
async def main() -> None:
    async with asyncio.TaskGroup() as tg:
        t1 = tg.create_task(fetch("a"))
        t2 = tg.create_task(fetch("b"))
    print(t1.result(), t2.result())

asyncio.run(main())                 # one top-level runner
```

`await` every coroutine, or wrap it in a task you own; use `asyncio.timeout(5)` around slow calls.

## FastAPI, SQL, tests

```python
@app.get("/notes/{note_id}", response_model=NoteOut)
def read(note_id: int, db: Annotated[Session, Depends(get_db)]) -> NoteOut:
    row = db.get(Note, note_id)
    if row is None:
        raise HTTPException(status_code=404, detail="Note not found")
    return row

db.execute(text("SELECT * FROM notes WHERE id = :id"), {"id": note_id})   # parameters, never f-strings
```

Test with `TestClient(app)` and `client.get(...)`. Read secrets from the environment (Pydantic settings), keep `.env` out of Git.

## Common mistakes

> - **Python cannot find a module or file**: you are in the wrong folder; check `Get-Location` / `pwd` and the filename.
> - **Unawaited-coroutine warning**: `await` it or create an owned task. `asyncio.run` inside a running loop fails: `await` instead.
> - **Decorated function returns `None`**: the wrapper must `return fn(*args, **kwargs)`; add `functools.wraps`.
> - **A generator is empty the second time**: it is used up; build a new one or store a list.
> - **Import works in one folder only / command not found**: use the project's `.venv` interpreter (or `uv run`), not a global one.

**Learn it:** [Hello, Python](../../tutorials/python/101-zero-to-hero/phase-1-foundations/01-hello-python.md), [Functions](../../tutorials/python/101-zero-to-hero/phase-2-building-blocks/06-functions.md), [Handling errors](../../tutorials/python/101-zero-to-hero/phase-3-real-programs/09-handling-errors.md), [Type hints and mypy](../../tutorials/python/201-hero-to-super-hero/phase-1-core-skills/02-type-hints-and-mypy.md), [async and asyncio](../../tutorials/python/201-hero-to-super-hero/phase-2-concurrency-and-packaging/05-async-and-asyncio.md), [Packaging with uv](../../tutorials/python/201-hero-to-super-hero/phase-2-concurrency-and-packaging/06-packaging-with-uv.md), [First FastAPI service](../../tutorials/python/201-hero-to-super-hero/phase-3-apis-and-data/08-your-first-fastapi-service.md), [SQLAlchemy](../../tutorials/python/201-hero-to-super-hero/phase-3-apis-and-data/09-sqlalchemy-and-stored-procedures.md). Terms: [Python glossary](../../tutorials/python/GLOSSARY.md).
