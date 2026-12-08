# Practice capstone: Hot Folder Archiver (C systems utility)

| Field | Value |
|-------|-------|
| Id | P10-c-systems-utility |
| Level | 201 |
| Sprint length | 4 weeks (10 hours per week, 40 hours in total) |
| Prerequisites | C 101 (all lessons: toolchain, pointers, arrays and strings, structs, `malloc`/`free`, files, headers and CMake). C 201 lessons 03 (error-handling patterns), 04 (modules and opaque types), 05 (undefined behavior), 06 (sanitizers), 07 (tiny test harness), 09 (file formats) and 10 (a window and an event loop with SDL3) |
| Stack (fixed) | C17, CMake presets, MSVC (Build Tools for Visual Studio 2022), SDL3 3.4.22 from vcpkg, the `minitest.h` harness of C 201 lesson 07. Windows 10 22H2 or Windows 11, x64. WSL 2 with Ubuntu 24.04 for a compile-only check and UBSan runs |
| Last updated | 2026-12-08 |

## Decisions

Every choice the earlier draft left open is made here. Build to this table; if you disagree, write an ADR in `docs\adr.md` and still build to the table.

| Decision | Choice | Why |
|----------|--------|-----|
| Front end | SDL3 only | C 201 lesson 10 teaches SDL3 and its event loop; Win32 and GTK 4 would each need a full second specification |
| Platforms | Windows x64 with MSVC builds everything; WSL builds `bw_base`, `bw_plat` (POSIX stub), `bw_archive`, `bw_watcher` and runs the `bw_base` tests under ASan and UBSan | The watcher uses a Windows API; the stub proves the `plat_*` boundary compiles elsewhere |
| Test framework | `tests\minitest.h`, copied unchanged from C 201 lesson 07, one test program per test `.c` file | No dependency, already taught; its counters are per program |
| Archive layout | Header, entry data, table of contents (TOC), footer; the writer makes one pass | Streaming writes need no seek back |
| Integer encoding | Unsigned, little-endian, written and read byte by byte | No padding or alignment surprises |
| Entry names | Flat file names only (no folders in an archive) | Removes every directory-traversal case |
| Checksum | CRC-32 per entry, for the TOC and for the footer; no SHA-256 in the core | CRC-32 finds accidents, not attackers (threat T12); SHA-256 is stretch goal 2 |
| Watching strategy | `ReadDirectoryChangesW` plus a full rescan at start, every `rescan_seconds` and after a lost-notification result | Events arrive immediately but can be lost; a rescan never misses |
| Allocators | Arena for the reader's per-open scratch, pool for event records, one counted `bw_malloc` for everything else | Shows where each is safe |
| Symbolic links and junctions | Never followed; a link in the Inbox is rejected with reason `LINK` and moved as a link | Avoids reading outside the Inbox |
| Journal order | Write-ahead: the `moved` or `rejected` line is written before the move | After a kill, every file that reached `Processed` or `Rejected` has a line |
| Retry policy | No automatic retry; a failed file is parked until its size or modified time changes | Simple, visible, no retry storms |
| Time zones | Journal, archive and `bw_event` times are UTC; folder dates and the time column of the window are local time | Auditors read UTC; Rosa works in local days |
| Static analysis | MSVC `/analyze` is required; clang-tidy is stretch goal 9 | `/analyze` needs no extra install |
| Runtime library | Dynamic C runtime (`/MD`); the target PC needs the Microsoft Visual C++ Redistributable 2015-2022 (x64) | vcpkg builds SDL3 as a DLL against it |
| Shared library with a stable C API | Stretch goal 3 | Not needed for the demo |

## Glossary

| Term | Meaning |
|------|---------|
| Hot folder | A folder that a program watches and empties automatically |
| Inbox, Processed, Rejected, Archive | Sub-folders of the root folder: where files arrive, where good files go, where bad files go, where `.bwa` archives go |
| Settle | A file settles when its size and modified time are unchanged for `settle_seconds` and no other program holds it open |
| TOC | Table of contents: one row per archive entry |
| CRC-32 | A 32-bit checksum (reflected polynomial `0xEDB88320`, start and end value `0xFFFFFFFF`) |
| Little-endian | The least significant byte comes first |
| Arena | An allocator that hands out memory by moving a pointer and frees everything at once |
| Pool | An allocator of equal-sized blocks kept on a free stack |
| Write-ahead journal | The line describing an action is written before the action |
| Reparse point | A Windows file-system object that redirects elsewhere: a symbolic link or a junction |
| TOCTOU | Time of check to time of use: the state changes between a check and the action that relies on it |
| ASan, UBSan | AddressSanitizer (memory errors) and UndefinedBehaviorSanitizer (undefined arithmetic and similar) |
| Preset | A named CMake configuration in `CMakePresets.json` |
| ADR | Architecture decision record: one paragraph stating a decision and why |
| MoSCoW | Priority labels: Must, Should, Could |
| Working set | The memory a Windows process currently holds in physical RAM |

## 1. The brief

**Client:** Brightwater Print and Pack, a 12-person print shop. Customers drop finished artwork (PDF, TIFF, PNG) into a shared `Inbox` folder on the
shop's Windows PC. Files arrive half-copied, with odd names, sometimes twice, and the operator cannot tell what is ready for the press.
At month end someone zips the processed folders by hand and has twice lost a job file.

**Product:** *Hot Folder Archiver*, with two programs.

1. `bwa.exe`: a command-line tool over a C library that writes, lists, verifies and extracts a simple archive format (`.bwa`) with per-file checksums.
2. `bwarch.exe`: a watcher with an SDL3 window. It watches the `Inbox`, waits until a file has settled, validates its name and type, moves it to `Processed\YYYY-MM-DD\` (or to `Rejected\` with a reason), appends a line to an append-only journal, shows a live event list and counters, and packs today's files with a **Pack today** button.

**At the end you can run the demo script of section 11.3.** In short: copy 50 files into the Inbox (7 bad, 2 large, one duplicate name), watch 43 of them move to `Processed` and 7 to `Rejected`, press **Pack today**, run `bwa list` and `bwa verify`, flip one byte in a copy of the archive and watch `verify` fail with the entry name, close the window with Esc, and run the same steps with the AddressSanitizer build with no report.

**Diagram 1: System context.** Open [diagrams/01-context.drawio](diagrams/01-context.drawio) (VS Code extension "Draw.io Integration", id `hediet.vscode-drawio`, or drag the file onto https://app.diagrams.net).

How to read it:

- Dashed boxes are people (Rosa, Kwame, Lena), the customers and the Windows file API; the blue box is the system you build; the green cylinder is the root folder on NTFS.
- Customers copy files into the root folder (`Inbox`). The system watches, moves and appends there. Rosa watches the window, Kwame packs and verifies, Lena runs the tools and reads the journal.

## 2. Goals and non-goals

**Learning goals**

- Careful C: one owner per allocation, one cleanup path (`goto cleanup`), `bw_status` return codes, opaque structs, no variable-length arrays, no `strcpy`, `sprintf` or `gets`.
- Own a binary file format: fixed-width little-endian integers, length validation, checksums, atomic writes.
- Write two small allocators (arena and fixed-size pool) and see where each helps and where it hides bugs.
- A portability layer: one header (`plat.h`), a Windows implementation and a POSIX stub.
- An SDL3 event loop and a worker thread with a mutex-protected queue.
- Tooling: CMake presets, warnings as errors, ASan, UBSan, `/analyze`, test-first work.

**Non-goals:** compression, encryption, a networked inbox, a database, a polished GUI, an installer, a GUI on Linux, folders inside archives, restoring modified times on extract.

## 3. Users and scenarios

| Persona | Needs |
|---------|-------|
| Rosa, press operator | Sees at a glance which files are ready, which were rejected and why |
| Kwame, shop owner | A month-end archive he can verify and hand to an auditor |
| Lena, freelance sysadmin | Small tool, no network, logs she can read, safe against weird file names |

| Id | Story | Requirements |
|----|-------|--------------|
| US-1 | As Rosa, I want a file processed only after it has finished copying so that I never send a half-file to the press. | R-05, R-06 |
| US-2 | As Rosa, I want rejected files moved aside with a reason so that I can ask the customer for a fix. | R-07 |
| US-3 | As Kwame, I want a day's files packed into one archive so that month-end backup is one copy command. | R-01, R-15 |
| US-4 | As Kwame, I want `verify` to say which entry is damaged so that I can restore it from the customer. | R-02 |
| US-5 | As Lena, I want an append-only journal so that I can look up what happened to job 4412. | R-09 |
| US-6 | As Lena, I want the tool to refuse hostile names and damaged or truncated archives so that a bad file cannot harm the PC. | R-03, R-04 |
| US-7 | As Rosa, I want the window to stay responsive during a burst of files, and a Pause button, so that I stay in control. | R-12, R-14 |
| US-8 | As Rosa, I want a file with an existing name never to overwrite or lose another file. | R-08 |
| US-9 | As Lena, I want to change the waiting time, rescan interval and size limit in a text file. | R-16 |
| US-10 | As Lena, I want predictable memory use so that the tool can run for months. | R-10 |
| US-11 | As Lena, I want portable code behind one boundary and a build that fails on warnings and sanitizer reports. | R-11, R-13 |
| US-12 | As Lena, I want a release zip with a SHA-256 file so that I can check what I install. | R-17 |

## 4. Requirements

R-17 is Should; every other requirement is Must. Acceptance tests (`AT-nn`) are defined in section 11.2.

| Id | Requirement | Priority | Acceptance criteria |
|----|-------------|----------|---------------------|
| R-01 | Archive format v1 as specified in section 6.1; `bwa pack` and `bwa list` | Must | AT-01, AT-02, AT-03 |
| R-02 | `bwa verify` detects corruption and names the failing part | Must | AT-04, AT-05 |
| R-03 | `bwa extract` is path-safe; all names are checked before any file is written | Must | AT-06, AT-07 |
| R-04 | Every length and offset read from an archive is validated before use | Must | AT-08 |
| R-05 | The watcher learns about new files from `ReadDirectoryChangesW`, with rescans | Must | AT-09 |
| R-06 | A file is processed only when it has settled | Must | AT-10 |
| R-07 | Inbox validation with the reason codes of section 7.5 | Must | AT-11 |
| R-08 | Atomic, never-overwriting move with numeric suffix | Must | AT-12 |
| R-09 | Write-ahead append-only journal, one flushed write per line | Must | AT-13 |
| R-10 | Own arena and pool allocators; event records come from the pool | Must | AT-14 |
| R-11 | Portability layer: Win32 code only in `src\plat\win32\`; POSIX stub compiles | Must | AT-15 |
| R-12 | Window with status, counters, last 50 events and Pause/Resume | Must | AT-16 |
| R-13 | Warning, sanitizer and analysis gates | Must | AT-17 |
| R-14 | Clean shutdown within 1 s | Must | AT-18 |
| R-15 | Pack today button creates `Archive\YYYY-MM-DD.bwa` | Must | AT-19 |
| R-16 | `bwarch.conf` settings with validation | Must | AT-20 |
| R-17 | Release zip with SHA-256 file | Should | AT-21 |

**Non-functional targets**

| Id | Target | Measured by (section 11.4) |
|----|--------|----------------------------|
| NF-1 | `bwa pack` of 20 files of 50 MiB (1 000 MiB) in under 15 s on an SSD; peak working set under 16 MiB | `Measure-Command` and `BWA_STATS=1` |
| NF-2 | `bwa verify` of that archive in under 10 s | `Measure-Command` |
| NF-3 | Idle `bwarch.exe` with the window open: under 1 percent of one core over 60 s and working set under 150 MiB | `Get-Process` samples |
| NF-4 | Every allocation goes through `bw_malloc` or `bw_calloc`, whose result is checked; `/analyze` reports no warning in project code | `Select-String` and the `analyze` preset |
| NF-5 | After start-up the event path makes zero `bw_malloc` calls | counter test AT-14 |

### 4.1 Traceability matrix

| Requirement | Stories | Operation or screen | Data entities | Acceptance tests | Sprint week |
|-------------|---------|---------------------|---------------|------------------|-------------|
| R-01 | US-3 | `bwa pack`, `bwa list` | Archive file, Header, Entry, Footer | AT-01, AT-02, AT-03 | 1 |
| R-02 | US-4 | `bwa verify` | Header, Entry, Footer | AT-04, AT-05 | 2 |
| R-03 | US-6 | `bwa extract` | Entry | AT-06, AT-07 | 2 |
| R-04 | US-6 | open sequence of every `bwa` command | Header, Entry, Footer | AT-08 | 1 (built), 2 (hostile tests) |
| R-05 | US-1 | worker loop, `plat_watch_next` | Tracked slot, bw_event | AT-09 | 3 |
| R-06 | US-1 | `bww_settle_step` | Tracked slot | AT-10 | 3 |
| R-07 | US-2 | `bww_validate`, `Rejected` folder, window rows | Tracked slot, bw_event, Journal line | AT-11 | 3 |
| R-08 | US-8 | `bww_move` | Tracked slot, Journal line | AT-12 | 3 |
| R-09 | US-5 | `journal.log` | Journal line | AT-13 | 3 |
| R-10 | US-10 | arena, pool, `bww_evq` | bw_event | AT-14 | 2 (allocators), 3 (queue) |
| R-11 | US-11 | `plat.h`, `plat_posix.c` | none | AT-15 | 1 (interface), 4 (stub) |
| R-12 | US-7 | window | bw_event, Tracked slot (counters) | AT-16 | 4 |
| R-13 | US-11 | presets, CMake | none | AT-17 | 1, 2, 4 |
| R-14 | US-7 | shutdown | Journal line (`stop`) | AT-18 | 4 |
| R-15 | US-3 | Pack today button, `bww_pack` | Archive file, Entry, bw_event | AT-19 | 4 |
| R-16 | US-9 | `bwarch.conf` | Settings | AT-20 | 3 |
| R-17 | US-12 | release zip | none | AT-21 | 4 |

## 5. Architecture

**Diagram 2: Containers.** Open [diagrams/02-containers.drawio](diagrams/02-containers.drawio) (VS Code extension "Draw.io Integration", id `hediet.vscode-drawio`, or drag the file onto https://app.diagrams.net).

How to read it:

- Blue boxes are code: the UI thread and worker thread of `bwarch.exe`, the archive library and `bwa.exe`. The yellow box is the event queue. Green cylinders are folders and files on disk.
- There are no network ports. Every arrow is a Win32 file call or a C function call. Once the worker runs, the UI thread never touches the folders; only the worker does. Start-up (section 7.10) creates the folders and reads `bwarch.conf` on the UI thread before the worker starts.
- The UI thread sends three requests to the worker (pause or resume, pack today, stop); the worker sends events to the UI through the queue.

**Diagram 6: Modules.** Open [diagrams/06-modules.drawio](diagrams/06-modules.drawio) (VS Code extension "Draw.io Integration", id `hediet.vscode-drawio`, or drag the file onto https://app.diagrams.net).

How to read it:

- Each box is one CMake target; an arrow points at the module that is used. Dependencies only point down: `apps` use `bw_watcher` and `bw_archive`, which use `bw_plat`, which uses `bw_base`. SDL3 (dashed, external) is used by `apps\bwarch` only.

| Target | Folder | Files | Links to |
|--------|--------|-------|----------|
| `bw_base` | `src\base` | `bw_status.h`, `bw_alloc.h/.c`, `bw_checked.h`, `bw_le.h`, `bw_crc32.h/.c`, `bw_arena.h/.c`, `bw_pool.h/.c`, `bw_text.h/.c` (escape, UTF-8, time formatting, name helpers) | nothing |
| `bw_plat` | `src\plat` | `plat.h`; `win32\plat_file.c`, `plat_time.c`, `plat_thread.c`, `plat_watch.c`, `plat_misc.c`; `posix\plat_posix.c` | `bw_base` (and `psapi` on Windows) |
| `bw_archive` | `src\archive` | `bwa.h`, `bwa_internal.h`, `bwa_names.c`, `bwa_writer.c`, `bwa_reader.c`, `bwa_verify.c`, `bwa_extract.c` | `bw_plat` |
| `bw_watcher` | `src\watcher` | `bww.h`, `bww_conf.c`, `bww_validate.c`, `bww_settle.c`, `bww_mover.c`, `bww_journal.c`, `bww_evq.c`, `bww_pack.c`, `bww_worker.c` | `bw_archive`, `bw_plat` |
| `bwa` | `apps\bwa` | `main.c` | `bw_archive` |
| `bwarch` | `apps\bwarch` | `main.c`, `ui.c`, `ui.h` | `bw_watcher`, SDL3 |
| tests | `tests` | `minitest.h`, `test_base.c`, `test_alloc.c`, `test_archive.c`, `test_watcher.c`, `test_evq.c`, `test_plat.c` | one module each |

**Threads.** `bwarch.exe` has two threads. The **UI thread** owns the SDL window, reads the queue and calls `bww_pause`, `bww_request_pack` and `bww_stop`. The **worker thread** owns the watcher handle, the tracked-slot table, the journal (opened by `bww_start`, which runs on the UI thread before the worker begins) and every folder operation. Shared state is only the event queue (one mutex), a small `bww_stats` record and three flags (stop, pause, pack request), all behind `plat_mutex_*` or `plat_atomic_*`.

**Worker loop (one iteration at most every 250 ms).**

1. At start: write journal line `start`; rescan the Inbox (step 5).
2. Call `plat_watch_next(w, 250 ms, ...)`.
3. Result `BW_OK`: handle the name (step 4). Result `BW_E_LOST`: rescan. Result `BW_E_TIMEOUT`: nothing. Result `BW_E_IO`: see section 7.14.
4. Handle a name: `plat_file_stat` the path. `BW_E_NOTFOUND`: free the slot if any. Kind directory or `PLAT_OTHER`: ignore. Otherwise (regular file or link) find the slot by name (ASCII case-insensitive compare); if there is none, take a free slot (when none is free, post an `error` event with reason `TABLE_FULL` at most once per rescan interval and ignore the name until the next rescan), set `state` WAITING, `size`, `mtime_ticks`, `last_change_ms` = now, `seq` = next number, and post a `seen` event.
5. Rescan: `plat_dir_list` of the Inbox; handle every name as in step 4. Set `next_rescan` = now + `rescan_seconds`. A rescan also runs whenever now is at or after `next_rescan`.
6. Pack request: if the flag is set, run `bww_pack` (section 7.13) and clear the flag.
7. Tick: for each slot in ascending `seq`: stat it (`BW_E_NOTFOUND` frees the slot). A PARKED slot whose size or `mtime_ticks` differ from the values stored in the slot becomes WAITING and is treated as a WAITING slot in this same tick (the settle step then returns `CHANGED` and restarts the timer); an unchanged PARKED slot is skipped. For a WAITING slot compute `probe_ok` and apply `bww_settle_step` (section 7.6); the probe is skipped (`probe_ok` true) for kind `PLAT_LINK`, because a link is moved and never opened. A slot that returns `SETTLED` is processed (step 8) unless the pause flag is set (it stays WAITING and is visited again next tick).
8. Process: validate (section 7.5); choose the destination (`Processed\<local date>` or `Rejected`); run the move algorithm of section 7.7; post an event; update the counters; free the slot after a successful move (a failed move parks it).
9. Check the stop flag after every slot and after every pack entry; leave the loop when it is set. Write journal line `stop`, close everything.

**Sequence of one good file.**

```mermaid
sequenceDiagram
    participant FS as Windows
    participant W as Worker thread
    participant J as journal.log
    participant Q as Event queue
    participant U as UI thread
    FS-->>W: change notification (name)
    W->>W: stat, new slot WAITING
    W->>Q: post seen
    U->>Q: take on each loop pass
    loop every tick
        W->>W: stat, compare size and time
    end
    W->>W: stable and probe ok: SETTLED
    W->>W: validate: ok
    W->>J: append moved line (flushed)
    W->>FS: move to Processed
    W->>Q: post moved
    U->>Q: take, copy, release block
```

**Diagram 5: File lifecycle.** Open [diagrams/05-file-lifecycle.drawio](diagrams/05-file-lifecycle.drawio) (VS Code extension "Draw.io Integration", id `hediet.vscode-drawio`, or drag the file onto https://app.diagrams.net).

How to read it: blue = states in which a file waits, green = accepted (end), yellow = rejected (end), red = parked (needs attention), grey = slot freed. Arrows carry the trigger. The table gives every transition.

| From | Trigger | To | Side effects |
|------|---------|----|--------------|
| Not tracked | notification or rescan finds a regular file or a link | WAITING | slot created, `seen` event |
| WAITING | size or `mtime_ticks` changed | WAITING | `last_change_ms` = now |
| WAITING | unchanged for `settle_seconds` and exclusive probe succeeds | SETTLED (computed, not stored) | none |
| WAITING | unchanged for `settle_seconds` but exclusive probe fails (`BW_E_BUSY`) | WAITING | `last_change_ms` = now |
| SETTLED | valid, not paused, journal line written, move succeeds | Moved to Processed | slot freed, `moved` event, `moved` counter |
| SETTLED | invalid, not paused, journal line written, move succeeds | Moved to Rejected | slot freed, `rejected` event, `rejected` counter |
| SETTLED | journal write fails or move fails | PARKED | `error` event with reason `JOURNAL_FAILED` or `MOVE_FAILED`, `errors` counter |
| PARKED | size or `mtime_ticks` differ from the slot values | WAITING | none; the settle step of the same tick returns `CHANGED` and restarts the timer |
| WAITING, PARKED | stat returns `BW_E_NOTFOUND` | Gone | slot freed, no event |

Forbidden: a file in `Processed` or `Rejected` is never touched again by the watcher; no transition leaves a Moved state.

**Diagram 4: Deployment.** Open [diagrams/04-deployment.drawio](diagrams/04-deployment.drawio) (VS Code extension "Draw.io Integration", id `hediet.vscode-drawio`, or drag the file onto https://app.diagrams.net).

How to read it: the grey swimlanes are the two machines (the Windows PC and its WSL 2 Ubuntu). Yellow is the shell you work in, blue are the programs, green are files and libraries. Arrows are labelled with what happens. Nothing listens on a network port.

**Local ports.** None. Neither program opens a socket, so there is no port conflict to resolve. Docker is not used, so there is no cleanup command beyond the demo folders of section 9.3 step 13.

## 6. Data model

There is no database. The relationships are by position in a file or by name; there are no foreign keys, no ON DELETE rules and no indexes (the tracked-slot table is searched linearly, at most 1 024 slots). Seed data: none; the program creates the folders `Inbox`, `Processed`, `Rejected` and `Archive` when they are missing.

**Diagram 3: Data model.** Open [diagrams/03-data-model.drawio](diagrams/03-data-model.drawio) (VS Code extension "Draw.io Integration", id `hediet.vscode-drawio`, or drag the file onto https://app.diagrams.net).

How to read it: each box is a record with its fields; green boxes are bytes on disk, blue boxes live in memory only, yellow is the settings file. Edge labels read `source:target cardinality` and a verb.

**Diagram 7: Archive layout.** Open [diagrams/07-archive-layout.drawio](diagrams/07-archive-layout.drawio) (VS Code extension "Draw.io Integration", id `hediet.vscode-drawio`, or drag the file onto https://app.diagrams.net).

How to read it: the top row is the file from the first byte to the last, joined by "followed by" arrows; the bottom row lists the fields of each part with their sizes in bytes.

### 6.1 Archive format v1 (all integers unsigned, little-endian)

File = **Header** (16 bytes) + **entry data** (back to back) + **TOC** + **Footer** (32 bytes). The smallest valid file has 48 bytes (header, empty TOC, footer).

**Header (offset 0, 16 bytes)**

| Offset | Size | Field | Value |
|--------|------|-------|-------|
| 0 | 8 | `magic` | `42 57 41 00 0D 0A 1A 0A` (`BWA`, NUL, CR, LF, Ctrl-Z, LF) |
| 8 | 2 | `version` | 1. Any other value: `header` failure |
| 10 | 2 | `flags` | 0. Non-zero: `header` failure |
| 12 | 4 | `reserved` | 0. Non-zero: `header` failure |

**Entry data (from offset 16).** The data of entry 0, then the data of entry 1, up to entry N-1, with no padding. Entry `i` starts where entry `i-1` ends; entry 0 starts at 16; the last entry ends at `toc_offset`.

**TOC (at `toc_offset`, `toc_size` bytes).** One row per entry, in the order written:

| Size | Field | Rule |
|------|-------|------|
| 2 | `name_len` | 1 to 255 |
| `name_len` | `name` | raw bytes, not NUL-terminated |
| 8 | `data_offset` | must equal the running offset described above |
| 8 | `size` | 0 to 2 147 483 648 (2^31) |
| 4 | `crc32` | CRC-32 of the entry data |
| 8 | `mtime` | seconds since 1970-01-01 UTC, 0 to 253 402 300 799 (9999-12-31T23:59:59Z); the writer stores 0 for a source time before 1970 and clamps later times to the maximum |

A row is `30 + name_len` bytes. Limits: at most 10 000 rows; `toc_size` at most 2 850 000 and at least `31 * entry_count`.

**Footer (last 32 bytes)**

| Offset in footer | Size | Field | Rule |
|------------------|------|-------|------|
| 0 | 8 | `toc_offset` | must equal `file_size - 32 - toc_size` |
| 8 | 8 | `toc_size` | at most `file_size - 48` |
| 16 | 4 | `entry_count` | 0 to 10 000 |
| 20 | 4 | `toc_crc32` | CRC-32 of the TOC bytes |
| 24 | 4 | `footer_crc32` | CRC-32 of footer bytes 0 to 23 |
| 28 | 4 | `end_magic` | `42 57 41 45` (`BWAE`) |

**CRC-32.** Reflected polynomial `0xEDB88320`, initial value `0xFFFFFFFF`, final XOR `0xFFFFFFFF` (the zlib and PNG CRC). Check values: `""` gives `00000000`, `"a"` gives `E8B7BE43`, `"abc"` gives `352441C2`, `"123456789"` gives `CBF43926`.

**Open sequence and the part it reports on failure.** The reader runs these checks in this order and stops at the first failure.

| Step | Check | Failing part |
|------|-------|--------------|
| 1 | file size is at least 48 | `truncated` |
| 2 | header magic, version, flags, reserved | `header` |
| 3 | footer `end_magic` and `footer_crc32`; then `entry_count <= 10000`, `toc_size <= file_size - 48`, `toc_size <= 2 850 000`, `toc_size >= 31 * entry_count`, `toc_offset == file_size - 32 - toc_size` (all arithmetic with the checked helpers) | `footer` |
| 4 | read the TOC; its CRC equals `toc_crc32` | `toc` |
| 5 | parse the rows: each row fits in the remaining bytes, `name_len` 1 to 255, `data_offset` equals the running offset, `size <= 2^31`, `mtime <= 253 402 300 799`, the running offset never overflows; after the last row the TOC bytes are used up exactly and the running offset equals `toc_offset` | `toc` |
| 6 | (`verify` only) stream each entry through CRC-32; a mismatch | `entry <name>` |

**Worked example: one entry `a.txt` containing `abc`, mtime 1 000 000 000; 86 bytes.**

| Offset (decimal) | Bytes (hex) | Meaning |
|------------------|-------------|---------|
| 0 to 15 | `42 57 41 00 0D 0A 1A 0A 01 00 00 00 00 00 00 00` | header |
| 16 to 18 | `61 62 63` | data of `a.txt` |
| 19 to 20 | `05 00` | `name_len` 5 |
| 21 to 25 | `61 2E 74 78 74` | `a.txt` |
| 26 to 33 | `10 00 00 00 00 00 00 00` | `data_offset` 16 |
| 34 to 41 | `03 00 00 00 00 00 00 00` | `size` 3 |
| 42 to 45 | `C2 41 24 35` | `crc32` `0x352441C2` |
| 46 to 53 | `00 CA 9A 3B 00 00 00 00` | `mtime` `0x3B9ACA00` |
| 54 to 61 | `13 00 00 00 00 00 00 00` | `toc_offset` 19 |
| 62 to 69 | `23 00 00 00 00 00 00 00` | `toc_size` 35 |
| 70 to 73 | `01 00 00 00` | `entry_count` 1 |
| 74 to 77 | derived | `toc_crc32` = CRC-32 of file bytes 19 to 53 (35 bytes), written little-endian |
| 78 to 81 | derived | `footer_crc32` = CRC-32 of file bytes 54 to 77 (24 bytes), written little-endian |
| 82 to 85 | `42 57 41 45` | `end_magic` |

Your `docs\FORMAT.md` repeats this table with the two derived values filled in from your own program; `Format-Hex` of the archive must show the same bytes.

**Three-entry archive used by the tests (165 bytes).** Entries in order: `a.txt` = `abc`, `b.txt` = `123456789`, `c.txt` = empty; all with mtime 1 000 000 000. Layout: header bytes 0 to 15; data of `a.txt` bytes 16 to 18, of `b.txt` bytes 19 to 27, `c.txt` has none; data ends at 28 = `toc_offset`; TOC bytes 28 to 132 (3 rows of 35 bytes; `data_offset` 16, 19 and 28); footer bytes 133 to 164. CRCs: `352441C2`, `CBF43926`, `00000000`.

### 6.2 In-memory and text records

**`bw_event` (128 bytes, allocated from the pool).**

| Field | Type | Meaning |
|-------|------|---------|
| `kind` | `uint8_t` | 1 `seen`, 2 `moved`, 3 `rejected`, 4 `error`, 5 `packed` |
| `reason` | `uint8_t` | reason code of section 7.5 (0 for none) |
| `flags` | `uint8_t` | bit 0 set when `name` was truncated |
| padding | 5 bytes | zero |
| `time_unix_ms` | `int64_t` | UTC time of the event |
| `size` | `uint64_t` | file size in bytes (0 for an `error` without a file) |
| `name` | `char[104]` | escaped name (rule in section 7.3), at most 103 characters, NUL-terminated |

**Tracked slot (worker thread only).**

| Field | Type | Meaning |
|-------|------|---------|
| `name` | `char[768]` | UTF-8 name, at most 765 bytes plus NUL |
| `size` | `uint64_t` | last observed size |
| `mtime_ticks` | `uint64_t` | last observed modified time (Windows FILETIME: 100 ns ticks since 1601) |
| `seq` | `uint64_t` | creation counter; processing order |
| `last_change_ms` | `int64_t` | monotonic time of the last change |
| `state` | `uint8_t` | 1 WAITING, 2 PARKED |

**Journal line.** Five fields separated by TAB, ended by one LF, at most 640 bytes: `time`, `kind`, `name`, `reason`, `info`. No field is empty: `-` stands for none. Rules are in section 7.8.

**Settings (`bww_conf`).** `settle_seconds` (int, 1 to 60, default 2), `rescan_seconds` (int, 1 to 60, default 5), `max_file_mib` (int, 1 to 2048, default 2048). File format in section 7.9.

**Constants (used everywhere).**

| Name | Value |
|------|-------|
| `BWA_MAX_ENTRIES` | 10 000 |
| `BWA_MAX_NAME` | 255 bytes |
| `BWA_MAX_ENTRY_SIZE` | 2 147 483 648 bytes |
| `BWA_MAX_TOC` | 2 850 000 bytes |
| `BW_IO_CHUNK` | 65 536 bytes (copy, CRC and extract buffer) |
| `BWW_INBOX_NAME_MAX` | 100 bytes |
| `BWW_SLOTS` | 1 024 |
| `BWW_TICK_MS` | 250 |
| `BWW_WATCH_BUFFER` | 65 536 bytes (4-byte aligned) |
| `BWW_EVQ_CAPACITY` | 512 events (pool blocks and ring entries) |
| `BWW_SUFFIX_MAX` | 999 |
| `BWW_ROOT_MAX` | 200 bytes |
| `BWW_STOP_JOIN_MS` | 1 000 |

## 7. Interfaces

### 7.1 Status codes (`bw_status`)

| Value | Name | Meaning |
|-------|------|---------|
| 0 | `BW_OK` | success |
| 1 | `BW_E_ARG` | invalid argument (NULL, bad size, bad alignment) |
| 2 | `BW_E_NOMEM` | `bw_malloc` failed |
| 3 | `BW_E_NOSPACE` | arena, pool, ring or table is full |
| 4 | `BW_E_IO` | operating-system I/O failure (`plat_last_os_error()` has the code) |
| 5 | `BW_E_FORMAT` | archive structure invalid |
| 6 | `BW_E_RANGE` | value or buffer outside its limit |
| 7 | `BW_E_OVERFLOW` | checked arithmetic would wrap |
| 8 | `BW_E_CHECKSUM` | CRC mismatch |
| 9 | `BW_E_UNSAFE` | hostile or forbidden name, or a link |
| 10 | `BW_E_EXISTS` | target already exists |
| 11 | `BW_E_NOTFOUND` | file or folder does not exist |
| 12 | `BW_E_CROSS_VOLUME` | move would leave the volume |
| 13 | `BW_E_EMPTY` | queue is empty |
| 14 | `BW_E_BADPTR` | pointer was not issued by this pool |
| 15 | `BW_E_DOUBLE_RELEASE` | block released twice |
| 16 | `BW_E_ABORTED` | cancelled by the stop flag |
| 17 | `BW_E_BUSY` | file is open elsewhere, or a join timed out |
| 18 | `BW_E_UNSUPPORTED` | stub function on a platform without an implementation |
| 19 | `BW_E_TIMEOUT` | wait ended without an event |
| 20 | `BW_E_LOST` | the notification buffer overflowed; rescan |

Every public function returns `bw_status` and returns results through `out` parameters. Ownership rule: the function that allocates documents who frees; `*_create` and `*_open` pair with `*_destroy` and `*_close`; every function that owns two or more resources ends in one `cleanup:` label.

### 7.2 `bw_base` functions

| Function | Behaviour |
|----------|-----------|
| `bw_malloc(size_t n, void **out)`, `bw_calloc(size_t count, size_t size, void **out)`, `bw_free(void *p)` | The only code that calls `malloc`, `calloc` or `free`. `n == 0` returns `BW_E_ARG`. `bw_calloc` checks `count * size` for overflow. Counters: `bw_heap_calls()` (successful allocations plus frees) and `bw_heap_live_bytes()`. `bw_heap_set_limit(size_t max_single)` makes any larger request return `BW_E_NOMEM` (0 clears the limit; used by tests). The counters are plain integers: after `bww_start` returns only the worker thread calls `bw_malloc`, `bw_calloc` and `bw_free`; the UI thread allocates only before `bww_start` and after `bww_stop`, and tests read the counters while no other thread allocates, so no lock is needed |
| `bw_add_u64(a, b, *out)`, `bw_mul_u64(a, b, *out)`, `bw_add_size`, `bw_mul_size` | `BW_OK` or `BW_E_OVERFLOW`; `*out` is unchanged on overflow |
| `bw_le_put16/32/64(uint8_t *dst, v)`, `bw_le_get16/32/64(const uint8_t *src)` | Byte-by-byte little-endian |
| `bw_crc32_update(uint32_t crc, const void *data, size_t n)` | Returns the new CRC; start with 0 and chain calls; the table is built on first use |
| `bw_arena_create(size_t capacity, bw_arena **out)`, `bw_arena_alloc(a, size, align, void **out)`, `bw_arena_reset(a)`, `bw_arena_used(a)`, `bw_arena_destroy(a)` | `align` is a power of two from 1 to 64, else `BW_E_ARG`. `offset = round_up(used, align)`; `offset + size` is checked; over capacity or an overflow gives `BW_E_NOSPACE` and changes nothing. With `BW_DEBUG_FILL` defined (Debug builds), reset fills the used bytes with `0xDD` |
| `bw_pool_create(size_t block_size, size_t block_count, bw_pool **out)`, `bw_pool_acquire(p, void **out)`, `bw_pool_release(p, void *block)`, `bw_pool_in_use(p)`, `bw_pool_destroy(p)` | One storage allocation. `block_size` is rounded up to a multiple of 16. Free blocks form a LIFO stack of indexes. `acquire` on an empty pool gives `BW_E_NOSPACE`. `release` gives `BW_E_BADPTR` for NULL, a pointer outside the storage or not on a block boundary, and `BW_E_DOUBLE_RELEASE` for a block that is already free. Not thread-safe by itself. With `BW_DEBUG_FILL`, release fills the block with `0xDD`. With `BW_POOL_USE_MALLOC`, acquire calls `bw_malloc` and release calls `bw_free` (comparison build; misuse detection is off) |
| `bw_escape(const char *src, size_t len, char *out, size_t cap, int *truncated)` | Escape rule of section 7.3 |
| `bw_utf8_valid(const uint8_t *s, size_t n)` | Strict: rejects overlong forms, surrogates (`ED A0 80` to `ED BF BF`), code points above U+10FFFF, truncated sequences and stray continuation bytes |
| `bw_format_utc(int64_t utc_ms, char out[21])` | `YYYY-MM-DDTHH:MM:SSZ`, milliseconds dropped (floor); valid for years 1970 to 9999 |
| `bw_name_stem_reserved(const char *name, size_t len)` | True when the part before the first dot equals (ASCII case-insensitive) `CON`, `PRN`, `AUX`, `NUL`, `COM1` to `COM9`, `LPT1` to `LPT9`, or `COM` or `LPT` followed by the UTF-8 characters `¹` (`C2 B9`), `²` (`C2 B2`) or `³` (`C2 B3`) (list from Microsoft's "Naming files" page) |
| `bw_name_compare(a, b)` | ASCII case-insensitive, then bytewise; used for sorting and duplicate detection |

### 7.3 Escape rule (CLI, journal, events and window)

Each source byte becomes: itself if it is `0x20` to `0x7E` and not a backslash; `\\` for a backslash; `\t`, `\n`, `\r` for TAB, LF, CR; `\xNN` (two uppercase hex digits) for every other byte, including every byte of a UTF-8 multi-byte character. The output holds at most `cap - 1` characters. An escape sequence is never cut in half. When the whole input does not fit, `*truncated` is set to 1.

Examples: `a<TAB>b` gives `a\tb`; UTF-8 `é` (`C3 A9`) gives `\xC3\xA9`; the two bytes `a` and `0x01` give `a\x01` with `cap` 6 and give `a` with `cap` 5 and `*truncated` 1.

### 7.4 `bw_archive` functions (`bwa.h`)

`bwa_part` is `BWA_PART_NONE`, `TRUNCATED`, `HEADER`, `FOOTER` or `TOC`. `bwa_entry` holds `const char *name` (NUL-terminated copy), `uint16_t name_len`, `uint64_t data_offset`, `uint64_t size`, `uint32_t crc32`, `uint64_t mtime`.

| Function | Behaviour |
|----------|-----------|
| `bwa_name_check(const char *name, size_t len)` | `BW_OK` or `BW_E_UNSAFE`. Rules N1 to N7 of section 8 |
| `bwa_writer_open(const char *path, bwa_writer **out)` | Deletes a stale `<path>.tmp`, creates `<path>.tmp` (create-new), writes the header |
| `bwa_writer_set_cancel(w, int (*cancel)(void *ctx), void *ctx)` | `cancel` is called before every `BW_IO_CHUNK` read; non-zero aborts with `BW_E_ABORTED` |
| `bwa_writer_add_file(w, const char *file_path, const char *entry_name)` | Opens the file (a link is refused with `BW_E_UNSAFE`), reads its size and modified time, streams it in `BW_IO_CHUNK` pieces while computing CRC-32, appends the entry. Checks only the name length (1 to 255); the callers check the name rules. Size above `BWA_MAX_ENTRY_SIZE` gives `BW_E_RANGE`; so does the 10 001st entry. When the number of bytes read differs from the size read first, returns `BW_E_IO` |
| `bwa_writer_add_buffer(w, const void *name, size_t name_len, const void *data, size_t size, int64_t mtime_s)` | The same for memory; used by tests, including hostile names |
| `bwa_writer_close(w)` | Writes TOC and footer, flushes (`plat_file_flush`), closes, then `plat_move_atomic(tmp, path)`. `BW_E_EXISTS` deletes the tmp file and returns `BW_E_EXISTS`; every failure leaves no `.tmp` file |
| `bwa_writer_abort(w)` | Closes and deletes the tmp file, frees the writer (safe after a failed add) |
| `bwa_reader_open(const char *path, bwa_reader **out, bwa_part *part)` | Runs open-sequence steps 1 to 5 of section 6.1; on `BW_E_FORMAT` sets `*part`. The TOC bytes are read into one `bw_malloc` buffer (freed before return; when `toc_size` is 0, which only an archive with no entries has, nothing is allocated for the TOC and `toc_crc32` must be `00000000`); the rows are copied into an arena of capacity `toc_size + entry_count * sizeof(bwa_entry) + 64` owned by the reader (the entry array is allocated only when `entry_count` is greater than 0). Missing file: `BW_E_NOTFOUND` |
| `bwa_reader_count(r)`, `bwa_reader_entry(r, size_t i, const bwa_entry **out)`, `bwa_reader_close(r)` | Access and cleanup |
| `bwa_verify_entry(r, size_t i)` | Streams the entry through CRC-32; `BW_OK` or `BW_E_CHECKSUM`; a short read gives `BW_E_IO` |
| `bwa_extract_check(r, const char *only_name_or_null, size_t *bad_index)` | Checks that every selected entry passes `bwa_name_check` and that no two selected names are equal under `bw_name_compare`; the first failure returns `BW_E_UNSAFE` (name rule) or `BW_E_EXISTS` (duplicate) with its index |
| `bwa_extract_entry(r, size_t i, const char *folder)` | Writes `<folder>\<name>.bwa-part` (create-new), streams and checks CRC-32, flushes, closes, then `plat_move_atomic` to `<folder>\<name>`. Target exists: `BW_E_EXISTS` (part file deleted). CRC mismatch: part file deleted, `BW_E_CHECKSUM`. The modified time is not restored |

### 7.5 Validation of Inbox files (`bww_validate`)

`bww_validate(const char *name, uint64_t size, plat_kind kind, uint64_t limit_bytes)` returns a reason code. The checks run in this order; the first failure wins.

| Order | Reason (code, text) | Rule |
|-------|---------------------|------|
| 1 | 7 `LINK` | `kind` is `PLAT_LINK` |
| 2 | 4 `NAME_LENGTH` | name longer than 100 bytes (UTF-8) |
| 3 | 3 `NAME_CHARS` | a byte outside `A-Z a-z 0-9 _ - .`; or the number of dots is not exactly 1; or the stem (before the dot) is empty or does not start with a letter or digit; or the extension is empty |
| 4 | 5 `NAME_RESERVED` | `bw_name_stem_reserved` is true |
| 5 | 6 `EXT` | extension (ASCII case-insensitive) is not `pdf`, `tif`, `tiff` or `png` |
| 6 | 1 `EMPTY` | size is 0 |
| 7 | 2 `TOO_LARGE` | size above `limit_bytes` (`max_file_mib * 1 048 576`; default 2 147 483 648) |

Other reason codes: 8 `MOVE_FAILED`, 9 `STAT_FAILED`, 10 `CLASH_EXHAUSTED`, 11 `PACK_FAILED`, 12 `ABORTED`, 13 `TABLE_FULL`, 14 `NOTHING_TO_PACK`, 15 `JOURNAL_FAILED`, 16 `WATCH_FAILED`. Code 0 means none and prints as `-` in the journal.

### 7.6 Settle rule (`bww_settle_step`)

`bww_settle_step(slot, const plat_stat *st, int probe_ok, int64_t now_ms, int64_t settle_ms)` returns `CHANGED`, `WAITING` or `SETTLED`:

1. If `st->size != slot->size` or `st->mtime_ticks != slot->mtime_ticks`: copy both into the slot, set `slot->last_change_ms = now_ms`, return `CHANGED`.
2. If `now_ms - slot->last_change_ms < settle_ms`: return `WAITING`.
3. If `probe_ok` is false: set `slot->last_change_ms = now_ms`, return `WAITING`.
4. Return `SETTLED`.

The worker computes `probe_ok` (it calls `plat_probe_exclusive`; only `BW_OK` means true, every other status is false) only when steps 1 and 2 did not return, and passes true without probing for kind `PLAT_LINK`.

### 7.7 Move algorithm (`bww_move`)

Inputs: root, source name, destination (`Processed` with the local date `YYYY-MM-DD`, or `Rejected`), reason, size.

1. Create the destination folder with `plat_mkdir` (success if it already exists).
2. For `n` = 1 to 999: the candidate is the name itself for `n` = 1, otherwise `bww_suffix_name(name, n)`: the text ` (n)` inserted before the last dot, or appended when there is no dot or the only dot is the first character. `job.pdf` gives `job (2).pdf`; `a.tar.gz` gives `a.tar (2).gz`; `.hidden` gives `.hidden (2)`; `job` with `n` = 3 gives `job (3)`.
3. `plat_file_stat` the candidate path in the destination: if it exists, continue the loop.
4. Write the journal line (`moved` or `rejected`, name, reason, info = `Processed/<date>/<candidate>` or `Rejected/<candidate>`). If the write fails: report reason `JOURNAL_FAILED` and return failure (nothing was moved).
5. `plat_move_atomic(source, destination)`. `BW_OK`: done. `BW_E_EXISTS`: continue the loop (another program took the name first; the line of step 4 stays in the journal and the next candidate writes its own line). Any other status: journal an `error` line (reason `MOVE_FAILED`, info `os=<code>`) and return failure. A `moved` or `rejected` line directly followed by an `error` line for the same name therefore means that the move did not happen.
6. After 999 candidates: journal an `error` line with reason `CLASH_EXHAUSTED` and return failure.

### 7.8 Journal (`journal.log` in the root folder)

Opened for append with read sharing, so Lena can read it while the program runs. Each line is formatted into one buffer, written with one `plat_file_write` and then flushed with `plat_file_flush` (Windows `FlushFileBuffers`). Fields:

| Field | Content |
|-------|---------|
| `time` | `bw_format_utc` |
| `kind` | `start`, `stop`, `pause`, `resume`, `moved`, `rejected`, `error`, `packed` |
| `name` | escaped name truncated to 240 characters (`...` appended when truncated); `-` for `start`, `stop`, `pause`, `resume` |
| `reason` | reason text or `-` |
| `info` | `start`: `root=<root>`; `stop`: `max_ui_gap_ms=<n>`; `moved`, `rejected`: destination relative to the root; `packed`: `entries=<n>`; `error`: `os=<code>` or `-`; `pause`, `resume`: `-`. Paths use `/` instead of `\`; the value is escaped and truncated like `name` |

Example (TAB shown as `<TAB>`):

```
2026-11-30T14:05:00Z<TAB>start<TAB>-<TAB>-<TAB>root=C:/Users/rosa/bwdemo
2026-11-30T14:05:09Z<TAB>moved<TAB>job.pdf<TAB>-<TAB>Processed/2026-11-30/job.pdf
2026-11-30T14:05:12Z<TAB>rejected<TAB>report 1.pdf<TAB>NAME_CHARS<TAB>Rejected/report 1.pdf
2026-11-30T14:09:40Z<TAB>packed<TAB>2026-11-30.bwa<TAB>-<TAB>entries=1
2026-11-30T14:30:00Z<TAB>stop<TAB>-<TAB>-<TAB>max_ui_gap_ms=57
```

State in your README: the journal is evidence of what the program did, not protection against an administrator who edits it.

### 7.9 `bwarch.conf` (a file in the root folder that may be absent; absent means all defaults)

Plain text, UTF-8 (a leading byte order mark `EF BB BF` is skipped), LF or CRLF. A line is empty, a comment starting with `#` in its first column, or `key=value` with no spaces around `=`. Keys: `settle_seconds` (1 to 60), `rescan_seconds` (1 to 60), `max_file_mib` (1 to 2048). A value is 1 to 4 decimal digits (no sign, no spaces). A line is at most 200 bytes, not counting its line ending. An error stops `bwarch.exe` at start with exit code 1 and the message `bwarch.conf line <n>: <message>` on stderr, where `<message>` is exactly one of `unknown key`, `duplicate key`, `missing =`, `not a number`, `out of range <lo>..<hi>`, `line too long`. The checks run on each line in this order and the first failure wins: `line too long`, `missing =` (no `=` in a line that is neither empty nor a comment), `unknown key` (the text before the first `=` is not one of the three keys, so `settle_seconds = 3` fails here), `duplicate key`, `not a number`, `out of range`. Parsing stops at the first bad line. `bww_conf_parse(const char *text, size_t len, bww_conf *out, int *err_line, const char **err_msg)` returns `BW_OK` or `BW_E_FORMAT`. A copy to start from is `bwarch.conf.example` in the project folder:

```text
# Hot Folder Archiver settings: key=value, no spaces around =
settle_seconds=2
rescan_seconds=5
max_file_mib=2048
```

### 7.10 Command-line programs

**`bwa`**: exit codes 0 success, 1 usage error, 2 any other failure. Usage text on stderr for exit 1:

```
usage: bwa pack <archive.bwa> <file>...
       bwa list <archive.bwa>
       bwa verify <archive.bwa>
       bwa extract <archive.bwa> <folder> [name]
```

A path that cannot be opened gives exit 2 and `bwa: cannot open: <path>` on stderr; a `pack` argument that is not a regular file gives exit 2 and `bwa: not a regular file: <path>`. An archive name for `pack` that does not end in `.bwa`, or a `pack` without files, is a usage error (exit 1). Any other failure status (for example a file above 2 GiB, more than 10 000 files, or a read error during `verify`) prints `bwa: <bw_status name>: <path>` (for example `bwa: BW_E_RANGE: big.bin`) on stderr and exits 2.

| Command | Behaviour and output |
|---------|----------------------|
| `bwa pack <archive> <file>...` | `archive` must end in `.bwa` (ASCII case-insensitive); 1 to 10 000 files. Entry name = the part of the path after the last `\` or `/`. Every name passes `bwa_name_check` and no two are equal under `bw_name_compare`, otherwise exit 2 with `bwa: unsafe name: <escaped>` or `bwa: duplicate name: <escaped>` on stderr and nothing is created. Existing archive: exit 2 with `bwa: archive exists: <path>`, file untouched. Per entry on stdout: `ADD<TAB><name><TAB><size><TAB><CRC as 8 uppercase hex digits>`; at the end `PACKED<TAB><n><TAB><total data bytes>`. I/O failure: exit 2 with `bwa: I/O error: <path>`, no `.tmp` left |
| `bwa list <archive>` | One line per entry on stdout: `<name><TAB><size><TAB><CRC as 8 uppercase hex digits><TAB><mtime as YYYY-MM-DDTHH:MM:SSZ>` with the name escaped. Invalid archive: exit 2, stderr `bwa: invalid archive: <part>` |
| `bwa verify <archive>` | Success: `OK<TAB><n>`, exit 0. Structural failure: stdout `FAIL<TAB><part>` with part `truncated`, `header`, `footer` or `toc`, exit 2. Damaged entries: one `FAIL<TAB>entry<TAB><escaped name>` per damaged entry (all are reported), then `FAILED<TAB><k><TAB><n>`, exit 2 |
| `bwa extract <archive> <folder> [name]` | `folder` must exist, else exit 2 with `bwa: no such folder: <path>`. With `name`: the entry whose name equals it exactly (case-sensitive), else exit 2 with `bwa: no such entry: <escaped>`. First `bwa_extract_check`; on failure stdout `UNSAFE<TAB><escaped name>` or `DUPLICATE<TAB><escaped name>`, exit 2, nothing written. Then each entry in order: stdout `EXTRACTED<TAB><name><TAB><size>`. Existing target: stdout `EXISTS<TAB><name>`, exit 2 (entries already extracted stay). CRC mismatch: stdout `FAIL<TAB>entry<TAB><name>`, exit 2. Invalid archive: as for `list` |

The environment variable `BWA_STATS=1` makes `bwa` print on stderr at exit `peak_working_set_bytes=<n>` and `heap_calls=<n>` (it calls `plat_process_peak_bytes()`).

**`bwarch.exe <root>`**: exit codes 0 normal exit, 1 start-up error, 2 the worker did not stop within 1 000 ms (stderr `bwarch: worker did not stop`). Start-up runs in this order; a failure prints `bwarch: <message>` on stderr and exits 1 (the one exception is step 5, whose message is the `bwarch.conf line <n>: ...` text of section 7.9 without the `bwarch:` prefix):

1. The argument count is not 1: `usage: bwarch <root-folder>`.
2. The root does not exist (`root folder not found`) or is longer than 200 bytes after `plat_full_path` (`root path too long`).
3. Create `Inbox`, `Processed`, `Rejected`, `Archive` when missing.
4. `plat_same_volume` is false for `Inbox` and `Processed`: `Inbox and Processed are on different volumes`.
5. Parse `bwarch.conf` (errors as in section 7.9).
6. Create the event queue (`bww_evq_create`), then call `bww_start`, which opens the journal (failure: `cannot open journal`), opens the watch on `Inbox` (failure: `cannot watch Inbox`) and starts the worker; then call `SDL_Init(SDL_INIT_VIDEO)` and open the SDL window (failure of either: `cannot open window`, after `bww_stop` has stopped the worker).

Restarting is safe: the start rescan processes whatever is in the Inbox.

### 7.11 Window specification (SDL3, 960 x 680 pixels, not resizable)

Create the window with `SDL_CreateWindowAndRenderer("Hot Folder Archiver", 960, 680, 0, &window, &renderer)` after `SDL_Init(SDL_INIT_VIDEO)`; the program uses a plain `int main(int argc, char **argv)` and does not include `SDL3/SDL_main.h`. All text uses `SDL_RenderDebugText` (8 x 8 pixel glyphs, ASCII only, which is why every name is escaped; scale 2 means `SDL_SetRenderScale(renderer, 2, 2)` around the call with the coordinates divided by 2). The loop calls `SDL_WaitEventTimeout(&event, 50)`; after each wake-up it drains `SDL_PollEvent`, calls `bww_evq_take` until `BW_E_EMPTY`, and redraws only when something changed (event taken, key or click handled, `SDL_EVENT_WINDOW_EXPOSED`). It measures the time between loop passes with `SDL_GetTicksNS` and keeps the maximum as `max_ui_gap_ms` (counted from the second pass).

| Item | Position (pixels) and content |
|------|-------------------------------|
| Background | RGB 20, 24, 32 |
| Title | (8, 8), scale 2, `Hot Folder Archiver`, RGB 230, 230, 230 |
| Root | (8, 30), scale 1, `root: ` plus the root path (longer than 100 characters: `...` plus the last 97 characters) |
| Status | (8, 46), scale 2: `RUNNING` in RGB 80, 200, 120, or `PAUSED` in RGB 255, 210, 0 |
| Counters | (8, 70), scale 1: `Waiting <n>   Moved <n>   Rejected <n>   Errors <n>` (three spaces between groups). `Waiting` counts slots in state WAITING, including settled files held back by Pause |
| Pause button | rectangle x 8, y 90, w 160, h 28, fill RGB 50, 60, 80, outline RGB 230, 230, 230; label `Pause` or `Resume`, centred; key `P` |
| Pack button | rectangle x 180, y 90, w 160, h 28, same style; label `Pack today`; key `A` |
| Key hint | (360, 100): `P pause/resume   A pack today   Esc quit` |
| Column header | y 130: `TIME` at x 8, `KIND` at x 80, `NAME` at x 168, `REASON` at x 560 |
| Event rows | newest first; row `i` (0 to 49) at y = 146 + 10 * i: local time `HH:MM:SS` at x 8; kind word at x 80 in the kind colour; name at x 168 (more than 44 characters: the first 43 plus `~`); reason text at x 560 (empty for code 0) |
| Kind colours | `seen` 160, 160, 160; `moved` 80, 200, 120; `rejected` 255, 160, 0; `error` 240, 80, 80; `packed` 100, 160, 255 |
| Keys and clicks | `P` toggles pause (`bww_pause`); `A` requests packing (`bww_request_pack`); `Esc` and the window close button quit. A left click inside a button rectangle does the same as its key (convert the position with `SDL_ConvertEventToRenderCoordinates`) |
| Event list | the UI copies each taken event into its own ring of 50 `bw_event` values; `bww_evq_take` has already released the queue block |
| Counters source | a `bww_stats_get` snapshot taken at each redraw |

Shutdown (R-14): Esc, the window close button, or Ctrl+C, Ctrl+Break or closing the console (`plat_on_interrupt` sets the stop flag, which the loop checks on every pass). The UI thread stores `max_ui_gap_ms` with `bww_set_ui_gap`, calls `bww_stop(h, 1000)`, destroys the queue, then `SDL_DestroyRenderer`, `SDL_DestroyWindow`, `SDL_Quit`.

### 7.12 Portability interface (`plat.h`) and the Windows calls to use

All paths are absolute UTF-8 with backslashes. The Windows code converts them to UTF-16 (`MultiByteToWideChar` with `CP_UTF8`) and prefixes the extended-length marker (backslash, backslash, question mark, backslash), so there is no 260-character limit. Only `src\plat\win32` includes `windows.h`.

| Function | Behaviour | Windows API |
|----------|-----------|-------------|
| `plat_file_open(path, mode, plat_file **out)`; modes `PLAT_READ`, `PLAT_CREATE_NEW`, `PLAT_APPEND` | `PLAT_READ` shares read, write and delete and refuses a reparse point with `BW_E_UNSAFE`; `PLAT_CREATE_NEW` fails with `BW_E_EXISTS` when the file exists; `PLAT_APPEND` creates the file if missing and shares read | `CreateFileW`, `GetFileInformationByHandle` |
| `plat_file_read(f, buf, cap, size_t *got)`, `plat_file_write(f, buf, n)`, `plat_file_seek(f, uint64_t off)`, `plat_file_size(f, uint64_t *n)`, `plat_file_flush(f)`, `plat_file_close(f)` | Plain semantics; `write` loops until all bytes are written | `ReadFile`, `WriteFile`, `SetFilePointerEx`, `GetFileSizeEx`, `FlushFileBuffers`, `CloseHandle` |
| `plat_file_stat(path, plat_stat *st)` | Fills `kind`, `size`, `mtime_ticks`, `mtime_unix_s` (`(ticks - 116444736000000000) / 10000000`, 0 when negative). `kind` is `PLAT_LINK` whenever the reparse-point attribute is set (tested first), else `PLAT_DIR` for a directory, `PLAT_FILE` for a regular file, `PLAT_OTHER` for anything else. Opens with access `FILE_READ_ATTRIBUTES` only and with the flags `FILE_FLAG_OPEN_REPARSE_POINT` and `FILE_FLAG_BACKUP_SEMANTICS`, so it never conflicts with a writer and never follows a link. Missing: `BW_E_NOTFOUND` | `CreateFileW`, `GetFileInformationByHandle` |
| `plat_probe_exclusive(path)` | `BW_OK` when the file opens with read access and share mode 0; `BW_E_BUSY` on a sharing violation (error 32); any other failure `BW_E_IO`. Opens with the flags `FILE_FLAG_OPEN_REPARSE_POINT` and `FILE_FLAG_BACKUP_SEMANTICS`, so it never follows a link | `CreateFileW` |
| `plat_move_atomic(src, dst)` | Never replaces, never copies. `BW_E_EXISTS` (error 80 or 183), `BW_E_CROSS_VOLUME` (error 17), `BW_E_NOTFOUND`, otherwise `BW_E_IO` | `MoveFileExW` with flags 0 |
| `plat_delete_file(path)`, `plat_mkdir(path)` (`BW_OK` if it already is a folder), `plat_full_path(in, out, cap)`, `plat_same_volume(a, b, int *same)` | Plain semantics | `DeleteFileW`, `CreateDirectoryW`, `GetFullPathNameW`, volume serial number from `GetFileInformationByHandle` |
| `plat_dir_list(path, cb, ctx)` | Calls `cb(name, kind, ctx)` for each entry except `.` and `..`, with `kind` decided by the same rule as `plat_file_stat` (the reparse-point attribute first); stops when `cb` returns non-zero | `FindFirstFileExW`, `FindNextFileW` |
| `plat_watch_open(path, plat_watch **out)`, `plat_watch_next(w, timeout_ms, char name[768], size_t *name_len)`, `plat_watch_close(w)` | Directory handle opened with `FILE_LIST_DIRECTORY`, all share flags, and the flags `FILE_FLAG_BACKUP_SEMANTICS` and `FILE_FLAG_OVERLAPPED`; filter `FILE_NOTIFY_CHANGE_FILE_NAME`, `FILE_NOTIFY_CHANGE_SIZE` and `FILE_NOTIFY_CHANGE_LAST_WRITE`; no subtree; 65 536-byte buffer. Returns one name per call (the rest are queued inside) for the actions added, modified and renamed-new-name; ignores removed and renamed-old-name. `BW_E_TIMEOUT` after `timeout_ms` with nothing queued. A completion of 0 bytes means the buffer overflowed: return `BW_E_LOST`. Close cancels the pending read | `ReadDirectoryChangesW`, `WaitForSingleObject`, `GetOverlappedResult`, `CancelIoEx` |
| `plat_mono_ms()`, `plat_utc_ms()`, `plat_local_time(int64_t utc_ms, plat_tm *out)` (year, month, day, hour, minute, second), `plat_sleep_ms(n)` | The monotonic clock never goes backwards; UTC is `FILETIME` converted to Unix milliseconds | `GetTickCount64`, `GetSystemTimeAsFileTime`, `SystemTimeToTzSpecificLocalTime`, `Sleep` |
| `plat_thread_start(fn, arg, plat_thread **out)`, `plat_thread_join(t, timeout_ms)` (`BW_E_BUSY` on timeout), `plat_mutex_create/lock/unlock/destroy`, `plat_atomic_load(volatile long *)`, `plat_atomic_store(volatile long *, long)` | Plain semantics | `CreateThread`, `WaitForSingleObject`, `CRITICAL_SECTION`, `InterlockedCompareExchange`, `InterlockedExchange` |
| `plat_on_interrupt(void (*fn)(void))`, `plat_process_peak_bytes(uint64_t *n)`, `plat_last_os_error()` | The handler is registered for Ctrl+C, Ctrl+Break and console close, and returns TRUE | `SetConsoleCtrlHandler`, `GetProcessMemoryInfo`, `GetLastError` |

The POSIX stub (`src\plat\posix\plat_posix.c`) defines every function above and returns `BW_E_UNSUPPORTED` (the time functions return 0). It must compile with `-Wall -Wextra -Wpedantic -Werror` under the `wsl` preset.

### 7.13 Watcher and queue interface (`bww.h`)

| Function | Behaviour |
|----------|-----------|
| `bw_clock` | struct of three function pointers `mono_ms()`, `utc_ms()`, `local_time(utc_ms, plat_tm *)`; the real one wraps `plat_*`, tests pass fakes |
| `bww_validate`, `bww_settle_step`, `bww_suffix_name(name, n, out, cap)` (`BW_E_RANGE` when it does not fit), `bww_conf_parse`, `bww_journal_format(utc_ms, kind, name, reason, info, out, cap, size_t *len)` | Pure functions of sections 7.5 to 7.9, testable without a file system |
| `bww_evq_create(bww_evq **out)`, `bww_evq_post(q, const bw_event *e)`, `bww_evq_take(q, bw_event *out)`, `bww_evq_destroy(q)` | One mutex guards a pool of 512 blocks of 128 bytes and a ring of 512 pointers. `post` acquires a block, copies and pushes; `BW_E_NOSPACE` when full (the worker then waits 10 ms and retries until stop). `take` pops, copies out and releases the block; `BW_E_EMPTY` when empty |
| `bww_start(const bww_config *cfg, const bw_clock *clk, bww_evq *q, bww_handle **out)`, `bww_pause(h, int paused)`, `bww_request_pack(h)`, `bww_stats_get(h, bww_stats *out)`, `bww_set_ui_gap(h, int64_t ms)`, `bww_stop(h, int timeout_ms)`, `bww_destroy(h)` | `bww_config` holds the root and the three `bww_conf` settings `settle_seconds`, `rescan_seconds` and `max_file_mib`. `bww_stats` holds `waiting`, `moved`, `rejected`, `errors` (all `uint32_t`) and `paused`. Pause and resume write the journal lines `pause` and `resume` from the worker |
| `bww_pack` (called by the worker) | Pack today: source folder `Processed\<local date>`; when it is missing or has no regular file: event `error` with reason `NOTHING_TO_PACK`. Otherwise the entries are all regular files of the folder sorted with `bw_name_compare` (more than 10 000: `PACK_FAILED`); archive path `Archive\<date>.bwa`, or `Archive\<date> (n).bwa` with the suffix rule of section 7.7 when the name exists; every entry name passes `bwa_name_check` (else `PACK_FAILED`); the writer's cancel callback reads the stop flag. Success: journal line `packed` (name = archive file name, info `entries=<n>`) and event `packed` (size = archive size). Cancelled: reason `ABORTED`. Other failure: reason `PACK_FAILED`. A failed pack posts the `error` event only and writes no journal line. Source files are never deleted. Packing runs on the worker thread, so the watcher waits meanwhile |

### 7.14 Formats and error rules

| Topic | Rule |
|-------|------|
| Time zone | UTC in the journal, the archive and `bw_event`; local time for `Processed\YYYY-MM-DD` folders, `Archive\YYYY-MM-DD.bwa` names and the window's time column |
| Rounding | Milliseconds are dropped by floor when formatting; modified times are stored in whole seconds by floor |
| Text encoding | UTF-8 everywhere in project code; UTF-16 only inside `src\plat\win32`; journal lines end with LF |
| Currency | none |
| `stat` finds the file gone while processing | the slot is freed silently |
| Exclusive probe fails | wait; no event, no error |
| Move fails (not a name clash) | no retry; journal `error`; the slot is PARKED; `error` event |
| Journal write fails | the file is not moved; reason `JOURNAL_FAILED`; the slot is PARKED |
| Event queue full | the worker waits 10 ms and retries until stop; the journal is already written |
| Notification buffer lost | rescan |
| `plat_watch_next` returns `BW_E_IO` | one `error` event with reason `WATCH_FAILED` and one journal line; the worker continues with rescans every `rescan_seconds` only |
| Pack fails | tmp file deleted; `error` event; source files untouched |
| Restart | start-up rescan; processing is idempotent because processed files are no longer in the Inbox |
| `bwa pack` twice | not idempotent by design: the second call exits 2 (`archive exists`) |

## 8. Security and identity

No accounts, no network, no secrets. The program runs as the signed-in Windows user and needs write access only to the root folder; it never needs administrator rights. The only actors are the Windows user who runs it and the customers who can write to the Inbox.

| Operation | Who may do it | Control |
|-----------|---------------|---------|
| Drop a file in `Inbox` | any customer with folder access | validation, settle rule, reason codes |
| Run `bwarch`, press Pack today | the signed-in user | file-system permissions of the root |
| Read `journal.log` and `Archive\*.bwa` | Lena, Kwame | read sharing on the journal; archives are ordinary files |

**Archive name rules (`bwa_name_check`).** All must hold; otherwise `BW_E_UNSAFE`.

| Rule | Text |
|------|------|
| N1 | length 1 to 255 bytes |
| N2 | valid UTF-8 (`bw_utf8_valid`) |
| N3 | no byte `0x00` to `0x1F` and no `0x7F` |
| N4 | none of the characters `<`, `>`, `:`, `"`, `/`, `\`, `\|`, `?`, `*` |
| N5 | does not end with a space or a dot (this also rejects `.` and `..`) |
| N6 | the stem is not a reserved device name (`bw_name_stem_reserved`) |
| N7 | does not end with `.bwa-part` (ASCII case-insensitive), the temporary suffix used by extract |

**Threats and mitigations**

| Id | Threat | Mitigation | Test |
|----|--------|------------|------|
| T1 | Path traversal or alternate data stream through an entry name | Rules N1 to N7; flat names; every name is checked before anything is written | AT-06, AT-07 |
| T2 | Huge or inconsistent lengths in an archive | Limits of section 6.1; the open sequence validates before any large allocation; allocation-limit test | AT-08 |
| T3 | Integer overflow in offsets and sizes | `bw_add_u64`, `bw_mul_u64`; comparisons written as `offset <= file_size && length <= file_size - offset` (CERT INT30-C, ARR30-C) | unit vectors of section 11.1 |
| T4 | File replaced between check and use (TOCTOU) | `plat_file_stat` uses one handle; the Inbox file is moved by name (a replacement link would be moved as a link, never followed); `PLAT_READ` refuses reparse points | AT-11 (link row) |
| T5 | A file name forges a journal line | `bw_escape` for every name; TAB, LF, CR and backslash become escape sequences | AT-13 |
| T6 | Half-copied file processed | settle rule with the exclusive probe | AT-10 |
| T7 | Crash leaves a half-written archive or extracted file | `.tmp` and `.bwa-part` files are renamed only after flush; a stale `.tmp` is deleted at the next writer open | AT-03 |
| T8 | Disk full during pack or journal write | `BW_E_IO`; tmp file deleted; `PACK_FAILED` or `JOURNAL_FAILED` event; no file is moved without its journal line | review checklist item 5 (section 15) |
| T9 | Link or junction in the Inbox | reason `LINK`, moved as a link, never followed | AT-11 |
| T10 | Memory errors in parsing | ASan and UBSan gates; every allocation checked; one cleanup path | AT-17 |
| T11 | An administrator edits the journal | out of scope; stated in the README | README text (section 15 item 2) |
| T12 | CRC-32 is not authentication: an attacker can recompute it | stated in the README; a SHA-256 manifest is stretch goal 2 | README text (section 15 item 2) |

Input limits: file name 100 bytes in the Inbox and 255 in an archive; 10 000 entries; 2 GiB per file; 640-byte journal lines; 200-byte `bwarch.conf` lines and root path.

## 9. Setup

Follow this top to bottom on a clean Windows 10 22H2 or Windows 11 x64 PC. No accounts or API keys are needed. Use Windows PowerShell (not as administrator) unless a step says otherwise.

### 9.1 Tools

| Tool | Version | Why | Install | Check and expected output |
|------|---------|-----|---------|---------------------------|
| Git | 2.x | clone vcpkg, keep your history | `winget install --id Git.Git -e` | `git --version` prints `git version 2.` and more |
| CMake | 4.x (3.21 is the minimum the presets need) | build system | `winget install --id Kitware.CMake -e` | `cmake --version`: first line starts with `cmake version 4.` |
| Build Tools for Visual Studio 2022 | MSVC toolset v143 | C compiler, linker, ASan, `/analyze` | `winget install --id Microsoft.VisualStudio.2022.BuildTools -e --override "--passive --wait --add Microsoft.VisualStudio.Workload.VCTools --includeRecommended"` (the recommended components include "C++ AddressSanitizer") | in **Developer PowerShell for VS 2022** (Start menu): `cl` prints `Microsoft (R) C/C++ Optimizing Compiler Version 19.` and a version number; `where.exe clang_rt.asan_dynamic-x86_64.dll` prints one path |
| vcpkg | any current checkout; SDL3 is pinned in `vcpkg.json` | downloads and builds SDL3 | `git clone https://github.com/microsoft/vcpkg.git "$HOME\vcpkg"`, then `& "$HOME\vcpkg\bootstrap-vcpkg.bat" -disableMetrics`, then `[Environment]::SetEnvironmentVariable("VCPKG_ROOT", "$HOME\vcpkg", "User")`; close and reopen the terminal | `$env:VCPKG_ROOT` prints your vcpkg path; `& "$env:VCPKG_ROOT\vcpkg.exe" version` prints `vcpkg package management program version` |
| WSL 2 with Ubuntu 24.04 | gcc 13, CMake 3.28 | compile-only check of the POSIX stub and UBSan runs | PowerShell as administrator: `wsl --install -d Ubuntu-24.04`; restart; open Ubuntu; run `sudo apt update` then `sudo apt install -y build-essential cmake` | in Ubuntu: `gcc --version` first line contains `gcc (Ubuntu 13.`; `cmake --version` prints `cmake version 3.` |
| Editor (once) | VS Code | editing, diagrams | `winget install --id Microsoft.VisualStudioCode -e`; then `code --install-extension ms-vscode.cpptools`, `code --install-extension ms-vscode.cmake-tools`, `code --install-extension hediet.vscode-drawio` | `code --version` prints a version |

If winget is unavailable use the download pages https://git-scm.com/download/win, https://cmake.org/download/, https://visualstudio.microsoft.com/downloads/ (section Tools for Visual Studio) and https://code.visualstudio.com/.

### 9.2 Environment variables

| Name | Required | Value | Used by |
|------|----------|-------|---------|
| `VCPKG_ROOT` | yes | path of your vcpkg checkout, for example `C:\Users\rosa\vcpkg` | the toolchain entry of `CMakePresets.json` |
| `BWA_STATS` | no | `1` prints peak working set and heap-call count at exit | `bwa.exe` (NF-1 measurement) |

### 9.3 Project folder, configuration files and first configure

1. Create the project folder `$HOME\code101\p10\bwarch` and its layout, and start Git (PowerShell):

```powershell
$p = "$HOME\code101\p10\bwarch"
"src\base","src\plat\win32","src\plat\posix","src\archive","src\watcher","apps\bwa","apps\bwarch","tests","docs","diagrams","scripts" | ForEach-Object { New-Item -ItemType Directory -Force -Path "$p\$_" | Out-Null }
Set-Location $p
git init
```

   Expected: `git init` prints `Initialized empty Git repository in` and the path.
2. Create `.gitignore`:

```text
build/
vcpkg_installed/
tmp/
dist/
```

3. Create `vcpkg.json` (the baseline and the pin come in the next step):

```json
{
  "$schema": "https://raw.githubusercontent.com/microsoft/vcpkg-tool/main/docs/vcpkg.schema.json",
  "name": "bwarch",
  "version-string": "1.0.0",
  "description": "Hot Folder Archiver",
  "dependencies": [
    "sdl3"
  ]
}
```

4. Run `& "$env:VCPKG_ROOT\vcpkg.exe" x-update-baseline --add-initial-baseline` in the project folder. Expected: `vcpkg.json` gains a line `"builtin-baseline"` with 40 hexadecimal characters taken from your vcpkg checkout (never type that value by hand). Then add the `overrides` block so everyone builds SDL3 3.4.22. The finished file looks like this (the baseline value is an example; keep your own):

```json
{
  "$schema": "https://raw.githubusercontent.com/microsoft/vcpkg-tool/main/docs/vcpkg.schema.json",
  "name": "bwarch",
  "version-string": "1.0.0",
  "description": "Hot Folder Archiver",
  "builtin-baseline": "0123456789abcdef0123456789abcdef01234567",
  "dependencies": [
    "sdl3"
  ],
  "overrides": [
    { "name": "sdl3", "version": "3.4.22" }
  ]
}
```

   Key by key: `name` is the lowercase project name; `version-string` is free text; `builtin-baseline` is the vcpkg commit that defines "latest"; `dependencies` lists the libraries to build; `overrides` forces exactly SDL3 3.4.22 (the release this window specification was written against). You change none of these values.
5. Create `CMakePresets.json`:

```json
{
  "version": 3,
  "cmakeMinimumRequired": { "major": 3, "minor": 21, "patch": 0 },
  "configurePresets": [
    {
      "name": "windows-base",
      "hidden": true,
      "toolchainFile": "$env{VCPKG_ROOT}/scripts/buildsystems/vcpkg.cmake",
      "cacheVariables": { "VCPKG_INSTALLED_DIR": "${sourceDir}/vcpkg_installed" },
      "condition": { "type": "equals", "lhs": "${hostSystemName}", "rhs": "Windows" }
    },
    {
      "name": "dev",
      "displayName": "Debug, warnings as errors",
      "inherits": "windows-base",
      "binaryDir": "${sourceDir}/build/dev",
      "cacheVariables": { "CMAKE_BUILD_TYPE": "Debug" }
    },
    {
      "name": "asan",
      "displayName": "Debug with AddressSanitizer",
      "inherits": "windows-base",
      "binaryDir": "${sourceDir}/build/asan",
      "cacheVariables": { "CMAKE_BUILD_TYPE": "Debug", "BW_SANITIZE": "ON" }
    },
    {
      "name": "analyze",
      "displayName": "Debug with MSVC /analyze",
      "inherits": "windows-base",
      "binaryDir": "${sourceDir}/build/analyze",
      "cacheVariables": { "CMAKE_BUILD_TYPE": "Debug", "BW_ANALYZE": "ON" }
    },
    {
      "name": "pool-malloc",
      "displayName": "Debug, pool backed by malloc (comparison)",
      "inherits": "windows-base",
      "binaryDir": "${sourceDir}/build/pool-malloc",
      "cacheVariables": { "CMAKE_BUILD_TYPE": "Debug", "BW_POOL_USE_MALLOC": "ON" }
    },
    {
      "name": "release",
      "displayName": "Release with hardening flags",
      "inherits": "windows-base",
      "binaryDir": "${sourceDir}/build/release",
      "cacheVariables": { "CMAKE_BUILD_TYPE": "Release", "BW_HARDEN": "ON" }
    },
    {
      "name": "wsl",
      "displayName": "Linux gcc: ASan and UBSan, no apps",
      "generator": "Unix Makefiles",
      "binaryDir": "${sourceDir}/build/wsl",
      "condition": { "type": "equals", "lhs": "${hostSystemName}", "rhs": "Linux" },
      "cacheVariables": { "CMAKE_BUILD_TYPE": "Debug", "BW_SANITIZE": "ON", "BW_BUILD_APPS": "OFF" }
    }
  ],
  "buildPresets": [
    { "name": "dev", "configurePreset": "dev", "configuration": "Debug" },
    { "name": "asan", "configurePreset": "asan", "configuration": "Debug" },
    { "name": "analyze", "configurePreset": "analyze", "configuration": "Debug" },
    { "name": "pool-malloc", "configurePreset": "pool-malloc", "configuration": "Debug" },
    { "name": "release", "configurePreset": "release", "configuration": "Release" },
    { "name": "wsl", "configurePreset": "wsl" }
  ],
  "testPresets": [
    { "name": "dev", "configurePreset": "dev", "configuration": "Debug", "output": { "outputOnFailure": true } },
    { "name": "asan", "configurePreset": "asan", "configuration": "Debug", "output": { "outputOnFailure": true } },
    { "name": "pool-malloc", "configurePreset": "pool-malloc", "configuration": "Debug", "output": { "outputOnFailure": true } },
    { "name": "wsl", "configurePreset": "wsl", "output": { "outputOnFailure": true } }
  ]
}
```

   Key by key: `version` 3 is the preset format CMake 3.21 reads; `toolchainFile` plugs vcpkg into CMake; `VCPKG_INSTALLED_DIR` makes all presets share one SDL3 build in `vcpkg_installed` (so SDL3 is built once); `condition` limits a preset to its operating system; `binaryDir` is each preset's own build folder (never edit its contents); `BW_SANITIZE`, `BW_ANALYZE`, `BW_HARDEN`, `BW_POOL_USE_MALLOC` and `BW_BUILD_APPS` are the options of the next file; `configuration` selects Debug or Release for the Visual Studio generator.
6. Create the top-level `CMakeLists.txt`:

```cmake
cmake_minimum_required(VERSION 3.21)
project(bwarch VERSION 1.0.0 LANGUAGES C)

set(CMAKE_C_STANDARD 17)
set(CMAKE_C_STANDARD_REQUIRED ON)
set(CMAKE_C_EXTENSIONS OFF)
set(CMAKE_RUNTIME_OUTPUT_DIRECTORY ${CMAKE_BINARY_DIR}/bin)

option(BW_WERROR "Treat warnings as errors" ON)
option(BW_SANITIZE "AddressSanitizer (plus UBSan with gcc)" OFF)
option(BW_ANALYZE "MSVC /analyze" OFF)
option(BW_HARDEN "MSVC hardening flags" OFF)
option(BW_BUILD_APPS "Build bwa and bwarch" ON)
option(BW_POOL_USE_MALLOC "Pool blocks come from malloc (comparison build)" OFF)

if(BW_SANITIZE AND MSVC)
  # MSVC AddressSanitizer does not work with the /RTC runtime checks
  string(REGEX REPLACE "/RTC[1csu]+" "" CMAKE_C_FLAGS_DEBUG "${CMAKE_C_FLAGS_DEBUG}")
endif()

function(bw_target_defaults target)
  if(MSVC)
    target_compile_options(${target} PRIVATE /W4 /utf-8 /external:W0)
    if(BW_WERROR)
      target_compile_options(${target} PRIVATE /WX)
    endif()
    if(BW_SANITIZE)
      target_compile_options(${target} PRIVATE /fsanitize=address)
      target_link_options(${target} PRIVATE /INCREMENTAL:NO)
    endif()
    if(BW_ANALYZE)
      target_compile_options(${target} PRIVATE /analyze /analyze:external-)
    endif()
    if(BW_HARDEN)
      target_compile_options(${target} PRIVATE /GS /sdl /guard:cf)
      target_link_options(${target} PRIVATE /guard:cf /DYNAMICBASE /NXCOMPAT /HIGHENTROPYVA)
    endif()
  else()
    target_compile_options(${target} PRIVATE -Wall -Wextra -Wpedantic)
    if(BW_WERROR)
      target_compile_options(${target} PRIVATE -Werror)
    endif()
    if(BW_SANITIZE)
      target_compile_options(${target} PRIVATE -fsanitize=address,undefined -fno-omit-frame-pointer -g -O1)
      target_link_options(${target} PRIVATE -fsanitize=address,undefined)
    endif()
  endif()
endfunction()

enable_testing()

foreach(sub src/base src/plat src/archive src/watcher apps/bwa apps/bwarch tests)
  if(EXISTS ${CMAKE_SOURCE_DIR}/${sub}/CMakeLists.txt)
    if(NOT sub MATCHES "^apps/" OR BW_BUILD_APPS)
      add_subdirectory(${sub})
    endif()
  endif()
endforeach()

if(TARGET bwa AND TARGET bwarch)
  install(TARGETS bwa bwarch RUNTIME DESTINATION .)
  install(FILES $<TARGET_RUNTIME_DLLS:bwarch> DESTINATION .)
endif()
```

   Block by block: the `option` lines are the switches the presets set; the `string(REGEX REPLACE ...)` removes the debug runtime checks that clash with ASan; `bw_target_defaults` gives every target `/W4 /WX` (or `-Wall -Wextra -Wpedantic -Werror`) plus the sanitizer, analysis or hardening flags when the option is on (`/external:W0` silences warnings from system headers); the `foreach` adds each module folder as soon as it has a `CMakeLists.txt`, so you add modules week by week; `CMAKE_RUNTIME_OUTPUT_DIRECTORY` puts every program in `build\<preset>\bin\<Config>\`; the `install` block serves the release step.
7. Create `bwarch.conf.example` with the content of section 7.9.
8. Run the first configure in **Developer PowerShell for VS 2022**, in the project folder: `cmake --preset dev`. The first run downloads and builds SDL3 (several minutes). Expected: lines such as `Installing` and `sdl3` (typical text), then `-- Build files have been written to:` and the path `build/dev`. If it stops with a message about the toolchain file, `VCPKG_ROOT` is not set in this terminal: reopen the terminal and retry.
9. Smoke check of the environment (every command must succeed as described in section 9.1): `git --version`, `cmake --version`, `cl`, `where.exe clang_rt.asan_dynamic-x86_64.dll`, `& "$env:VCPKG_ROOT\vcpkg.exe" version`, and step 8.
10. Create the per-module CMake files, each in the week its module starts (week 1 creates `src\base`, `src\plat`, `src\archive`, `apps\bwa`, `apps\bwarch` and `tests`). Every file is shown in full.

   `src\base\CMakeLists.txt`:

```cmake
file(GLOB BW_BASE_SOURCES CONFIGURE_DEPENDS ${CMAKE_CURRENT_SOURCE_DIR}/*.c)
add_library(bw_base STATIC ${BW_BASE_SOURCES})
target_include_directories(bw_base PUBLIC ${CMAKE_CURRENT_SOURCE_DIR})
target_compile_definitions(bw_base PUBLIC
  $<$<CONFIG:Debug>:BW_DEBUG_FILL=1>
  $<$<BOOL:${BW_POOL_USE_MALLOC}>:BW_POOL_USE_MALLOC=1>)
bw_target_defaults(bw_base)
```

   `src\plat\CMakeLists.txt`:

```cmake
if(WIN32)
  file(GLOB BW_PLAT_SOURCES CONFIGURE_DEPENDS ${CMAKE_CURRENT_SOURCE_DIR}/win32/*.c)
else()
  file(GLOB BW_PLAT_SOURCES CONFIGURE_DEPENDS ${CMAKE_CURRENT_SOURCE_DIR}/posix/*.c)
endif()
add_library(bw_plat STATIC ${BW_PLAT_SOURCES})
target_include_directories(bw_plat PUBLIC ${CMAKE_CURRENT_SOURCE_DIR})
target_link_libraries(bw_plat PUBLIC bw_base)
if(WIN32)
  target_compile_definitions(bw_plat PRIVATE UNICODE _UNICODE WIN32_LEAN_AND_MEAN NOMINMAX)
  target_link_libraries(bw_plat PUBLIC psapi)
endif()
bw_target_defaults(bw_plat)
```

   `src\archive\CMakeLists.txt`:

```cmake
file(GLOB BW_ARCHIVE_SOURCES CONFIGURE_DEPENDS ${CMAKE_CURRENT_SOURCE_DIR}/*.c)
add_library(bw_archive STATIC ${BW_ARCHIVE_SOURCES})
target_include_directories(bw_archive PUBLIC ${CMAKE_CURRENT_SOURCE_DIR})
target_link_libraries(bw_archive PUBLIC bw_plat)
bw_target_defaults(bw_archive)
```

   `src\watcher\CMakeLists.txt` (created in week 3):

```cmake
file(GLOB BW_WATCHER_SOURCES CONFIGURE_DEPENDS ${CMAKE_CURRENT_SOURCE_DIR}/*.c)
add_library(bw_watcher STATIC ${BW_WATCHER_SOURCES})
target_include_directories(bw_watcher PUBLIC ${CMAKE_CURRENT_SOURCE_DIR})
target_link_libraries(bw_watcher PUBLIC bw_archive bw_plat)
bw_target_defaults(bw_watcher)
```

   `apps\bwa\CMakeLists.txt`:

```cmake
file(GLOB BWA_SOURCES CONFIGURE_DEPENDS ${CMAKE_CURRENT_SOURCE_DIR}/*.c)
add_executable(bwa ${BWA_SOURCES})
target_link_libraries(bwa PRIVATE bw_archive)
bw_target_defaults(bwa)
```

   `apps\bwarch\CMakeLists.txt`:

```cmake
find_package(SDL3 CONFIG REQUIRED)
file(GLOB BWARCH_SOURCES CONFIGURE_DEPENDS ${CMAKE_CURRENT_SOURCE_DIR}/*.c)
add_executable(bwarch ${BWARCH_SOURCES})
target_link_libraries(bwarch PRIVATE SDL3::SDL3)
if(TARGET bw_watcher)
  target_link_libraries(bwarch PRIVATE bw_watcher)
endif()
bw_target_defaults(bwarch)
```

   `tests\CMakeLists.txt`:

```cmake
function(bw_add_test name)
  if(EXISTS ${CMAKE_CURRENT_SOURCE_DIR}/${name}.c)
    add_executable(${name} ${name}.c)
    target_link_libraries(${name} PRIVATE ${ARGN})
    bw_target_defaults(${name})
    add_test(NAME ${name} COMMAND ${name} WORKING_DIRECTORY ${CMAKE_BINARY_DIR})
  endif()
endfunction()

bw_add_test(test_base bw_base)
bw_add_test(test_alloc bw_base)
if(WIN32)
  bw_add_test(test_archive bw_archive)
  bw_add_test(test_watcher bw_watcher)
  bw_add_test(test_evq bw_watcher)
  bw_add_test(test_plat bw_plat)
endif()
```

   Key by key: `file(GLOB ... CONFIGURE_DEPENDS)` picks up new `.c` files when you build; `PUBLIC` include directories let dependants write `#include "bw_status.h"`; `psapi` provides `GetProcessMemoryInfo`; `UNICODE`, `_UNICODE`, `WIN32_LEAN_AND_MEAN` and `NOMINMAX` select the wide-character API and keep `windows.h` small; tests run in the build folder (`WORKING_DIRECTORY`), where they create their own `tmp\` folders and delete them first. `tests\minitest.h` is the file of C 201 lesson 07, Step 3, copied unchanged, plus one macro that you add: `CHECK_U64_EQ(actual, expected)`, which compares as `unsigned long long` and prints with `%llu` (the lesson's `CHECK_INT_EQ` converts to `long long`). Every test program includes `minitest.h` and ends with `return mt_summary();`.
11. Build and test commands from week 1 on (Developer PowerShell for VS 2022, project folder): `cmake --build --preset dev`, then `ctest --preset dev`. The programs are in `build\dev\bin\Debug\` (`bwa.exe`, `bwarch.exe`); the vcpkg toolchain copies `SDL3.dll` next to `bwarch.exe`.
12. Linux side (weeks 2 and 4), in Ubuntu with the project folder reached as `/mnt/c/Users/<your user name>/code101/p10/bwarch`: `cmake --preset wsl`, `cmake --build --preset wsl`, `ctest --preset wsl`.
13. Cleanup of the demo data, in PowerShell: `Remove-Item -Recurse -Force "$HOME\bwdemo","$HOME\bwdemo-src","$HOME\bwdemo-out","$HOME\bwbig","$HOME\big.bwa","$HOME\bwdemo-bad.bwa" -ErrorAction SilentlyContinue`. Docker is not used, so there is nothing else to stop.

## 10. Sprint plan

Total 40 hours. Each week ends with a demo against its exit criteria. Items run in the order listed; nothing uses a module from a later week.

| Week | Phase | Deliverables, in order (hours) | Requirements | Exit criteria (runnable) |
|------|-------|-------------------------------|--------------|--------------------------|
| 1 (10 h) | Walking skeleton and archive format | 1. Install the tools and run the smoke check, sections 9.1 and 9.3 step 9 (1.5). 2. Repository, `vcpkg.json`, presets, top-level CMake, first `cmake --preset dev` (1.5). 3. `bw_base`: `bw_status.h`, `bw_alloc`, `bw_checked.h`, `bw_le.h`, `bw_crc32`, `bw_escape`, `bw_format_utc`, with `test_base` (2.5). 4. `plat.h` and the Windows functions the archive needs (`plat_file_*`, `plat_file_stat`, `plat_move_atomic`, `plat_delete_file`, `plat_mkdir`, `plat_full_path`, `plat_last_os_error`, time) plus a POSIX stub file for those functions (1.0). 5. `bw_archive`: writer, reader open steps 1 to 5 (rows copied into one `bw_malloc` block; the arena replaces it in week 2), `bwa pack` (without the name check, added in week 2) and `bwa list`, with `test_archive` (2.5). 6. `bwarch` skeleton: an SDL3 window 960 x 680 that closes on Esc (1.0) | R-01, R-04 (open sequence), R-11 (interface), R-13 (warnings) | `cmake --build --preset dev` prints no warning; `ctest --preset dev` passes with `test_base` and `test_archive`; AT-01, AT-02 and AT-03 pass; `build\dev\bin\Debug\bwarch.exe` opens a window titled `Hot Folder Archiver` and Esc closes it |
| 2 (10 h) | Hostile input and allocators | 1. Remaining `bw_text` functions (`bw_utf8_valid`, `bw_name_stem_reserved`, `bw_name_compare`), `bwa_name_check`, name check wired into `bwa pack` (1.0). 2. `bwa_verify_entry`, `bwa_extract_check`, `bwa_extract_entry`, `bwa verify`, `bwa extract` (2.5). 3. Forge helper, truncated and hostile archive tests, `scripts\byteflip.ps1` (2.0). 4. `bw_arena` and `bw_pool` with `test_alloc`; reader switched to the arena (2.0). 5. `asan`, `analyze`, `pool-malloc` and `wsl` presets run and fixed (1.5). 6. `docs\FORMAT.md` (1.0) | R-02, R-03, R-04, R-10 (allocators), R-13 | AT-04 to AT-08 pass; AT-14 passes for the arena, pool and counter vectors; `ctest --preset asan`, `ctest --preset pool-malloc` and `ctest --preset wsl` pass; `cmake --build --preset analyze` prints no warning |
| 3 (10 h) | Portability and watcher | 1. Windows `plat_watch_*`, `plat_probe_exclusive`, `plat_dir_list`, threads, mutex, atomics, `plat_on_interrupt`, `plat_process_peak_bytes`, with `test_plat` (2.5). 2. `bww_validate`, `bww_settle_step`, `bww_suffix_name`, `bww_move` with `test_watcher` (2.5). 3. `bww_journal` and `bww_conf` with tests (1.5). 4. `bww_evq`, `bww_worker`, `bww_stats` with `test_evq`, and the start-up sequence of section 7.10 wired into `apps\bwarch\main.c` (the window from week 1 stays empty; Esc stops the worker) (2.5). 5. `scripts\make-demo-files.ps1`, `slow-copy.ps1`, `burst.ps1`, `check-journal.ps1` and the kill test (1.0) | R-05 to R-09, R-11 (watcher behind `plat`), R-16 | AT-09 to AT-13 and AT-20 pass; `ctest --preset dev` and `ctest --preset asan` pass; after the kill test `scripts\check-journal.ps1` prints no error |
| 4 (10 h) | Front end and ship | 1. Window per section 7.11 with counters, list, Pause (3.0). 2. `bww_pack` and the Pack today button (1.0). 3. Shutdown: Esc, Ctrl+C, the `stop` line, the join timeout (1.0). 4. POSIX stub completed for every `plat_*` function and `wsl` compile check (1.0). 5. Burst and non-functional measurements, fixes (1.5). 6. README, `docs\adr.md`, `docs\verification.md`, release zip and SHA-256 file (1.5). 7. Demo rehearsal with section 11.3 (1.0) | R-12, R-14, R-15, R-17, R-11 (stub), all Must items | AT-15 to AT-19 and AT-21 pass; the demo script of section 11.3 runs without edits; the `asan` build repeats it with no report |

If time runs short, cut in this order: R-17, then the stub completeness of item 4 in week 4 (keep the `plat.h` boundary), then the Pause button. Never cut the settle rule or the write-ahead journal. Week 3 is the riskiest week; if it slips, make the worker rescan every 250 ms and add the notification call afterwards.

## 11. Verification

Record every result in `docs\verification.md` (check, command, date, result). Run PowerShell commands in the project folder unless stated.

### 11.1 Unit-test vectors (required)

| Area | Required checks |
|------|-----------------|
| CRC-32 | `""` is `00000000`; `"a"` is `E8B7BE43`; `"abc"` is `352441C2`; `"123456789"` is `CBF43926`; `"1234"` then `"56789"` chained equals `CBF43926` |
| Checked math | `bw_add_u64(UINT64_MAX, 1)` overflows; `bw_add_u64(UINT64_MAX - 1, 1)` is `UINT64_MAX`; `bw_mul_u64(4294967296, 4294967296)` overflows; `bw_mul_u64(4294967296, 2147483648)` is `9223372036854775808`; on overflow `*out` is unchanged |
| Little-endian | `bw_le_put32` of `0x352441C2` gives bytes `C2 41 24 35`; `bw_le_get64` of `10 00 00 00 00 00 00 00` is 16 |
| Escape | `a<TAB>b` gives `a\tb`; `a\b` gives `a\\b`; UTF-8 `é` gives `\xC3\xA9`; byte `0x7F` gives `\x7F`; `abcdefgh` with `cap` 5 gives `abcd` and `truncated` 1; the bytes `a`, `b`, `0x01` with `cap` 5 give `ab` and `truncated` 1 |
| UTF-8 | valid: `A`, `C3 A9`, `E2 82 AC`, `F0 9F 98 80`; invalid: `C0 AF`, `C3 28`, `ED A0 80`, `F4 90 80 80`, `E2 82`, `80` |
| Names (`bwa_name_check`) | accepted: `job.pdf`, `job (2).pdf`, `r<C3 A9>sum<C3 A9>.txt`, `a.b.c`, `CONSOLE.txt`, `COM10.txt`, `x`, 255 bytes of `a`; rejected: the 20 names of AT-06, a 256-byte name, byte `0x7F` inside a name, `C0 AF`, `ED A0 80`, `COM<C2 B9>.txt` |
| Time | `bw_format_utc(0)` is `1970-01-01T00:00:00Z`; `1000000000000` is `2001-09-09T01:46:40Z`; `1709164800000` is `2024-02-29T00:00:00Z`; `1795996800000` is `2026-11-30T00:00:00Z`; `1796083199999` is `2026-11-30T23:59:59Z` |
| Arena | capacity 64: `alloc(10,1)` at offset 0; `alloc(8,8)` at offset 16; `alloc(48,1)` gives `BW_E_NOSPACE` and `used` stays 24; `alloc(SIZE_MAX,1)` gives `BW_E_NOSPACE`; `alloc(4,3)` gives `BW_E_ARG`; after reset `alloc(64,1)` succeeds; in Debug the first 24 bytes read `0xDD` after reset |
| Pool | `create(16,3)`: three acquires succeed with distinct pointers, the fourth gives `BW_E_NOSPACE`; releasing the middle block and acquiring returns that block; releasing a block and then releasing the same block again gives `BW_E_DOUBLE_RELEASE`; `block + 1`, NULL and a stack address give `BW_E_BADPTR` |
| Allocation counters | 1 000 acquire and release pairs change `bw_heap_calls()` by 0 in the default build and by 2 000 in the `pool-malloc` build (the test reads `BW_POOL_USE_MALLOC`); after `bw_heap_set_limit(4194304)` a 5 MiB `bw_malloc` returns `BW_E_NOMEM` |
| Settle | `settle_ms` 2000, slot created at t=0 with size 10 and mtime M: step at 0 with the same values gives `WAITING`; at 1999 `WAITING`; at 2000 with probe ok `SETTLED`; at 2000 with probe false `WAITING` and `last_change_ms` 2000; at 3000 with size 11 `CHANGED` and `last_change_ms` 3000; at 4999 `WAITING`; at 5000 with probe ok `SETTLED` |
| Suffix | `job.pdf`,2 gives `job (2).pdf`; `a.tar.gz`,2 gives `a.tar (2).gz`; `.hidden`,2 gives `.hidden (2)`; `job`,3 gives `job (3)`; a `cap` that is too small gives `BW_E_RANGE` |
| Validation | the table of AT-11 |
| Journal format | `bww_journal_format(1795996800000, moved, "job.pdf", none, "Processed/2026-11-30/job.pdf")` gives `2026-11-30T00:00:00Z<TAB>moved<TAB>job.pdf<TAB>-<TAB>Processed/2026-11-30/job.pdf<LF>`; the name `a<TAB>b<LF>c` appears as `a\tb\nc` and the line has exactly four TABs and one LF; a 300-character name is cut to 240 characters plus `...` |
| Conf | empty text gives 2, 5, 2048; `settle_seconds=3<LF>` gives 3; CRLF accepted; `# note` and blank lines ignored; errors: `settle_seconds=0` gives line 1 `out of range 1..60`; `settle_seconds=abc` `not a number`; `foo=1` `unknown key`; `settle_seconds` alone `missing =`; two `rescan_seconds` lines `duplicate key` at line 2; `settle_seconds = 3` `unknown key`; `max_file_mib=2049` `out of range 1..2048`; a 201-byte line `line too long` |
| Event queue | post 512 events, the 513th gives `BW_E_NOSPACE`; take returns them in order; take on an empty queue gives `BW_E_EMPTY`; one producer thread posting 100 000 events (it calls `plat_sleep_ms(0)` and retries on `BW_E_NOSPACE`) and one consumer thread taking them: all arrive in order, none is lost; `bw_heap_calls()` is the same before the producer starts posting and before the threads are joined |
| Platform | in `tmp\plat\`: create-new twice gives `BW_E_EXISTS`; `plat_move_atomic` onto an existing name gives `BW_E_EXISTS` and leaves both files; `plat_probe_exclusive` on a file held open by the test gives `BW_E_BUSY`; stat of a missing file gives `BW_E_NOTFOUND`; `plat_dir_list` lists exactly the files created |

### 11.2 Acceptance tests

| Id | Given / When / Then |
|----|---------------------|
| AT-01 | Given `a.txt` containing exactly `abc` (3 bytes, no newline), created with `[IO.File]::WriteAllBytes("a.txt", [Text.Encoding]::ASCII.GetBytes("abc"))`, modified time set with `(Get-Item a.txt).LastWriteTimeUtc = [datetime]::new(2001,9,9,1,46,40,[DateTimeKind]::Utc)`; when `bwa pack one.bwa a.txt`; then stdout is `ADD<TAB>a.txt<TAB>3<TAB>352441C2` and `PACKED<TAB>1<TAB>3`, exit 0, the file is 86 bytes, and `Format-Hex one.bwa` shows bytes 0 to 73 and 82 to 85 as in the worked example of section 6.1 and bytes 74 to 81 equal to the two CRC-32 values of the derived rows |
| AT-02 | Given `a.txt` (`abc`), `b.txt` (`123456789`), `c.txt` (empty), each with modified time 2001-09-09T01:46:40Z; when `bwa pack three.bwa a.txt b.txt c.txt` then `bwa list three.bwa`; then the archive is 165 bytes and list prints exactly `a.txt<TAB>3<TAB>352441C2<TAB>2001-09-09T01:46:40Z`, `b.txt<TAB>9<TAB>CBF43926<TAB>2001-09-09T01:46:40Z`, `c.txt<TAB>0<TAB>00000000<TAB>2001-09-09T01:46:40Z` |
| AT-03 | Given `three.bwa` exists; when `bwa pack three.bwa a.txt`; then exit 2, stderr `bwa: archive exists: three.bwa`, the SHA-256 of `three.bwa` is unchanged and no `three.bwa.tmp` exists. Also: given a stale `new.bwa.tmp`, `bwa pack new.bwa a.txt` succeeds and leaves no `.tmp` |
| AT-04 | Given `three.bwa` (165 bytes); when `scripts\byteflip.ps1` XORs each byte with `0xFF` in turn (165 runs) and runs `bwa verify` on the copy; then every run exits 2 and the first stdout line is: `FAIL<TAB>header` for offsets 0 to 15; `FAIL<TAB>entry<TAB>a.txt` for 16 to 18; `FAIL<TAB>entry<TAB>b.txt` for 19 to 27; `FAIL<TAB>toc` for 28 to 132; `FAIL<TAB>footer` for 133 to 164; no crash and no hang |
| AT-05 | Given `three.bwa`; when `bwa verify three.bwa`; then stdout `OK<TAB>3`, exit 0. Given one byte flipped at offset 16 and one at offset 20: stdout has `FAIL<TAB>entry<TAB>a.txt`, `FAIL<TAB>entry<TAB>b.txt`, `FAILED<TAB>2<TAB>3`, exit 2 |
| AT-06 | Given the 20 hostile names below; when each is passed to `bwa_name_check`; then every call returns `BW_E_UNSAFE`. The eight accepted names of section 11.1 return `BW_OK`. Hostile names: `..\x`, `C:\x`, `/etc/x`, `a.txt:hidden`, `..`, `.`, `a/b.txt`, `a\b.txt`, `CON`, `nul.txt`, `LPT9.log`, `x.` (trailing dot), `x` followed by a space, `a<b.txt`, `a?b`, `a"b`, `a`, a pipe character and `b`, `a`, byte `0x01` and `b`, `x.bwa-part`, and the bytes `C3 28` |
| AT-07 | Given an archive built with `bwa_writer_add_buffer` holding first `ok.txt` then `..\x`; when `bwa extract hostile.bwa out` (empty folder `out`); then stdout `UNSAFE<TAB>..\\x`, exit 2, `out` is still empty and the parent folder listing is unchanged. Given two entries `A.txt` and `a.TXT`: stdout `DUPLICATE<TAB>a.TXT`, exit 2. Given `three.bwa` and an empty folder `out2`: `bwa extract three.bwa out2` prints three `EXTRACTED` lines, exit 0, and `Get-FileHash` of each extracted file equals the original; running it again prints `EXISTS<TAB>a.txt` and exits 2 |
| AT-08 | Given the 165-byte `three.bwa` and a forge helper (in the test) that recomputes the CRC fields after a change: T1 cut to 47 bytes gives `FAIL<TAB>truncated`; T2 cut to 100 bytes gives `footer`; T3 `toc_offset` set to 4096 gives `footer`; T4 `toc_size` set to `0xFFFFFFFFFFFFFFFF` gives `footer`; T5 `entry_count` set to `0xFFFFFFFF` gives `footer`; T6 the `size` field of entry 0 (file bytes 43 to 50) set to `0xFFFFFFFFFFFFFFFF` gives `toc`, with `bw_heap_set_limit(4194304)` active and the status still `BW_E_FORMAT` (not `BW_E_NOMEM`); T7 `name_len` of entry 1 (file bytes 63 and 64) set to 0 gives `toc`; T8 `data_offset` of entry 1 (file bytes 70 to 77) set to 20 gives `toc`; T9 `version` set to 2 gives `header`; T10 ten extra bytes appended gives `footer`. All exit 2; none crashes |
| AT-09 | Given `plat_watch_open` on an empty folder; when the test creates `x.pdf` and calls `plat_watch_next(w, 1000, ...)`; then it returns `BW_OK` with name `x.pdf` within 1 000 ms (measured with `plat_mono_ms`). Given a running `bwarch.exe`, copying one file produces exactly one `seen` row (window rows exist from week 4; in week 3 check that `bww_evq_take` in a test harness returns exactly one `seen` event for the file) |
| AT-10 | Unit: the settle vectors of section 11.1. Integration: with default settings, `scripts\slow-copy.ps1` writes a 200 MiB file in 1 MiB steps with 100 ms pauses; then the journal has exactly one `moved` line for it, and its time is 1 to 4 seconds after the end time the script prints |
| AT-11 | `bww_validate` gives: `job-0001.pdf` (size 102400) 0; `report 1.pdf` 3 `NAME_CHARS`; `a..pdf` 3; `.pdf` 3; `x.exe` 6 `EXT`; `notes.txt` 6; `con.pdf` 5 `NAME_RESERVED`; `COM1.PNG` 5; `empty.pdf` with size 0 gives 1 `EMPTY`; `big.tif` with size 2147483649 gives 2 `TOO_LARGE` and with size 2147483648 gives 0; a 101-byte name (97 `n` plus `.pdf`) gives 4 `NAME_LENGTH`; `r<C3 A9>sum<C3 A9>.pdf` gives 3; kind `PLAT_LINK` gives 7 `LINK`; `Photo.TIFF` gives 0. Link row, manual: with `bwarch.exe` running, `New-Item -ItemType Junction -Path "$root\Inbox\jlink.pdf" -Target $HOME` leads within 5 s to a `rejected` journal line with reason `LINK` and, from week 4, a `rejected` window row; the junction is in `Rejected`, and nothing under `$HOME` changed; clean up with `(Get-Item "$root\Rejected\jlink.pdf").Delete()` |
| AT-12 | Given an empty `Processed\<today>`; when a file `job.pdf` (any content) is placed in the Inbox and processed three times in a row (wait for each move); then the folder holds `job.pdf`, `job (2).pdf`, `job (3).pdf` with the three distinct contents. Grep check: `Select-String -Path src\plat\win32\*.c -Pattern COPY_ALLOWED` has no match. If the PC has a second volume, a move across volumes returns `BW_E_CROSS_VOLUME` (the test prints `SKIP` otherwise) |
| AT-13 | Unit: the journal vectors of section 11.1. Kill test: run `scripts\burst.ps1 -Count 500` while `bwarch.exe` runs, and after 1 second run `Get-Process bwarch \| Stop-Process -Force`; then `scripts\check-journal.ps1` reports: the last byte of the file is LF, every line has exactly 5 TAB-separated fields, and every file under `Processed\*` and `Rejected` is named in the `info` field of a `moved` or `rejected` line |
| AT-14 | The arena, pool and counter vectors of section 11.1 pass in `ctest --preset dev` and `ctest --preset pool-malloc` (week 2); the event-queue test (1 000 post and take pairs, week 3) changes `bw_heap_calls()` by 0 |
| AT-15 | `Select-String -Path src\*\*.c,src\*\*\*.c,src\*\*.h,apps\*\*.c,apps\*\*.h,tests\*.c,tests\*.h -Pattern 'windows\.h'` matches only files under `src\plat\win32\`; `cmake --preset wsl`, `cmake --build --preset wsl` and `ctest --preset wsl` pass in Ubuntu (this compiles the stub and runs `test_base` and `test_alloc` under ASan and UBSan) |
| AT-16 | With 500 files copied into the Inbox by `scripts\burst.ps1 -Count 500` (1 KiB each, names `burst-0001.pdf` to `burst-0500.pdf`): the window keeps updating, shows `Moved 500` and lists the 50 newest events; after Esc the last journal line is `stop` with `max_ui_gap_ms` at most 100. Pause test: press `P`, copy `pause-1.pdf`, `pause-2.pdf`, `pause-3.pdf`, wait 5 s: the window shows `Waiting 3`, nothing moved, status `PAUSED`; press `P`: within 3 s `Moved` rises by 3 |
| AT-17 | `cmake --build --preset dev` prints no warning (`/W4 /WX`); `ctest --preset dev`, `ctest --preset asan` and `ctest --preset wsl` pass with a test count greater than 0 (record the counts); `cmake --build --preset analyze` prints no `C6` warning from project code; the `asan` build of `bwarch.exe` runs the demo of 11.3 with no `AddressSanitizer` text on stderr |
| AT-18 | With `bwarch.exe` processing a 500-file burst, press Esc: the process exits with code 0 within 1 second (measure with a stopwatch from the key press, or start `Measure-Command { $p.WaitForExit() }` immediately before pressing); the last journal line is `stop`; `Get-Process bwarch` finds nothing. Repeat with Ctrl+C in the console: same result |
| AT-19 | After the demo of 11.3 step 7 the file `Archive\<today>.bwa` exists and `bwa verify` prints `OK<TAB>43`; the entries are sorted (`job-0001 (2).pdf` first); the journal has a `packed` line with `entries=43`; pressing Pack today again creates `Archive\<today> (2).bwa`; with an empty `Processed\<today>` the window shows an `error` row with reason `NOTHING_TO_PACK` and no archive is created |
| AT-20 | The conf vectors of section 11.1; and `bwarch.exe "$HOME\bwdemo"` with a `bwarch.conf` containing `settle_seconds=0` exits 1 and prints `bwarch.conf line 1: out of range 1..60` on stderr; with `settle_seconds=5` a file copied with `Copy-Item` into the Inbox appears in `Processed\<today>` between 4.9 and 6.5 seconds after `Copy-Item` returns (poll `Test-Path` every 100 ms with a `Stopwatch` started when `Copy-Item` returns) |
| AT-21 | `dist\bwarch-1.0.0.zip` and `dist\bwarch-1.0.0.zip.sha256` exist; the zip holds `bwarch-1.0.0\bwa.exe`, `bwarch.exe`, `SDL3.dll`, `README.md` and `LICENSES\SDL3-copyright.txt`; `(Get-FileHash -Algorithm SHA256 dist\bwarch-1.0.0.zip).Hash` equals the hash in the `.sha256` file (format `<hash>  bwarch-1.0.0.zip`) |

**Helper scripts** (test tooling; you write them from these specs, each under 30 lines):

- `scripts\make-demo-files.ps1 -Out <folder>`: creates each file with `[IO.File]::Create(path)`, `SetLength(n)`, `Close()`. Files: `job-0001.pdf` to `job-0040.pdf` of `100KB` (102 400 bytes); `large-a.tif` of `200MB`; `large-b.tif` of `100MB`; bad files of 1 KB each: `report 1.pdf`, `a..pdf`, `x.exe`, `notes.txt`, a name made of `r`, `[char]0xE9`, `sum`, `[char]0xE9`, `.pdf`, and a name of 97 `n` characters plus `.pdf`; and `empty.pdf` of 0 bytes. Total 49 files. The Windows shell cannot create `con.pdf`, so reserved names are covered by the unit vectors.
- `scripts\slow-copy.ps1 -Source <file> -Destination <file>`: opens the source with `[IO.File]::OpenRead`, creates the destination with `[IO.File]::Create`, then loops: read 1 MiB into `New-Object byte[] (1MB)`, write it, `Flush()`, `Start-Sleep -Milliseconds 100`; closes both; prints the UTC end time as `yyyy-MM-ddTHH:mm:ssZ`.
- `scripts\burst.ps1 -Count <n> -Root <root>`: writes `n` files named `burst-0001.pdf`, `burst-0002.pdf` up to `burst-<n>.pdf` (four digits), 1 KiB each, directly into `<root>\Inbox`.
- `scripts\byteflip.ps1 -Archive <file>`: reads the bytes; for each index writes a copy with that byte XOR `0xFF`, runs `bwa.exe verify <copy>`, prints the offset, the exit code and the first output line, and prints `MISSED <offset>` when the exit code is not 2.
- `scripts\check-journal.ps1 -Root <root>`: the three checks of AT-13 (last byte is 10; `($_ -split "`t").Count -eq 5` for every line; every file from `Get-ChildItem -Recurse -File` on `Processed` and `Rejected` is named in an `info` field of the journal).

### 11.3 Demo script (rehearse until it runs without edits)

Do not run it within a few minutes of midnight (folder dates are local dates). Programs: `$bwa = "build\dev\bin\Debug\bwa.exe"` and `$bwarch = "build\dev\bin\Debug\bwarch.exe"`. Use two PowerShell tabs: tab A runs the program, tab B runs commands.

1. Tab B: `$root = "$HOME\bwdemo"; New-Item -ItemType Directory -Force $root | Out-Null; .\scripts\make-demo-files.ps1 -Out "$HOME\bwdemo-src"`. Expect `(Get-ChildItem "$HOME\bwdemo-src").Count` to print 49.
2. Tab A: `& $bwarch "$HOME\bwdemo"`. Expect a window `Hot Folder Archiver`, status `RUNNING`, counters `Waiting 0   Moved 0   Rejected 0   Errors 0`, and the folders `Inbox`, `Processed`, `Rejected`, `Archive` in the root. The prompt in tab A does not return until the window closes.
3. Tab B: `Copy-Item "$HOME\bwdemo-src\*" "$root\Inbox"`. Expect within 20 seconds: `Waiting 0   Moved 42   Rejected 7   Errors 0`.
4. Tab B: `Copy-Item "$HOME\bwdemo-src\job-0001.pdf" "$root\Inbox"`. Expect within 6 seconds `Moved 43`, and `Get-ChildItem "$root\Processed\*\job-0001*"` lists `job-0001.pdf` and `job-0001 (2).pdf`.
5. Tab B: `(Get-ChildItem "$root\Rejected").Count` prints 7. `Select-String -Path "$root\journal.log" -Pattern "`trejected`t"` prints 7 lines with the reasons `NAME_CHARS` (3 times), `EXT` (2), `EMPTY` (1) and `NAME_LENGTH` (1).
6. Window: the list shows the newest events first; `rejected` rows are orange with their reason.
7. Window: press `A` (or click **Pack today**). Expect a `packed` row naming `<today>.bwa`; `Get-ChildItem "$root\Archive"` shows the file.
8. Tab B: `$a = (Get-ChildItem "$root\Archive\*.bwa").FullName; & $bwa list $a` prints 43 lines; `& $bwa verify $a` prints `OK<TAB>43`.
9. Tab B: `Copy-Item $a "$HOME\bwdemo-bad.bwa"; $b = [IO.File]::ReadAllBytes("$HOME\bwdemo-bad.bwa"); $b[20] = $b[20] -bxor 0xFF; [IO.File]::WriteAllBytes("$HOME\bwdemo-bad.bwa", $b); & $bwa verify "$HOME\bwdemo-bad.bwa"; $LASTEXITCODE`. Expect `FAIL<TAB>entry<TAB>job-0001 (2).pdf`, `FAILED<TAB>1<TAB>43` and `2`.
10. Tab B: `New-Item -ItemType Directory -Force "$HOME\bwdemo-out" | Out-Null; & $bwa extract $a "$HOME\bwdemo-out" | Select-Object -Last 1; (Get-ChildItem "$HOME\bwdemo-out").Count`. Expect the last `EXTRACTED` line and 43.
11. Window: press `Esc`. Expect the window to close within 1 second and tab A to return. `Get-Content "$root\journal.log" -Tail 1` shows a `stop` line.
12. Repeat steps 2 to 11 with the AddressSanitizer builds. First run `cmake --preset asan` and `cmake --build --preset asan`, then clean the earlier results with `Remove-Item -Recurse -Force "$HOME\bwdemo","$HOME\bwdemo-out","$HOME\bwdemo-bad.bwa"`, then set `$bwa = "build\asan\bin\Debug\bwa.exe"` and `$bwarch = "build\asan\bin\Debug\bwarch.exe"` and repeat step 1 (the `bwdemo-src` folder is reused: skip its creation if `(Get-ChildItem "$HOME\bwdemo-src").Count` already prints 49). Run `ctest --preset asan` and the demo in Developer PowerShell for VS 2022. No `AddressSanitizer` text appears in tab A or tab B.

### 11.4 How each non-functional target is measured

| Target | Steps | Pass threshold |
|--------|-------|----------------|
| NF-1, NF-2 | Release build (`cmake --preset release`, `cmake --build --preset release`). Create the data: `New-Item -ItemType Directory -Force "$HOME\bwbig" \| Out-Null; 1..20 \| ForEach-Object { $f = [IO.File]::Create("$HOME\bwbig\f$_.bin"); $f.SetLength(50MB); $f.Close() }`. Then `$env:BWA_STATS = "1"; $t = Measure-Command { & "build\release\bin\Release\bwa.exe" pack "$HOME\big.bwa" (Get-ChildItem "$HOME\bwbig").FullName }; $t.TotalSeconds`, and the same with `verify "$HOME\big.bwa"` | pack under 15 s and `peak_working_set_bytes` under 16 777 216; verify under 10 s. Run three times (delete `big.bwa` between pack runs) and record the median |
| NF-3 | Start the release `bwarch.exe` with an empty Inbox, wait 10 s, then in tab B: `$p = Get-Process bwarch; $c0 = $p.TotalProcessorTime.TotalSeconds; Start-Sleep 60; $p.Refresh(); $c1 = $p.TotalProcessorTime.TotalSeconds; (($c1 - $c0) / 60) * 100; $p.WorkingSet64 / 1MB` | first number under 1; second under 150 |
| NF-4 | `Select-String -Path src\*\*.c,src\*\*\*.c,apps\*\*.c -Pattern '\b(malloc\|calloc\|realloc\|free)\s*\('` and `cmake --build --preset analyze` | every match is in `src\base\bw_alloc.c`; no `C6` warning from project code |
| NF-5 | Test in `test_evq.c`: `bw_heap_calls()` before and after 1 000 post and take pairs, and after 1 000 `bww_validate` and `bww_journal_format` calls | difference is 0 |

## 12. Grading rubric

Score each criterion at level 1, 3 or 5 using the descriptors. Level 2 means all of level 1 and at least half of the items of level 3; level 4 means all of level 3 and at least half of the items of level 5; level 0 means not even level 1. Score = weight x level / 5. The weights sum to 100. "Must ATs" are AT-01 to AT-20.

| Criterion | Weight | Level 1 | Level 3 | Level 5 |
|-----------|--------|---------|---------|---------|
| Correctness | 20 | AT-01, AT-02, AT-05, AT-09 and AT-11 pass | all Must ATs pass | level 3, and a test in which a fake watcher returns `BW_E_LOST` shows the rescan finds all 500 burst files, and the slow-copy test is repeated three times with identical results |
| C quality and memory | 15 | the demo runs; one or more allocations are unchecked or leak (`bw_heap_live_bytes()` is not 0 at exit) | NF-4 passes, `bw_heap_live_bytes()` is 0 at the end of every test, one `cleanup:` exit in every function that owns two or more resources | level 3, and each public function documents ownership in its header comment, and no sanitizer suppression exists anywhere |
| Format and robustness | 15 | AT-01 to AT-03 pass | AT-04 to AT-08 pass | level 3, and a loop that flips every single bit of the 165-byte archive (not only whole bytes) always fails verify, and the limits of section 6.1 are in `docs\FORMAT.md` |
| Portability design | 5 | `windows.h` appears outside `src\plat\win32` | AT-15 passes | level 3, and every `plat_*` function of section 7.12 exists in the stub with `BW_E_UNSUPPORTED` and a test asserts this |
| Security | 10 | AT-06 and AT-07 pass | AT-06 to AT-08, AT-11 (link row) and AT-13 pass | level 3, and every threat T1 to T12 has a test or review note named in `docs\verification.md` |
| Tests and tooling | 15 | `ctest --preset dev` passes | AT-17 passes and the `pool-malloc` preset is green; test counts recorded | level 3, and every bug found has a regression test named after it, and one script runs all gates |
| UI and concurrency | 10 | the window shows counters and events | AT-16 and AT-18 pass | level 3, and the queue-full path (worker waits and retries) is tested with a queue of capacity 4 |
| Docs | 10 | README with build and run commands | README (CLI help, settings, limits, threat notes), `docs\FORMAT.md` with the worked example, diagrams, `docs\verification.md` | level 3, and an ADR for every Decisions row you changed, and an as-built section listing every deviation from this TDD |

## 13. Stretch goals

Ranked from easier to harder. None is needed for the rubric.

1. Pack with deflate using zlib from vcpkg; record speed and size on the 1 000 MiB data set of NF-1.
2. Add a SHA-256 manifest entry produced with Windows CNG (`BCryptHash`), checked by `bwa verify --strong`.
3. Build `bw_archive` as a DLL exporting `bwa_reader_open`, `bwa_verify_entry` and `bwa_reader_close`, and call it from Python with `ctypes` (declare `argtypes` and `restype`, pass UTF-8 `bytes`).
4. Call the same DLL from C# with P/Invoke (`LibraryImport`, UTF-8 marshalling, a `SafeHandle` for the reader).
5. Implement the POSIX `plat_watch_*` with `inotify` and run `test_plat` in WSL; compare event behaviour with Windows.
6. Add a libFuzzer target for `bwa_reader_open` (MSVC `/fsanitize=fuzzer` or clang), seeded with `three.bwa`; run it for 10 minutes; keep every crashing input as a regression test.
7. Replace the mutex queue by a single-producer single-consumer ring with C11 atomics and test it with ThreadSanitizer under clang in WSL.
8. Memory-map archives for reading and defend against the file shrinking while mapped.
9. Add clang-tidy (`bugprone-*`, `clang-analyzer-*`) as a preset and fix every finding.

## 14. Hints and pitfalls

**Traps**

- `ReadDirectoryChangesW` reports a created file when the copy starts, not when it ends; a burst can overflow its buffer (the call completes with 0 bytes): that is the `BW_E_LOST` case, so rescan.
- Several copy tools hold the destination open exclusively and update its size in jumps; that is why the settle rule also needs the exclusive probe.
- Writing a struct with `fwrite` bakes in padding and byte order: encode every field with `bw_le_put*`.
- `MoveFileExW` without `MOVEFILE_COPY_ALLOWED` fails across volumes instead of copying; do not add that flag.
- `strncpy` does not always NUL-terminate: use `snprintf`, or explicit lengths with `memcpy`.
- An arena that is reset while pointers into it are alive is a use-after-free that ASan does not see: the `0xDD` fill of Debug builds makes it visible to tests.
- The SDL debug font draws ASCII only, which is why names are escaped before they reach the window.
- Do not free a queue block on the UI thread yourself: `bww_evq_take` copies and releases under the mutex.
- Windows file names are UTF-16 internally; the UTF-8 to UTF-16 conversion lives only in `src\plat\win32`.
- `ctest --preset asan` must run in Developer PowerShell for VS 2022, because the ASan runtime DLL is on its PATH.

**Where to look in Code101**

| Need | Lesson |
|------|--------|
| Error-handling pattern (`goto cleanup`, status codes) | [C 201 lesson 03](../../../tutorials/c/201-hero-to-super-hero/phase-1-data-and-errors/03-error-handling-patterns.md) |
| Opaque types and modules | [C 201 lesson 04](../../../tutorials/c/201-hero-to-super-hero/phase-2-safety-and-tools/04-modules-and-opaque-types.md) |
| Undefined behavior, overflow | [C 201 lesson 05](../../../tutorials/c/201-hero-to-super-hero/phase-2-safety-and-tools/05-undefined-behavior.md) |
| ASan, UBSan, MSVC AddressSanitizer | [C 201 lesson 06](../../../tutorials/c/201-hero-to-super-hero/phase-2-safety-and-tools/06-sanitizers-and-valgrind.md) |
| The `minitest.h` harness and CTest | [C 201 lesson 07](../../../tutorials/c/201-hero-to-super-hero/phase-2-safety-and-tools/07-unit-testing-with-a-tiny-harness.md) |
| Static analysis and warnings | [C 201 lesson 08](../../../tutorials/c/201-hero-to-super-hero/phase-2-safety-and-tools/08-static-analysis-and-warnings.md) |
| Binary file formats and byte order | [C 201 lesson 09](../../../tutorials/c/201-hero-to-super-hero/phase-3-desktop/09-file-formats.md) |
| SDL3 window, event loop, vcpkg and presets | [C 201 lesson 10](../../../tutorials/c/201-hero-to-super-hero/phase-3-desktop/10-window-and-event-loop-sdl3.md) |
| A finished SDL3 program in C | [C 201 lesson 11](../../../tutorials/c/201-hero-to-super-hero/phase-3-desktop/11-project-dot-pad.md) and the capstone [desktop-c](../../desktop-c/README.md); its chapter [05](../../desktop-c/tutorials/phase-5-ship/05-hardening-and-packaging.md) has the `asan` and hardening presets |
| Files in C | [C 101 lesson 11](../../../tutorials/c/101-zero-to-hero/phase-3-real-programs/11-files.md) |
| Contrasts: files and errors in Go, ownership in Rust | [Go 101 lesson 08](../../../tutorials/go/101-zero-to-hero/phase-2-building-blocks/08-files.md), [Go 101 lesson 09](../../../tutorials/go/101-zero-to-hero/phase-3-real-programs/09-errors.md), [Rust 101 lesson 10](../../../tutorials/rust/101-zero-to-hero/phase-3-real-programs/10-ownership-and-borrowing.md) |

**Official references**

- SEI CERT C Coding Standard (rules INT30-C and ARR30-C): https://wiki.sei.cmu.edu/confluence/display/c
- `ReadDirectoryChangesW`: https://learn.microsoft.com/en-us/windows/win32/api/winbase/nf-winbase-readdirectorychangesw
- `MoveFileExW`: https://learn.microsoft.com/en-us/windows/win32/api/winbase/nf-winbase-movefileexw
- `CreateFileW`: https://learn.microsoft.com/en-us/windows/win32/api/fileapi/nf-fileapi-createfilew
- Naming files (reserved names and characters): https://learn.microsoft.com/en-us/windows/win32/fileio/naming-a-file
- MSVC AddressSanitizer: https://learn.microsoft.com/en-us/cpp/sanitizers/asan
- MSVC `/analyze`: https://learn.microsoft.com/en-us/cpp/build/reference/analyze-code-analysis
- SDL3 wiki: https://wiki.libsdl.org/SDL3/FrontPage (pages `SDL_WaitEventTimeout` and `SDL_RenderDebugText`)
- CMake presets: https://cmake.org/cmake/help/latest/manual/cmake-presets.7.html
- vcpkg manifest file and `overrides`: https://learn.microsoft.com/en-us/vcpkg/reference/vcpkg-json

## 15. Deliverables checklist

- [ ] Repository with the folder layout of sections 5 and 9.3, `CMakePresets.json` (`dev`, `asan`, `analyze`, `pool-malloc`, `release`, `wsl`), `vcpkg.json` with baseline and the SDL3 override, `bwarch.conf.example`.
- [ ] `README.md`: what it does, build, run, CLI help, `bwarch.conf` keys, limits, threat notes (T11 and T12 stated), the Visual C++ Redistributable requirement.
- [ ] `docs\FORMAT.md`: the byte-level format of section 6.1 with the worked example and its two derived CRC values.
- [ ] `docs\adr.md`: one paragraph for every Decisions row you changed (an empty list is fine when you changed none).
- [ ] `docs\verification.md`: the result of every check in sections 11.1 to 11.4 with command, date and test counts, and the answers to the review checklist below.
- [ ] Diagrams: copies of the seven draw.io files of this TDD in the repository folder `diagrams\`, corrected to match what you built.
- [ ] Tests: `test_base`, `test_alloc`, `test_archive`, `test_watcher`, `test_evq`, `test_plat`; the scripts of section 11.2.
- [ ] Review checklist (answer yes or no): 1 every `malloc` is behind `bw_malloc`; 2 every function with several resources has one `cleanup:`; 3 no `strcpy`, `sprintf` or `gets`; 4 no `windows.h` outside `src\plat\win32`; 5 a failed journal write never leads to a move.
- [ ] Release: run `cmake --preset release`, `cmake --build --preset release`, `cmake --install build\release --config Release --prefix dist\bwarch-1.0.0`; copy `vcpkg_installed\x64-windows\share\sdl3\copyright` to `dist\bwarch-1.0.0\LICENSES\SDL3-copyright.txt` and `README.md` to `dist\bwarch-1.0.0\`; then `Compress-Archive -Path dist\bwarch-1.0.0 -DestinationPath dist\bwarch-1.0.0.zip`; then write `(Get-FileHash -Algorithm SHA256 dist\bwarch-1.0.0.zip).Hash`, two spaces and `bwarch-1.0.0.zip` into `dist\bwarch-1.0.0.zip.sha256` with `Set-Content -Encoding ascii`.
- [ ] As-built notes: this TDD with what changed and why.
- [ ] A 5-minute demo: the script of section 11.3, live or recorded.
