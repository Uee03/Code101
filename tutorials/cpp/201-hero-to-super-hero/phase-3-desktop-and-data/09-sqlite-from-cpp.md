---
track: cpp
level: 201
phase: 3
phase_name: desktop-and-data
lesson: "09"
title: "SQLite from C++"
time: 90 min
prerequisites: [cpp-101, cpp-201-05, cpp-201-06, cpp-201-07]
versions: { cmake: "3.28 or newer", cxx: "C++20", vcpkg-baseline: "9eec002df1cd109f8f104cd966a763daf9751489 (release 2026.10.16)", sqlite3: "3.53.4 (at the baseline)", tl-expected: "1.3.1 (at the baseline)" }
verified: 2026-12-06 on Windows 11, MSVC 19.52, CMake 4.3.1
source: source/cpp/201-hero-to-super-hero/phase-3-desktop-and-data/09-sqlite-from-cpp/
assets: []
---

# 09. SQLite from C++


## What you will be able to do
By the end of this lesson you will be able to:
- wrap the SQLite C API in small RAII classes (`unique_ptr` with a custom deleter) so that nothing leaks;
- insert, read, update and delete rows with prepared statements and **bound parameters**;
- group several changes into an all-or-nothing transaction object;
- explain why bound parameters (and not string concatenation) stop SQL injection.

## Recap
1. In lesson 05, how do you make a `unique_ptr` call `sqlite3_close` instead of `delete`?
   <details><summary>Answer</summary>Give it a custom deleter type: <code>std::unique_ptr&lt;sqlite3, Closer&gt;</code> where <code>Closer::operator()</code> calls the C function.</details>
2. In lesson 06, what does a function return for an ordinary failure such as text that is not a number?
   <details><summary>Answer</summary>An error value (<code>std::unexpected</code> inside a <code>std::expected</code>); an expected, ordinary failure is returned, not thrown. Opening a database file can fail the same way.</details>
3. In lesson 02, why is passing a `std::string_view` to a C function that wants a C string risky?
   <details><summary>Answer</summary>A view does not have to end with <code>'\0'</code>, and an empty view can hold a null pointer.</details>

## Why it matters
A notebook of index cards in a box beats a pile of loose papers: you can find a card quickly, add one, remove one, and the box stays tidy even if you drop it halfway through filing. **SQLite** is that box inside your program: a database engine in a library, stored in one file, with no server to install or run, and transactions that keep the file consistent even when the power fails. It is the standard choice for desktop and mobile apps (browsers, phones and many editors use it). Its API is C, so in C++ you wrap it once in small classes and then never touch the raw calls again. This is also where the security lesson lives: **data typed by a person must never be pasted into SQL text**.

## What you will build
A console program with a `NoteStore` class over an in-memory SQLite database. It adds notes (one batch is all-or-nothing), pins, deletes and lists them, and stores a title that looks like an attack (`x'); DROP TABLE notes; --`) as plain text. Lesson 11 puts a desktop window on top of the same classes.

## Before you start
- Recommended: lessons 02 and 05 to 08 (views, ownership, errors, vcpkg and presets).
- Tools from [lesson 07](../phase-2-tools-and-quality/07-vcpkg-and-cmake-presets.md#before-you-start): compiler, CMake 3.28 or newer, Git, vcpkg and (Linux, macOS) Ninja. Quick check in a new terminal: `cmake --version`, `git --version`, and `echo $env:VCPKG_ROOT` (Windows PowerShell) or `echo "$VCPKG_ROOT"` (macOS/Linux) must print your vcpkg folder. If something fails, follow lesson 07, Step 1.
- New library in this lesson:

| Library | Version | Why you need it | Install | Check | Expected output |
|---|---|---|---|---|---|
| SQLite (C library) | 3.53.4 (chosen by the vcpkg baseline) | The embedded database; one file, no server | Nothing to install by hand: `sqlite3` in `vcpkg.json` (Step 2) makes vcpkg compile it during the first configure. A system SQLite is not used | The configure output lists `sqlite3:<triplet>@3.53.4` (typical) | The line appears during the first configure; later ones reuse it |

  Official pages: https://www.sqlite.org/download.html (not needed for this lesson), vcpkg port: https://github.com/microsoft/vcpkg/tree/master/ports/sqlite3.
- Time: 90 minutes, in two sittings: take a break after Step 4 (the wrapper classes) and do Steps 5 to 7, Run it and the exercise later.
- Versions: baseline `9eec002df1cd109f8f104cd966a763daf9751489` (vcpkg release 2026.10.16, the same as the capstone). Read from the baseline commit's port files: `sqlite3` 3.53.4 and `tl-expected` 1.3.1; vcpkg prints the versions it really installs.
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/cpp/201-hero-to-super-hero/phase-3-desktop-and-data/09-sqlite-from-cpp/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).
- `CMakePresets.json` is the same file as in [lesson 07](../phase-2-tools-and-quality/07-vcpkg-and-cmake-presets.md#step-5-write-cmakepresetsjson) (Step 5); Step 1 below copies it unchanged.

## Steps

### Step 1. Create the project folder
**File: terminal (not a saved file), Windows PowerShell**
```powershell
New-Item -ItemType Directory -Force -Path "$HOME/code101/cpp201/lesson09/src/core", "$HOME/code101/cpp201/lesson09/src/db", "$HOME/code101/cpp201/lesson09/src/notes" | Out-Null
Set-Location "$HOME/code101/cpp201/lesson09"
Copy-Item "$HOME/code101/cpp201/lesson07/CMakePresets.json" .
```

**File: terminal (not a saved file), macOS/Linux**
```bash
mkdir -p "$HOME/code101/cpp201/lesson09/src/core" "$HOME/code101/cpp201/lesson09/src/db" "$HOME/code101/cpp201/lesson09/src/notes"
cd "$HOME/code101/cpp201/lesson09"
cp "$HOME/code101/cpp201/lesson07/CMakePresets.json" .
```
What you see: no output. Check with `Get-ChildItem` (PowerShell) or `ls` (macOS/Linux): it lists `CMakePresets.json` and `src`. If you did not keep a `lesson07` folder (or you extended it in lesson 08, which also works), create `CMakePresets.json` from lesson 07 Step 5 instead. Open only `lesson09` in VS Code (**File > Open Folder**, choose `lesson09`, then **Terminal > New Terminal**). Create every file below in that folder (hover over a folder name in the Explorer and choose **New File**), paste its text and save it.

### Step 2. The manifest, the build recipe and `.gitignore`
**File: `vcpkg.json`**
```json
{
  "$schema": "https://raw.githubusercontent.com/microsoft/vcpkg-tool/main/docs/vcpkg.schema.json",
  "name": "notes-db",
  "version": "0.1.0",
  "builtin-baseline": "9eec002df1cd109f8f104cd966a763daf9751489",
  "dependencies": [
    "sqlite3",
    "tl-expected"
  ]
}
```
The package is called `sqlite3` in vcpkg.

**File: `CMakeLists.txt`**
```cmake
cmake_minimum_required(VERSION 3.28)
project(notes_db VERSION 0.1.0 LANGUAGES CXX)

set(CMAKE_CXX_STANDARD 20)
set(CMAKE_CXX_STANDARD_REQUIRED ON)
set(CMAKE_CXX_EXTENSIONS OFF)
set(CMAKE_RUNTIME_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/$<1:out>")

find_package(unofficial-sqlite3 CONFIG REQUIRED)
find_package(tl-expected CONFIG REQUIRED)

add_library(warnings INTERFACE)
target_compile_options(warnings INTERFACE
    "$<$<CXX_COMPILER_ID:MSVC>:/W4;/permissive-;/utf-8>"
    "$<$<NOT:$<CXX_COMPILER_ID:MSVC>>:-Wall;-Wextra;-Wpedantic>")

add_library(notes_core STATIC src/db/Sqlite.cpp src/notes/NoteStore.cpp)
target_include_directories(notes_core PUBLIC src)
target_link_libraries(notes_core PUBLIC warnings tl::expected unofficial::sqlite3::sqlite3)

add_executable(notes_db src/main.cpp)
target_link_libraries(notes_db PRIVATE notes_core)
```
The vcpkg SQLite port exports its CMake package as `unofficial-sqlite3` with the target `unofficial::sqlite3::sqlite3` ("unofficial" because SQLite itself does not ship a CMake package). The rest is lesson 07's pattern: a static library `notes_core` that the program (and, in lesson 11, the tests and the app) link.

**File: `.gitignore`**
```text
build/
vcpkg_installed/
CMakeUserPresets.json
*.log
*.db
.vs/
.idea/
.cache/
```
`*.db` keeps database files out of Git: they hold user data.

### Step 3. One error type for the whole program
**File: `src/core/Result.hpp`**
```cpp
#pragma once

#include <tl/expected.hpp>

#include <string>
#include <utility>

namespace notes {

enum class ErrorKind { Invalid, NotFound, Database };

struct Error {
    ErrorKind kind;
    std::string message;
};

// tl::expected has the interface of C++23 std::expected and works with C++20.
template <class T>
using Result = tl::expected<T, Error>;

[[nodiscard]] inline tl::unexpected<Error> fail(ErrorKind kind, std::string message) {
    return tl::make_unexpected(Error{kind, std::move(message)});
}

// Passes the error of a failed result on to the caller: `return propagate(result);`.
template <class T>
[[nodiscard]] tl::unexpected<Error> propagate(Result<T>& failed) {
    return tl::make_unexpected(std::move(failed.error()));
}

}  // namespace notes
```
Every layer returns `Result<T>`. `fail` builds an error in one line. `propagate` is the C++ answer to Rust's `?`: when a call failed, `return propagate(result);` moves its error into the caller's return value. (A macro could hide the `if`, but a visible `if` is easier to read and debug.)

### Step 4. Wrap the SQLite C API
**File: `src/db/Sqlite.hpp`**
```cpp
#pragma once

#include "core/Result.hpp"

#include <sqlite3.h>

#include <memory>
#include <string>
#include <string_view>
#include <utility>

namespace notes {

// One prepared statement. It borrows the connection that created it, so it must not outlive its Database.
class Statement {
public:
    [[nodiscard]] Result<void> bindText(int index, std::string_view value);
    [[nodiscard]] Result<void> bindInt(int index, long long value);
    // true: a row is ready to read; false: the statement is finished.
    [[nodiscard]] Result<bool> step();
    [[nodiscard]] long long columnInt(int index) const;
    [[nodiscard]] std::string columnText(int index) const;

private:
    friend class Database;

    struct Finalizer {
        void operator()(sqlite3_stmt* statement) const noexcept { sqlite3_finalize(statement); }
    };

    Statement(sqlite3* connection, sqlite3_stmt* statement) : connection_{connection}, statement_{statement} {}

    sqlite3* connection_;  // not owned
    std::unique_ptr<sqlite3_stmt, Finalizer> statement_;
};

class Database {
public:
    // The path ":memory:" opens a private database that disappears when it is closed (used by tests).
    [[nodiscard]] static Result<Database> open(const std::string& path);

    [[nodiscard]] Result<void> execute(std::string_view sql);
    [[nodiscard]] Result<Statement> prepare(std::string_view sql);
    [[nodiscard]] long long lastInsertRowId() const noexcept;
    [[nodiscard]] int changes() const noexcept;

private:
    struct Closer {
        void operator()(sqlite3* connection) const noexcept { sqlite3_close(connection); }
    };

    explicit Database(sqlite3* connection) : connection_{connection} {}

    std::unique_ptr<sqlite3, Closer> connection_;
};

// BEGIN ... COMMIT as an object: leaving the scope without calling commit() rolls the changes back.
class Transaction {
public:
    [[nodiscard]] static Result<Transaction> begin(Database& database);

    Transaction(Transaction&& other) noexcept : database_{std::exchange(other.database_, nullptr)} {}
    Transaction(const Transaction&) = delete;
    Transaction& operator=(const Transaction&) = delete;
    Transaction& operator=(Transaction&&) = delete;
    ~Transaction();

    [[nodiscard]] Result<void> commit();

private:
    explicit Transaction(Database* database) noexcept : database_{database} {}

    Database* database_;  // null once committed or moved from
};

}  // namespace notes
```
Read it as three small owners. `Database` owns the connection (`sqlite3*`) and closes it automatically; `Statement` owns a prepared statement (`sqlite3_stmt*`) and finalises it; `Transaction` owns "an open transaction" and rolls it back unless told to commit. Their constructors are private, so the only way to get one is through a function that returns a `Result`, and the compiler writes their move operations (the copy is deleted by `unique_ptr`). The classes do not throw on their own; every failure is a `Result`.

**File: `src/db/Sqlite.cpp`**
```cpp
#include "db/Sqlite.hpp"

namespace notes {
namespace {

Error sqliteError(sqlite3* connection, std::string_view context) {
    std::string message{context};
    message += ": ";
    message += sqlite3_errmsg(connection);
    return Error{ErrorKind::Database, std::move(message)};
}

}  // namespace

Result<void> Statement::bindText(int index, std::string_view value) {
    // An empty string_view may hold a null pointer, which SQLite would store as NULL.
    const char* text = value.empty() ? "" : value.data();
    const int code = sqlite3_bind_text64(statement_.get(), index, text, static_cast<sqlite3_uint64>(value.size()),
                                         SQLITE_TRANSIENT, SQLITE_UTF8);
    if (code != SQLITE_OK) {
        return tl::make_unexpected(sqliteError(connection_, "bind text"));
    }
    return {};
}

Result<void> Statement::bindInt(int index, long long value) {
    if (sqlite3_bind_int64(statement_.get(), index, value) != SQLITE_OK) {
        return tl::make_unexpected(sqliteError(connection_, "bind integer"));
    }
    return {};
}

Result<bool> Statement::step() {
    const int code = sqlite3_step(statement_.get());
    if (code == SQLITE_ROW) {
        return true;
    }
    if (code == SQLITE_DONE) {
        return false;
    }
    return tl::make_unexpected(sqliteError(connection_, "step"));
}

long long Statement::columnInt(int index) const {
    return sqlite3_column_int64(statement_.get(), index);
}

std::string Statement::columnText(int index) const {
    const unsigned char* text = sqlite3_column_text(statement_.get(), index);
    if (text == nullptr) {
        return {};
    }
    const int size = sqlite3_column_bytes(statement_.get(), index);
    return std::string{reinterpret_cast<const char*>(text), static_cast<std::size_t>(size)};
}

Result<Database> Database::open(const std::string& path) {
    sqlite3* raw = nullptr;
    const int flags = SQLITE_OPEN_READWRITE | SQLITE_OPEN_CREATE | SQLITE_OPEN_FULLMUTEX;
    const int code = sqlite3_open_v2(path.c_str(), &raw, flags, nullptr);
    // Even a failed open can hand out a connection object that must be closed, so wrap it first.
    Database database{raw};
    if (code != SQLITE_OK) {
        return tl::make_unexpected(sqliteError(raw, "open"));
    }
    sqlite3_busy_timeout(raw, 2000);
    if (auto pragma = database.execute("PRAGMA foreign_keys = ON"); !pragma) {
        return propagate(pragma);
    }
    return database;
}

Result<void> Database::execute(std::string_view sql) {
    const std::string text{sql};
    char* message = nullptr;
    const int code = sqlite3_exec(connection_.get(), text.c_str(), nullptr, nullptr, &message);
    if (code != SQLITE_OK) {
        const std::string detail = message != nullptr ? message : "unknown error";
        sqlite3_free(message);
        return fail(ErrorKind::Database, "exec: " + detail);
    }
    return {};
}

Result<Statement> Database::prepare(std::string_view sql) {
    sqlite3_stmt* raw = nullptr;
    const int code = sqlite3_prepare_v2(connection_.get(), sql.data(), static_cast<int>(sql.size()), &raw, nullptr);
    if (code != SQLITE_OK) {
        return tl::make_unexpected(sqliteError(connection_.get(), "prepare"));
    }
    return Statement{connection_.get(), raw};
}

long long Database::lastInsertRowId() const noexcept {
    return sqlite3_last_insert_rowid(connection_.get());
}

int Database::changes() const noexcept {
    return sqlite3_changes(connection_.get());
}

Result<Transaction> Transaction::begin(Database& database) {
    if (auto started = database.execute("BEGIN IMMEDIATE"); !started) {
        return propagate(started);
    }
    return Transaction{&database};
}

Transaction::~Transaction() {
    if (database_ != nullptr) {
        (void)database_->execute("ROLLBACK");
    }
}

Result<void> Transaction::commit() {
    if (auto done = database_->execute("COMMIT"); !done) {
        return propagate(done);
    }
    database_ = nullptr;
    return {};
}

}  // namespace notes
```
Walk through the important calls (all documented at https://www.sqlite.org/c3ref/):
- `sqlite3_open_v2` with `READWRITE | CREATE` opens the file or creates it; `FULLMUTEX` lets several threads share the connection safely (calls are serialised). The connection is wrapped *before* the result is checked, because a failed open can still return an object that must be closed.
- `sqlite3_busy_timeout(raw, 2000)` makes SQLite wait up to 2 seconds when another connection holds a lock, instead of failing at once. `PRAGMA foreign_keys = ON` switches on foreign key checks for this connection (SQLite leaves them off by default; this lesson has no foreign keys yet, but the habit is right).
- `sqlite3_prepare_v2` compiles SQL text into a statement. The SQL contains placeholders (`?1`, `?2`) instead of values. `sqlite3_bind_text64` and `sqlite3_bind_int64` then give each placeholder a *value*, which SQLite stores as data and never parses as SQL. `SQLITE_TRANSIENT` tells SQLite to copy the text, because our string may disappear right after the call.
- `sqlite3_step` runs the statement: `SQLITE_ROW` means a row is ready, `SQLITE_DONE` means finished, anything else is an error. `sqlite3_column_text` returns a pointer owned by SQLite that is valid only until the next step; the code copies it into a `std::string` straight away (and asks for the byte count *after* asking for the text, as the documentation requires).
- `sqlite3_changes` is how many rows the last `INSERT`, `UPDATE` or `DELETE` touched; zero rows means "no such id".
- `Transaction::begin` sends `BEGIN IMMEDIATE`; the destructor sends `ROLLBACK` unless `commit()` ran. Because a destructor runs when an error return leaves the scope, "forgot to roll back" cannot happen. `(void)` states that we ignore a failed rollback on purpose: the destructor has nowhere to report it.

### Step 5. Validation
**File: `src/notes/Validation.hpp`**
```cpp
#pragma once

#include "core/Result.hpp"

#include <cstddef>
#include <string_view>

namespace notes {

constexpr std::size_t kMaxTitleBytes = 100;
constexpr std::size_t kMaxBodyBytes = 10'000;

[[nodiscard]] inline Result<void> validateNote(std::string_view title, std::string_view body) {
    if (title.empty()) {
        return fail(ErrorKind::Invalid, "title must not be empty");
    }
    if (title.size() > kMaxTitleBytes) {
        return fail(ErrorKind::Invalid, "title is longer than 100 bytes");
    }
    if (body.size() > kMaxBodyBytes) {
        return fail(ErrorKind::Invalid, "body is longer than 10000 bytes");
    }
    return {};
}

}  // namespace notes
```
Validation is the first line of defence (clear messages for the person); the `CHECK` rules in the table below are the second (the database refuses bad data even if a bug skips this function). `10'000` is a digit separator; the compiler ignores the quote.

### Step 6. The store
**File: `src/notes/NoteStore.hpp`**
```cpp
#pragma once

#include "core/Result.hpp"
#include "db/Sqlite.hpp"

#include <span>
#include <string>
#include <string_view>
#include <utility>
#include <vector>

namespace notes {

struct Note {
    long long id{};
    std::string title;
    std::string body;
    bool pinned{false};
};

struct NewNote {
    std::string title;
    std::string body;
};

class NoteStore {
public:
    // Use ":memory:" for a throw-away database or a file path for a saved one.
    [[nodiscard]] static Result<NoteStore> open(const std::string& path);

    [[nodiscard]] Result<Note> add(std::string_view title, std::string_view body);
    // All or nothing: when one note is invalid, none of them is stored.
    [[nodiscard]] Result<void> addAll(std::span<const NewNote> notes);
    // Pinned notes first, then by id.
    [[nodiscard]] Result<std::vector<Note>> list();
    [[nodiscard]] Result<void> setPinned(long long id, bool pinned);
    [[nodiscard]] Result<void> remove(long long id);

private:
    explicit NoteStore(Database database) : database_{std::move(database)} {}

    Database database_;
};

}  // namespace notes
```

**File: `src/notes/NoteStore.cpp`**
```cpp
#include "notes/NoteStore.hpp"

#include "notes/Validation.hpp"

namespace notes {

Result<NoteStore> NoteStore::open(const std::string& path) {
    auto database = Database::open(path);
    if (!database) {
        return propagate(database);
    }
    auto created = database->execute(
        "CREATE TABLE IF NOT EXISTS notes ("
        "id INTEGER PRIMARY KEY, "
        "title TEXT NOT NULL CHECK (length(title) > 0), "
        "body TEXT NOT NULL, "
        "pinned INTEGER NOT NULL DEFAULT 0 CHECK (pinned IN (0, 1)))");
    if (!created) {
        return propagate(created);
    }
    return NoteStore{std::move(*database)};
}

Result<Note> NoteStore::add(std::string_view title, std::string_view body) {
    if (auto valid = validateNote(title, body); !valid) {
        return propagate(valid);
    }
    auto statement = database_.prepare("INSERT INTO notes (title, body) VALUES (?1, ?2)");
    if (!statement) {
        return propagate(statement);
    }
    if (auto bound = statement->bindText(1, title); !bound) {
        return propagate(bound);
    }
    if (auto bound = statement->bindText(2, body); !bound) {
        return propagate(bound);
    }
    if (auto stepped = statement->step(); !stepped) {
        return propagate(stepped);
    }
    return Note{database_.lastInsertRowId(), std::string{title}, std::string{body}, false};
}

Result<void> NoteStore::addAll(std::span<const NewNote> notes) {
    auto transaction = Transaction::begin(database_);
    if (!transaction) {
        return propagate(transaction);
    }
    for (const NewNote& note : notes) {
        auto added = add(note.title, note.body);
        if (!added) {
            return propagate(added);  // the Transaction destructor rolls everything back
        }
    }
    return transaction->commit();
}

Result<std::vector<Note>> NoteStore::list() {
    auto statement = database_.prepare("SELECT id, title, body, pinned FROM notes ORDER BY pinned DESC, id ASC");
    if (!statement) {
        return propagate(statement);
    }
    std::vector<Note> notes;
    while (true) {
        auto stepped = statement->step();
        if (!stepped) {
            return propagate(stepped);
        }
        if (!*stepped) {
            break;
        }
        notes.push_back(Note{statement->columnInt(0), statement->columnText(1), statement->columnText(2),
                             statement->columnInt(3) != 0});
    }
    return notes;
}

Result<void> NoteStore::setPinned(long long id, bool pinned) {
    auto statement = database_.prepare("UPDATE notes SET pinned = ?1 WHERE id = ?2");
    if (!statement) {
        return propagate(statement);
    }
    if (auto bound = statement->bindInt(1, pinned ? 1 : 0); !bound) {
        return propagate(bound);
    }
    if (auto bound = statement->bindInt(2, id); !bound) {
        return propagate(bound);
    }
    if (auto stepped = statement->step(); !stepped) {
        return propagate(stepped);
    }
    if (database_.changes() == 0) {
        return fail(ErrorKind::NotFound, "no note with that id");
    }
    return {};
}

Result<void> NoteStore::remove(long long id) {
    auto statement = database_.prepare("DELETE FROM notes WHERE id = ?1");
    if (!statement) {
        return propagate(statement);
    }
    if (auto bound = statement->bindInt(1, id); !bound) {
        return propagate(bound);
    }
    if (auto stepped = statement->step(); !stepped) {
        return propagate(stepped);
    }
    if (database_.changes() == 0) {
        return fail(ErrorKind::NotFound, "no note with that id");
    }
    return {};
}

}  // namespace notes
```
The table has constraints: `PRIMARY KEY` (SQLite then picks the next free number for `id` itself), `NOT NULL`, and two `CHECK` rules. The word `AUTOINCREMENT` is deliberately not used: plain `INTEGER PRIMARY KEY` already gives unique ids, and `AUTOINCREMENT` adds a bookkeeping table and cost that most programs do not need (see the SQLite documentation). `addAll` begins a transaction, adds every note, and commits only if all went well; an early `return propagate(...)` destroys `transaction`, whose destructor rolls back.

### Step 7. The program
**File: `src/main.cpp`**
```cpp
#include "notes/NoteStore.hpp"

#include <iostream>
#include <string_view>
#include <vector>

namespace {

template <class T>
void report(std::string_view label, const notes::Result<T>& result) {
    if (result) {
        std::cout << label << ": ok\n";
    } else {
        std::cout << label << ": failed (" << result.error().message << ")\n";
    }
}

}  // namespace

int main() {
    auto store = notes::NoteStore::open(":memory:");
    if (!store) {
        std::cerr << "cannot open the database: " << store.error().message << '\n';
        return 1;
    }

    const std::vector<notes::NewNote> starter{{"Shopping", "milk, eggs"}, {"Ideas", "learn SQLite"}, {"Hello", "wave"}};
    report("add three notes", store->addAll(starter));
    report("pin note 2", store->setPinned(2, true));

    const std::vector<notes::NewNote> broken{{"Good", "one"}, {"", "missing title"}};
    report("add a broken batch", store->addAll(broken));
    report("add a tricky title", store->add("x'); DROP TABLE notes; --", "stays text"));
    report("remove note 1", store->remove(1));
    report("remove note 99", store->remove(99));

    const auto all = store->list();
    if (!all) {
        std::cerr << "cannot list the notes: " << all.error().message << '\n';
        return 1;
    }
    for (const notes::Note& note : *all) {
        std::cout << note.id << (note.pinned ? " * " : "   ") << note.title << " | " << note.body << '\n';
    }
}
```

**Predict before you run:** (1) the broken batch has a valid note followed by an invalid one: will `Good` be in the final list? (2) What id will the tricky-title note get? (3) What will the list look like: which note comes first, and why?

## Run it
In `lesson09`, with your system's preset (Windows PowerShell shown; Linux uses `linux` and `linux-debug`, macOS `macos` and `macos-debug`):

**File: terminal (not a saved file)**
```text
cmake --preset windows
cmake --build --preset windows-debug
.\build\windows\out\notes_db.exe
```
(Linux: `./build/linux/out/notes_db`; macOS: `./build/macos/out/notes_db`.) The first configure installs SQLite (it compiles the amalgamation, a short step; the output lists `sqlite3` and `tl-expected`). The build ends without a line containing `error`.

Expected output (typical):

**File: terminal output (program output only, not a saved file)**
```text
add three notes: ok
pin note 2: ok
add a broken batch: failed (title must not be empty)
add a tricky title: ok
remove note 1: ok
remove note 99: failed (no note with that id)
2 * Ideas | learn SQLite
3   Hello | wave
4   x'); DROP TABLE notes; -- | stays text
```
`Good` is not in the list: the batch was rolled back. The tricky note got id 4, because SQLite chooses "largest id in the table plus one" and, after the rollback, the largest id is 3. The list shows the pinned note first and the others by id; note 1 was deleted. The table `notes` is still there, because the attack text was only ever *data*.

## How it works
1. **Layers.** `Sqlite.hpp` knows the C API and nothing about notes; `NoteStore` knows notes and SQL but no C calls; `main` knows neither. Replace SQLite with another database and only the first two change.
2. **Ownership of C handles.** Each raw pointer is owned by exactly one `unique_ptr` with a deleter from the moment it exists (lesson 05). `Statement` also holds the connection pointer for error messages: this is a *non-owning* pointer, and the comment documents the rule "a statement must not outlive its database". In `NoteStore` that holds because statements are local variables inside functions of an object that owns the database.
3. **Prepared statements and bound parameters.** The SQL text is fixed at compile time. Values travel separately through `bind...`. Therefore the title `x'); DROP TABLE notes; --` is a string like any other. If you built the SQL as `"INSERT ... VALUES ('" + title + "', ...)"`, the quote inside the title would end the string and the rest would run as SQL: **SQL injection**, one of the most common serious vulnerabilities. Never concatenate untrusted text into SQL; bind it. (Names of tables and columns cannot be bound; if you ever need a variable one, choose it from a fixed list in your code.)
4. **Transactions.** Without `BEGIN`/`COMMIT` every statement is its own transaction (and, for a file, its own write to disk: slow). Wrapping a batch is faster and gives all-or-nothing. The destructor-based rollback is the **strong exception-safety guarantee** from lesson 06 applied to a database.
5. **Constraints as a second guard.** The `CHECK` rules refuse bad data even from other programs or future bugs. Never rely on application checks alone for rules the data must obey.
6. **Return types.** `Result<bool>` from `step()` has two meanings in one type: error, or true/false for "row available". `Result<void>` means "success or an error". The `[[nodiscard]]` on every function makes the compiler warn if you ignore one.
7. **Where a real app stores the file.** `":memory:"` is for experiments and tests. A desktop app uses a per-user folder (lesson 11 uses SDL's preference path) and creates it with permissions that only that user can read: a note database can contain private text. SQLite does not encrypt files; that needs an extension such as SQLCipher, which is outside this course.
8. **Schema changes.** The `CREATE TABLE IF NOT EXISTS` is the first "migration". When the table must change later, keep a version number in the file with `PRAGMA user_version` and upgrade step by step. Do this before shipping version 1.

**Why this, not that**

| Choice | Pick it when | Trade-off |
|---|---|---|
| SQLite (this lesson) | One user, one file, no server: desktop and mobile apps, tools, caches | One writer at a time; not meant for many machines writing over a network |
| A client/server database (PostgreSQL) | Many users or machines, roles, network access | A server to install, secure and back up (see the Databases track) |
| Plain files (JSON, text) | A few settings; data you read and write whole | You must write your own safety against crashes and partial writes |
| A C++ wrapper library (SQLiteCpp, sqlite_orm) | You want less boilerplate and accept another dependency | Learn that library's rules; this lesson shows what such a wrapper does inside |
| Raw `sqlite3_*` calls everywhere | Never | Leaks, forgotten `finalize`, forgotten error checks |

**Diagram 1: the layers of the SQLite program.** Open [201-09-sqlite-layers.drawio](../../diagrams/201-09-sqlite-layers.drawio) (VS Code extension "Draw.io Integration", id `hediet.vscode-drawio`, or drag the file onto https://app.diagrams.net).

How to read it:
- Boxes are classes or files of this lesson; colour shows the layer: yellow `main`, blue the notes layer (`NoteStore`, `validateNote`), green the three RAII wrappers (`Database`, `Statement`, `Transaction`), grey what is not your code (the SQLite C API and the database file or `:memory:`).
- An arrow means "uses": `main` calls `NoteStore`; `NoteStore` validates, owns a `Database`, begins a `Transaction` in `addAll` and prepares a `Statement` for every query.
- `Transaction` sends `BEGIN` and `ROLLBACK` through the `Database`; `Database` and `Statement` are the only classes that call the C API, and only the C API touches the file.

## Try it

**Rung 1, guided.** This exercise is an overlay: it changes one file. Make your working copy `try09` of the finished project. **Windows PowerShell:**

**File: terminal (not a saved file)**
```powershell
Set-Location "$HOME/code101/cpp201"
Copy-Item -Recurse lesson09 try09
Remove-Item -Recurse -Force try09/build, try09/vcpkg_installed -ErrorAction SilentlyContinue
Set-Location try09
```
**macOS/Linux:**

**File: terminal (not a saved file)**
```bash
cd "$HOME/code101/cpp201"
cp -r lesson09 try09
rm -rf try09/build try09/vcpkg_installed
cd try09
```
(With the source pack you may copy `code` instead of `lesson09` and then copy `exercise/starter/src/main.cpp` over `try09/src/main.cpp`.) Without the pack, replace the content of `try09/src/main.cpp` with the starter below and save it. The starter adds three notes and calls `pinMatching(store, "Shop")`, which must pin every note whose title contains the word and return how many it pinned. It currently returns 0.

**File: `try09/src/main.cpp (starter)`**
```cpp
#include "notes/NoteStore.hpp"

#include <iostream>
#include <string>
#include <string_view>
#include <vector>

namespace {

// TODO: pin every note whose title contains `word` (case-sensitive) and return how many were pinned.
// Use store.list() and store.setPinned(). Stop and return the error when a call fails.
notes::Result<int> pinMatching(notes::NoteStore& store, std::string_view word) {
    (void)store;
    (void)word;
    return 0;
}

}  // namespace

int main() {
    auto store = notes::NoteStore::open(":memory:");
    if (!store) {
        std::cerr << "cannot open the database: " << store.error().message << '\n';
        return 1;
    }

    const std::vector<notes::NewNote> starter{{"Shopping", "milk"}, {"Ideas", "learn SQLite"}, {"Shop later", "wave"}};
    if (auto added = store->addAll(starter); !added) {
        std::cerr << "cannot add the notes: " << added.error().message << '\n';
        return 1;
    }

    const auto pinned = pinMatching(*store, "Shop");
    if (!pinned) {
        std::cerr << "pinning failed: " << pinned.error().message << '\n';
        return 1;
    }
    std::cout << "pinned " << *pinned << '\n';

    const auto all = store->list();
    if (!all) {
        std::cerr << "cannot list the notes: " << all.error().message << '\n';
        return 1;
    }
    for (const notes::Note& note : *all) {
        std::cout << note.id << (note.pinned ? " * " : "   ") << note.title << " | " << note.body << '\n';
    }
}
```
Expected output after you finish:

**File: terminal output (program output only, not a saved file)**
```text
pinned 2
1 * Shopping | milk
3 * Shop later | wave
2   Ideas | learn SQLite
```
Before your change it prints `pinned 0` and the notes in id order, with no `*`.

**Rung 2, change.** Add `Result<std::vector<Note>> NoteStore::search(std::string_view text)` that uses `WHERE title LIKE ?1` with a bound pattern. Decide what to do with a `%` or `_` typed by the person (they are wildcards in `LIKE`); the `ESCAPE` clause of SQLite's `LIKE` is the tool.

**Rung 3, stretch (optional).** Open a file database (`notes.db` in the current folder) instead of `":memory:"` in `main`, run the program twice, and decide how the second run should behave with `CREATE TABLE IF NOT EXISTS` and the same three `addAll` calls. (Delete the file afterwards.)

<details><summary>Solution (Rung 1)</summary>

**File: `try09/src/main.cpp (solution, the pinMatching function)`**
```cpp
notes::Result<int> pinMatching(notes::NoteStore& store, std::string_view word) {
    auto all = store.list();
    if (!all) {
        return notes::propagate(all);
    }
    int count = 0;
    for (const notes::Note& note : *all) {
        if (note.title.find(word) == std::string::npos) {
            continue;
        }
        if (auto pinned = store.setPinned(note.id, true); !pinned) {
            return notes::propagate(pinned);
        }
        ++count;
    }
    return count;
}
```
`list()` returns a copy of the rows in memory, so changing the database inside the loop is safe. The rest of `main.cpp` is unchanged. The finished overlay is in `exercise/solution`.

</details>

## Check yourself
1. Why is `x'); DROP TABLE notes; --` harmless in this program?
   <details><summary>Answer</summary>It is passed with <code>bindText</code> as a value for a placeholder, so SQLite stores it as text and never parses it as SQL.</details>
2. What rolls the batch back when the second note is invalid?
   <details><summary>Answer</summary>The <code>Transaction</code> object's destructor, which sends <code>ROLLBACK</code> because <code>commit()</code> was never reached.</details>
3. Predict: what does `remove(99)` return when no note has id 99?
   <details><summary>Answer</summary>An error of kind <code>NotFound</code>, because <code>sqlite3_changes</code> is 0.</details>
4. Why does `bindText` replace an empty view's pointer with `""`?
   <details><summary>Answer</summary>A null pointer would be stored as SQL NULL, and the column is <code>NOT NULL</code>.</details>

## Common mistakes
The messages are typical; exact wording depends on your tools and SQLite version.

| Symptom or error text | Cause | Fix |
|---|---|---|
| `Could not find a package configuration file provided by "unofficial-sqlite3"` | `sqlite3` is missing from `vcpkg.json`, or the configure ran without the preset | Check Step 2 and run `cmake --preset <name>` |
| `fatal error: sqlite3.h: No such file or directory` | The configure ran without the preset, so vcpkg's include folder is not used | Run `cmake --preset <name>` and build from its folder |
| `step: NOT NULL constraint failed: notes.body` (typical text) | A null pointer was bound, or the column was not bound | Bind every placeholder; bind `""` for an empty string |
| `prepare: no such table: notes` | The table was not created, or you opened a different database file | Create it in `open`; remember `":memory:"` is private to one connection |
| `exec: cannot start a transaction within a transaction` | `BEGIN` was sent twice | Use one `Transaction` per batch and do not nest |
| `step: database is locked` | Another connection holds a write lock longer than the 2-second wait | Close other programs using the file; keep transactions short |
| Rows come back with garbage text | `columnText` called after the next `step`, or bytes read before text | Copy the text immediately, as the code does |

## Best practice
Bind every value you did not write yourself as a parameter, never paste it into SQL text, and let RAII objects own every SQLite handle. Source: SQLite documentation, "Binding Values To Prepared Statements" https://www.sqlite.org/c3ref/bind_blob.html and "Result and Error Codes" https://www.sqlite.org/rescode.html

## Going further
- SQLite C interface introduction: https://www.sqlite.org/cintro.html
- Transactions: https://www.sqlite.org/lang_transaction.html
- Security notes: https://www.sqlite.org/security.html
- The Databases track teaches SQL itself in depth (PostgreSQL): [Databases 101, lesson 01](../../../databases/101-zero-to-hero/phase-1-first-queries/01-what-a-database-is.md).

## Summary
- You wrapped the SQLite C API in `Database`, `Statement` and `Transaction` classes that own their handles.
- You inserted, read, updated and deleted rows with prepared statements and bound parameters.
- You made a batch all-or-nothing with a transaction object and saw an attack string stored as plain text.
- You explained why bound parameters stop SQL injection and why constraints are a second guard.

## Next lesson
[10. A desktop window with Dear ImGui](10-desktop-window-imgui.md): open a window, draw widgets every frame, and keep the UI separate from the data.
