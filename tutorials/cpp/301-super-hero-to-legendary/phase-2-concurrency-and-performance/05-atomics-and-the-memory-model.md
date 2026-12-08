---
track: cpp
level: 301
phase: 2
phase_name: concurrency-and-performance
lesson: "05"
title: "Atomics, the memory model and ThreadSanitizer"
time: 100 min (two sittings, break after Run it)
prerequisites: [cpp-301-04]
versions: { cmake: "3.28 or newer", cxx: "C++20", compilers: "Visual Studio 2022 or newer, GCC 11+, Clang 14+; ThreadSanitizer needs GCC or Clang on Linux or macOS" }
verified: 2026-12-06 on Windows 11, MSVC 19.52, CMake 4.3.1 (run by the maintainer)
source: source/cpp/301-super-hero-to-legendary/phase-2-concurrency-and-performance/05-atomics-and-the-memory-model/
assets: []
---

# 05. Atomics, the memory model and ThreadSanitizer


## What you will be able to do
By the end of this lesson you will be able to:
- define a data race and explain why a mutex, a join or a release/acquire pair ends it;
- choose a memory order (`relaxed`, `acquire`, `release`, `seq_cst`) for a counter, a flag, a lock and a compare-and-swap loop, and say why;
- explain false sharing and design the measurement that shows it;
- run ThreadSanitizer on Linux or macOS and read its first line, and say honestly that MSVC has none.

## Recap
1. From lesson 04: why must a condition variable wait have a predicate?
   <details><summary>Answer</summary>Wake-ups can be spurious and notifications can be lost, so the real condition, kept in shared data, is tested every time.</details>
2. From lesson 04: what makes the `jthread` join a safe point to read `processed`?
   <details><summary>Answer</summary>The completion of a thread *synchronizes with* the return of <code>join()</code>: everything the thread wrote is visible afterwards. This lesson names that relation.</details>
3. From lesson 01: what does the compiler do with undefined behaviour during constant evaluation?
   <details><summary>Answer</summary>It rejects the program. At run time there is no such check: a data race is undefined behaviour and nothing stops it.</details>

## Why it matters
Two cooks write on a shared whiteboard. Without a rule, one reads "ready" before the other has finished writing the recipe under it. The rule that makes the board safe has two parts: *who may write at the same time* (nobody, or only through an atomic), and *which writes a reader is guaranteed to see once it has seen a signal*. The C++ memory model is that rule for threads. It exists because compilers and processors reorder and delay memory operations to be fast; code that "works on my x86 machine" can fail on a phone, on Apple silicon or after a compiler update. In a large code base almost all of this should hide behind `std::mutex`, queues and the thread pool. You still need to understand it, to review code that does not hide it, and to use atomics for counters and flags.

## What you will build
A program `atomics` with five experiments (publication with release/acquire, a relaxed counter, a spin lock, a compare-and-swap maximum, and two counters in one cache line against two on separate lines) and an optional program `racy` with a deliberate data race for ThreadSanitizer. `atomics` prints six lines; with the argument `--time` it adds two lines with elapsed milliseconds, which are not shown here because they depend on your machine.

## Before you start
- **Folder:** `$HOME/code101/cpp301/lesson05` (Step 1 creates it).
- **Lessons first (recommended):** lesson 04.
- **Time:** 100 minutes, in two sittings. Break after "Run it".
- **Tools.** The compiler and CMake are the ones of [lesson 01](../phase-1-advanced-language/01-compile-time-programming.md#before-you-start) (installed in [C++ 101 lesson 01, Step 2](../../101-zero-to-hero/phase-1-foundations/01-hello-cpp.md#step-2-install-a-compiler-and-cmake)). **New in this lesson: ThreadSanitizer** (needs GCC or Clang on Linux or macOS; on Windows: Ubuntu in WSL 2).

| Tool | Version | Why you need it | Install | Check | Expected result |
|---|---|---|---|---|---|
| C++20 compiler | Course machine: MSVC 19.52. Minimum: Visual Studio 2022, GCC 11, Clang 14 | Builds `atomics` (the plain build, every system) | See lesson 01 | Windows: **Developer PowerShell for VS**, then `cl`; Linux: `g++ --version`; macOS: `clang++ --version` | Windows: `Microsoft (R) C/C++ Optimizing Compiler Version 19.xx` (typical); Linux: GCC major version 11 or higher |
| CMake | Course machine: 4.3.1. Minimum: 3.28 | Reads `CMakeLists.txt` | See lesson 01 | `cmake --version` | `cmake version 3.28.x` or higher |
| ThreadSanitizer (TSan) | Built into the compiler, no separate version: GCC 11 or newer (runtime library `libtsan`), Clang 14 or newer. **Not available for MSVC** | Finds data races at run time in the `racy` program | Linux (Debian/Ubuntu): `sudo apt install build-essential` (includes `libtsan`); Fedora: `sudo dnf install gcc-c++ libtsan`; macOS: `xcode-select --install`; **Windows: Ubuntu in WSL 2, see "Windows with WSL" in the section "ThreadSanitizer on Linux, macOS or WSL"** | The check program below | No compiler message, then `0` |
| WSL 2 with Ubuntu (Windows only) | WSL 2, Ubuntu LTS | Gives Windows a GCC for TSan | In an **administrator** PowerShell: `wsl --install -d Ubuntu`, restart if asked, create the Linux user name and password when Ubuntu starts | `wsl --list --verbose` | A row `Ubuntu` with `VERSION` `2` |
| `perf c2c` (Linux, optional) | the version of your kernel's `perf` | Shows cache-line contention in "Measurements to take" | See the `perf` row of the profiler table in [lesson 04](04-threads-and-synchronisation.md#measurements-to-take) | `perf --version` | `perf version ...` |

  TSan check (Linux, macOS, or inside the Ubuntu of WSL; it compiles one empty program in your home folder):

  **File: terminal (not a saved file), Linux or macOS or Ubuntu in WSL**
  ```bash
  cd ~
  printf 'int main() { return 0; }\n' > tsan_check.cpp
  c++ -fsanitize=thread tsan_check.cpp -o tsan_check
  ./tsan_check
  echo $?
  rm tsan_check tsan_check.cpp
  ```
  What you see: no compiler message, then `0`. If the compiler or linker complains about a missing `libtsan`, install the compiler packages of your distribution as in the table. If the program prints `FATAL: ThreadSanitizer: unexpected memory mapping` (typical, on some new Linux kernels with older compilers), run `sudo sysctl vm.mmap_rnd_bits=28` (it lasts until you restart) and run the check again. Official page: https://clang.llvm.org/docs/ThreadSanitizer.html. Everything marked "not run on this OS" below was not run by the author.
- **Source pack (optional):** every file is shown in full in this lesson. The finished code, the exercise starter and the solution are in the course repository https://github.com/Uee03/Code101 under `source/cpp/301-super-hero-to-legendary/phase-2-concurrency-and-performance/05-atomics-and-the-memory-model/` (on that page choose **Code, Download ZIP**, or run `git clone https://github.com/Uee03/Code101.git`).

## Steps

### Step 1. Create the folder
**File: terminal (not a saved file), Windows PowerShell**
```powershell
New-Item -ItemType Directory -Force -Path "$HOME/code101/cpp301/lesson05" | Out-Null
Set-Location "$HOME/code101/cpp301/lesson05"
```

**File: terminal (not a saved file), macOS/Linux**
```bash
mkdir -p "$HOME/code101/cpp301/lesson05"
cd "$HOME/code101/cpp301/lesson05"
```
Open only this folder in VS Code (**File > Open Folder...**). What you see: no output; `Get-Location` (PowerShell) or `pwd` prints a path ending in `cpp301/lesson05`.

### Step 2. Write the build recipe
Create a file `CMakeLists.txt` in this folder, paste the content below and save it.
**File: `CMakeLists.txt`**
```cmake
cmake_minimum_required(VERSION 3.28)
project(atomics LANGUAGES CXX)

# Put the finished program in build/out on every system.
set(CMAKE_RUNTIME_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/$<1:out>")
set(CMAKE_CXX_EXTENSIONS OFF)

option(SANITIZE_THREAD "Build with ThreadSanitizer (GCC or Clang on Linux or macOS)" OFF)
option(BUILD_RACY_DEMO "Also build racy, a program with a deliberate data race" OFF)

find_package(Threads REQUIRED)

# Options shared by every program of this lesson.
add_library(lesson_flags INTERFACE)
target_compile_features(lesson_flags INTERFACE cxx_std_20)
if(MSVC)
  target_compile_options(lesson_flags INTERFACE /W4 /permissive-)
else()
  target_compile_options(lesson_flags INTERFACE -Wall -Wextra -Wpedantic)
endif()

if(SANITIZE_THREAD)
  if(MSVC)
    message(FATAL_ERROR "MSVC has no ThreadSanitizer. Use GCC or Clang on Linux or macOS, for example in WSL.")
  endif()
  target_compile_options(lesson_flags INTERFACE -fsanitize=thread -g -O1)
  target_link_options(lesson_flags INTERFACE -fsanitize=thread)
endif()

add_executable(atomics main.cpp)
target_link_libraries(atomics PRIVATE lesson_flags Threads::Threads)

if(BUILD_RACY_DEMO)
  add_executable(racy racy.cpp)
  target_link_libraries(racy PRIVATE lesson_flags Threads::Threads)
endif()
```
`option(NAME "help" default)` creates a switch (`-DNAME=ON`). An `INTERFACE` library has no code; it carries options to every target that links it. `-fsanitize=thread` must be given to the compiler *and* the linker; `-O1` and `-g` are what the sanitizer documentation recommends (speed and readable file and line numbers).

### Step 3. Write the program
Create a file `main.cpp` in the same folder and type the content below.

**Predict before you run:** in `message_passing`, the consumer waits for `ready`, then reads `payload`. If the store used `std::memory_order_relaxed` and the load too, which values of `seen` would the C++ standard allow, and would an x86 PC probably show the wrong one?

**File: `main.cpp`**
```cpp
#include <atomic>
#include <chrono>
#include <cstddef>
#include <iostream>
#include <mutex>
#include <string_view>
#include <thread>
#include <vector>

// Runs fn(id) on `count` threads; the vector of jthreads joins them when the function ends.
template <class Fn>
void run_in_threads(int count, Fn fn) {
    std::vector<std::jthread> threads;
    threads.reserve(static_cast<std::size_t>(count));
    for (int id = 0; id < count; ++id) {
        threads.emplace_back(fn, id);
    }
}

// 1. Publication: release on the store, acquire on the load.
struct Message {
    int payload = 0;
    std::atomic<bool> ready{false};
};

void message_passing() {
    Message message;
    int seen = 0;
    {
        std::jthread consumer([&] {
            while (!message.ready.load(std::memory_order_acquire)) {
                std::this_thread::yield();
            }
            seen = message.payload;
        });
        std::jthread producer([&] {
            message.payload = 42;
            message.ready.store(true, std::memory_order_release);
        });
    }
    std::cout << "message payload: " << seen << '\n';
}

// 2. A statistics counter: only the counter itself matters, so relaxed is enough.
void relaxed_counter() {
    std::atomic<long> counter{0};
    run_in_threads(4, [&counter](int) {
        for (int i = 0; i < 100000; ++i) {
            counter.fetch_add(1, std::memory_order_relaxed);
        }
    });
    std::cout << "relaxed counter: " << counter.load() << '\n';
}

// 3. A spin lock: acquire when taking it, release when giving it back.
class SpinLock {
public:
    void lock() noexcept {
        while (flag_.test_and_set(std::memory_order_acquire)) {
            std::this_thread::yield();
        }
    }
    void unlock() noexcept { flag_.clear(std::memory_order_release); }

private:
    std::atomic_flag flag_;
};

void spin_lock_demo() {
    SpinLock lock;
    long counter = 0;
    run_in_threads(4, [&lock, &counter](int) {
        for (int i = 0; i < 50000; ++i) {
            const std::lock_guard guard{lock};
            ++counter;
        }
    });
    std::cout << "spin lock counter: " << counter << '\n';
}

// 4. Compare-and-swap loop: raise `target` to `candidate` if candidate is larger.
void update_max(std::atomic<int>& target, int candidate) {
    int current = target.load(std::memory_order_relaxed);
    while (current < candidate && !target.compare_exchange_weak(current, candidate, std::memory_order_relaxed)) {
        // On failure compare_exchange_weak stored the fresh value in `current`; the loop tests again.
    }
}

void max_demo() {
    std::atomic<int> largest{0};
    run_in_threads(4, [&largest](int id) {
        for (int k = 0; k < 1000; ++k) {
            update_max(largest, id * 1000 + k);
        }
    });
    std::cout << "largest value seen: " << largest.load() << '\n';
}

// 5. False sharing: two counters in one cache line against two counters on separate lines.
#ifdef _MSC_VER
#pragma warning(push)
#pragma warning(disable : 4324)
#endif
struct Packed {
    std::atomic<long> a{0};
    std::atomic<long> b{0};
};

struct Padded {
    alignas(64) std::atomic<long> a{0};
    alignas(64) std::atomic<long> b{0};
};
#ifdef _MSC_VER
#pragma warning(pop)
#endif

static_assert(sizeof(Padded) == 128);
static_assert(std::atomic<int>::is_always_lock_free);

template <class Counters>
void hammer(Counters& counters) {
    std::jthread first([&counters] {
        for (int i = 0; i < 2'000'000; ++i) {
            counters.a.fetch_add(1, std::memory_order_relaxed);
        }
    });
    std::jthread second([&counters] {
        for (int i = 0; i < 2'000'000; ++i) {
            counters.b.fetch_add(1, std::memory_order_relaxed);
        }
    });
}

template <class Counters>
void layout_demo(const char* name, bool timed) {
    Counters counters;
    const auto start = std::chrono::steady_clock::now();
    hammer(counters);
    const auto elapsed = std::chrono::duration_cast<std::chrono::milliseconds>(std::chrono::steady_clock::now() - start);
    std::cout << name << ": a=" << counters.a.load() << " b=" << counters.b.load() << '\n';
    if (timed) {
        std::cout << name << " took " << elapsed.count() << " ms\n";
    }
}

int main(int argc, char** argv) {
    const bool timed = argc > 1 && std::string_view{argv[1]} == "--time";
    message_passing();
    relaxed_counter();
    spin_lock_demo();
    max_demo();
    layout_demo<Packed>("packed", timed);
    layout_demo<Padded>("padded", timed);
    return 0;
}
```

### Step 4. Write the program with the deliberate race
This second program exists only to give ThreadSanitizer something to find. Create a file `racy.cpp` in the same folder and type the content below. It is built only with `-DBUILD_RACY_DEMO=ON`. Two threads increment one plain `long`: `++counter` is a read, an add and a write, so the updates can overwrite each other, and the standard calls the program undefined.

**File: `racy.cpp`**
```cpp
// A deliberate data race for ThreadSanitizer. Built only with -DBUILD_RACY_DEMO=ON. Never copy this pattern.
#include <iostream>
#include <thread>

int main() {
    long counter = 0;
    {
        std::jthread first([&counter] {
            for (int i = 0; i < 100000; ++i) {
                ++counter;
            }
        });
        std::jthread second([&counter] {
            for (int i = 0; i < 100000; ++i) {
                ++counter;
            }
        });
    }
    std::cout << "counter: " << counter << '\n';
    return 0;
}
```

## Run it
Run these commands in the lesson folder (Step 1). This is the plain build; the sanitizer build follows below.

**File: terminal (not a saved file), Windows PowerShell, in `$HOME/code101/cpp301/lesson05`**
```powershell
cmake -S . -B build
cmake --build build
.\build\out\atomics.exe
```
**macOS/Linux** (not run on this OS):
```bash
cmake -S . -B build
cmake --build build
./build/out/atomics
```
What you see: configure ends with `-- Build files have been written to: ...`; the build prints a line such as `atomics.vcxproj -> ...\build\out\atomics.exe` (typical). Expected output of the program (typical):
```text
message payload: 42
relaxed counter: 400000
spin lock counter: 200000
largest value seen: 3999
packed: a=2000000 b=2000000
padded: a=2000000 b=2000000
```
`400000` is 4 threads times 100000; `200000` is 4 times 50000; `3999` is the largest of `id * 1000 + k` for ids 0 to 3 and `k` up to 999. To see the two extra lines, run `.\build\out\atomics.exe --time` (Windows) or `./build/out/atomics --time`. Their numbers will differ from machine to machine: run it several times and read the median, not one run.

**Do not run `racy` as a test of correctness.** Its output `counter: ...` may or may not be 200000; the program has undefined behaviour. On Linux or macOS the next section builds it with the sanitizer. Break here if you like.

### ThreadSanitizer on Linux, macOS or WSL (not run on this OS)
ThreadSanitizer (TSan) is a compiler feature of GCC and Clang that watches every memory access at run time and reports two threads touching the same location without a happens-before relation, at least one of them writing. Clang's documentation lists support for Linux (x86-64 and AArch64 among others) and macOS; it does not list Windows. Do the TSan check of "Before you start" first.

**Windows with WSL.** Install Ubuntu once (the `wsl --install -d Ubuntu` row of the table; administrator PowerShell, restart if asked). Then:
1. Open a normal PowerShell in the lesson folder: `Set-Location "$HOME/code101/cpp301/lesson05"`.
2. Type `wsl` and press Enter. The prompt changes to `<user>@<computer>:/mnt/c/Users/<you>/code101/cpp301/lesson05$` (the Windows folder seen from Linux; the drive letter may differ). Check with `pwd`.
3. Install the build tools inside Ubuntu: `sudo apt update && sudo apt install -y build-essential cmake`. Then run `cmake --version`: if it prints a version below 3.28, install a newer one from https://cmake.org/download/ or with `pip install cmake` (Ubuntu 24.04 ships 3.28).
4. Run the commands below at that Ubuntu prompt. Type `exit` to return to PowerShell.

**File: terminal (not a saved file), Linux or macOS or Ubuntu in WSL, in the lesson folder (`$HOME/code101/cpp301/lesson05`; in WSL the `/mnt/c/...` folder of step 2)**
```bash
cmake -S . -B build-tsan -DSANITIZE_THREAD=ON -DBUILD_RACY_DEMO=ON -DCMAKE_BUILD_TYPE=RelWithDebInfo
cmake --build build-tsan
./build-tsan/out/racy
echo "exit status: $?"
./build-tsan/out/atomics
```
What you should see, from the sanitizer's documentation (not yet run by the author): `racy` prints a report that starts with `WARNING: ThreadSanitizer: data race (pid=...)`, then the two conflicting accesses with their source lines, the thread that created each, and a final `SUMMARY: ThreadSanitizer: data race ...` line; the program then ends with the exit status `66` (the TSan default after a report). Then `atomics` should print the six lines of output and **no** report: every shared access is atomic or ordered by a join. The separate folder `build-tsan` keeps the sanitizer build away from the plain `build` of "Run it". TSan cannot be combined with AddressSanitizer in one build (choose one per build folder). Do not trust a Windows (MSVC) run to tell you that code is race-free.

## How it works
**Data race.** The standard defines it precisely: two conflicting accesses (same memory location, at least one a write) that are not both atomic and not ordered by *happens-before* are a data race, and a data race is undefined behaviour. The compiler is then free to assume it never happens, which is why "it prints the right number on my machine" proves nothing.

**Why order is not obvious.** The compiler may reorder or merge accesses it believes independent, and each processor core has store buffers and caches that make writes visible to other cores at different times. x86-64 keeps stores in order (a fairly strong model); ARM, as in Apple silicon and most phones, is weaker. A program with a data race can behave on the first and fail on the second.

**Building blocks of ordering.**

| Relation | Meaning | Example in this lesson |
|---|---|---|
| sequenced-before | order of evaluation inside one thread | `payload = 42` before `ready.store(...)` |
| synchronizes-with | a release operation and an acquire operation on the same atomic; or a mutex unlock and the next lock; or a thread's end and `join` | `ready.store(release)` and `ready.load(acquire)` that sees `true` |
| happens-before | the transitive combination of the two | the write of `payload` is visible to the read of `payload` |

**Memory orders** (the argument of every atomic operation, default `seq_cst`):

| Order | Guarantee | Use |
|---|---|---|
| `relaxed` | the operation is atomic; no ordering with other memory | counters and statistics that are read after a join |
| `acquire` (load) | later reads and writes of this thread cannot move before it | taking a lock, reading a "ready" flag |
| `release` (store) | earlier reads and writes of this thread cannot move after it | giving a lock back, publishing a flag |
| `acq_rel` | both, for read-modify-write operations | `fetch_add` that both takes and gives |
| `seq_cst` | acquire/release plus one global order of all `seq_cst` operations | the default; use it unless you can prove weaker is right |
| `consume` | meant for data dependencies; compilers treat it as `acquire` and the standard discourages it | do not use |

**Part 1.** The producer writes `payload`, then sets `ready` with *release*. The consumer spins until its *acquire* load sees `true`; that load synchronizes with the store, so the write of `payload` happens-before the read: `seen` is 42. With `relaxed` there would be no synchronizes-with relation, the read of `payload` would race with the write (a data race on a plain `int`), and the standard would allow any behaviour. An x86 machine would probably still print 42 (store order is kept, the compiler might not move the code), which is exactly how such bugs survive testing.

**Part 2.** `fetch_add` with `relaxed` is a single indivisible increment. Nothing else depends on the counter, and the read happens after the threads are joined (the join synchronizes), so relaxed is enough and the result is always 400000. A plain `long` here would be a data race and could lose updates. `counter = counter + 1` on an atomic is a load and a store: two operations, not one; `fetch_add` and `++` are one.

**Part 3.** `test_and_set(acquire)` takes the flag and `clear(release)` gives it back, so everything done inside the critical section by one thread is visible to the next thread that takes the lock; that is what `std::mutex` gives you too. `counter` is a plain `long` protected by the spin lock, and the result is 200000. A spin lock burns CPU while it waits; `yield()` is a mild courtesy. Use `std::mutex` unless you have measured a reason not to; user-space spin locks suffer when a lock holder is descheduled (priority inversion).

**Part 4.** `compare_exchange_weak(current, candidate)` means: if the atomic still equals `current`, set it to `candidate` and return true; otherwise copy the real value into `current` and return false. The loop retries only while the candidate is still larger. It may fail *spuriously* (the `weak` form), which is why it is in a loop. This is the pattern of every lock-free update of a single word. Be careful with multi-word structures: the **ABA problem** (a value changes from A to B and back to A, and the compare-and-swap does not notice) and safe memory reclamation make lock-free containers hard; do not write one for production without proof and a library.

**Part 5. False sharing.** Cores move memory in *cache lines* (64 bytes on most x86-64 processors; some processors use 128). If thread 1 writes `a` and thread 2 writes `b` and both are in the same line, the line ping-pongs between the cores although the threads never touch the same variable. `Padded` forces each counter onto its own 64-byte boundary with `alignas(64)`, so `sizeof(Padded)` is 128 (the `static_assert`). C++17 names the value `std::hardware_destructive_interference_size` in `<new>`; it is not provided by every library (check the feature macro `__cpp_lib_hardware_interference_size`), and GCC warns that its value can differ between compilations, which is why this lesson uses a literal. The `#pragma warning` lines silence MSVC warning C4324, which only says "this structure was padded because of `alignas`", exactly what we asked for. Whether padding wins on your machine is a measurement (below), not a given.

**Misconception:** "`volatile` makes a variable thread-safe." In C++ it does not: `volatile` prevents some compiler optimisations on one variable for memory-mapped hardware, but it neither makes operations atomic nor orders them for other threads. Use `std::atomic`.

```mermaid
flowchart LR
    A["producer: payload = 42"] --> B["ready.store(true, release)"]
    B -.->|"synchronizes-with"| C["ready.load(acquire) sees true"]
    C --> D["consumer: reads payload, always 42"]
```

### Decision record (ADR-05): mutexes by default, atomics for single words, no home-made lock-free containers
- **Context:** a counter, a stop flag, a hot queue and a cache are shared between threads.
- **Decision:** counters and flags: `std::atomic` with the weakest order you can justify in a comment (default `seq_cst`); everything with an invariant over more than one word: `std::mutex`; queues and caches: a maintained library; hand-written lock-free code only after a measured need, with a written proof sketch, ThreadSanitizer and stress tests, and a second reviewer.
- **Consequences:** slightly more locking than strictly necessary; far fewer bugs that appear only on other CPUs; reviewers can reject any `memory_order_relaxed` that is not on a plain counter.

### When not to use atomics and lock-free techniques
- When a mutex is fast enough: you have not measured that it is not.
- For anything with an invariant over two or more variables (a pair of counters that must stay consistent).
- For large types: `std::atomic<T>` of a big struct uses a hidden lock; check `is_lock_free()`.
- With more spinning threads than cores.
- As a reason to skip ThreadSanitizer: lock-free code needs it most.

### Failure modes to review
- Publishing with `relaxed` (no synchronizes-with), or release with no matching acquire (only one side annotated).
- Plain data modified after being published through an atomic flag.
- `volatile` used for threads, `bool` flags that are not atomic (the compiler may read them once and loop forever).
- Compound operations written as separate load and store.
- ABA, memory reclamation (deleting a node another thread still reads).
- False sharing between per-thread counters, array slots, locks that sit next to data (lesson 04's `partial` vector is an example).
- Spin loops without a pause or yield and without a limit.
- Code verified only on x86: weaker processors (ARM) show the bugs.

### Measurements to take
- **False sharing:** run `atomics --time` at least 10 times on a quiet machine and keep the median of each layout; vary the number of threads. The difference between `packed` and `padded` is your measurement; none is claimed here. On Linux, `perf c2c` reports cache-line contention directly (install and check: the `perf` row of the profiler table in [lesson 04](04-threads-and-synchronisation.md#measurements-to-take)).
- **Lock versus atomic:** replace the spin lock with `std::mutex` in `spin_lock_demo` and compare, at your real thread count and critical-section length.
- **Correctness:** ThreadSanitizer on every concurrent test on Linux or macOS (CI), and a stress test that runs the concurrent parts thousands of times; for ARM behaviour, run on real ARM hardware.
- **Hardware facts:** record the CPU model and the number of cores next to every number.

## Try it
All three rungs use a second folder, `try05`, next to `lesson05`. Create it and save the two files of Rung 1 in it (type them from this page; the same files are in the course repository under `exercise/starter/`).

**File: terminal (not a saved file), Windows PowerShell**
```powershell
New-Item -ItemType Directory -Force -Path "$HOME/code101/cpp301/try05" | Out-Null
Set-Location "$HOME/code101/cpp301/try05"
```

**File: terminal (not a saved file), macOS/Linux**
```bash
mkdir -p "$HOME/code101/cpp301/try05"
cd "$HOME/code101/cpp301/try05"
```
The folder must directly contain `CMakeLists.txt`.

### Rung 1. Guided practice
Write `update_min`, the mirror of `update_max`, with a compare-and-swap loop.

**File: `try05/CMakeLists.txt`**
```cmake
cmake_minimum_required(VERSION 3.28)
project(minimum LANGUAGES CXX)

# Put the finished program in build/out on every system.
set(CMAKE_RUNTIME_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/$<1:out>")

find_package(Threads REQUIRED)

add_executable(minimum main.cpp)
target_compile_features(minimum PRIVATE cxx_std_20)
set_target_properties(minimum PROPERTIES CXX_EXTENSIONS OFF)
target_link_libraries(minimum PRIVATE Threads::Threads)

if(MSVC)
  target_compile_options(minimum PRIVATE /W4 /permissive-)
else()
  target_compile_options(minimum PRIVATE -Wall -Wextra -Wpedantic)
endif()
```

**File: `try05/main.cpp` (starter)**
```cpp
#include <atomic>
#include <iostream>
#include <thread>
#include <vector>

// Goal: lower `target` to `candidate` when candidate is smaller, from many threads, without a mutex.
// Use a compare-and-swap loop (compare_exchange_weak).
void update_min(std::atomic<int>& target, int candidate) {
    // TODO: load the current value, then loop while candidate is smaller and the exchange fails.
    (void)target;
    (void)candidate;
}

int main() {
    std::atomic<int> smallest{1'000'000};
    {
        std::vector<std::jthread> threads;
        for (int id = 0; id < 4; ++id) {
            threads.emplace_back([&smallest, id] {
                for (int k = 0; k < 1000; ++k) {
                    update_min(smallest, 5000 - (id * 1000 + k));
                }
            });
        }
    }
    std::cout << "smallest value seen: " << smallest.load() << '\n';
    return 0;
}
```
The untouched starter prints `smallest value seen: 1000000`. Target output:
```text
smallest value seen: 1001
```
Build and run in `try05` (first with the untouched starter, then after you fill the TODO and save):

**File: terminal (not a saved file), Windows PowerShell, in `$HOME/code101/cpp301/try05`**
```powershell
cmake -S . -B build
cmake --build build
.\build\out\minimum.exe
```
**macOS/Linux** (not run on this OS): the same two `cmake` lines, then `./build/out/minimum`.

### Rung 2. Change the behaviour
In the finished `lesson05` program (`$HOME/code101/cpp301/lesson05/main.cpp`) change the `ready` store and load in `message_passing` to `std::memory_order_relaxed`, save, and rebuild with `cmake --build build`. Run it ten times: PowerShell `1..10 | ForEach-Object { .\build\out\atomics.exe | Select-String "message payload" }`; bash `for i in $(seq 10); do ./build/out/atomics | grep "message payload"; done`. Explain, without guessing, why seeing 42 every time proves nothing, and which tool from this lesson would complain on Linux. Then restore `release` and `acquire` and rebuild.

### Rung 3. Stretch (optional)
Design a single-producer, single-consumer ring buffer of 8 integers with two atomic indices. Write down, for each of the four index operations (producer reads tail, producer writes head, consumer reads head, consumer writes tail), which memory order you choose and why. Do not implement it unless you will also run ThreadSanitizer on it.

<details><summary>Solution for Rung 1</summary>

The loop keeps trying while the new value is still smaller. A failed exchange puts the real value into `current`, so the next test uses fresh data.

**File: `exercise/solution/main.cpp`**
```cpp
#include <atomic>
#include <iostream>
#include <thread>
#include <vector>

// Goal: lower `target` to `candidate` when candidate is smaller, from many threads, without a mutex.
// Use a compare-and-swap loop (compare_exchange_weak).
void update_min(std::atomic<int>& target, int candidate) {
    int current = target.load(std::memory_order_relaxed);
    while (candidate < current && !target.compare_exchange_weak(current, candidate, std::memory_order_relaxed)) {
        // On failure `current` holds the fresh value; the loop tests again.
    }
}

int main() {
    std::atomic<int> smallest{1'000'000};
    {
        std::vector<std::jthread> threads;
        for (int id = 0; id < 4; ++id) {
            threads.emplace_back([&smallest, id] {
                for (int k = 0; k < 1000; ++k) {
                    update_min(smallest, 5000 - (id * 1000 + k));
                }
            });
        }
    }
    std::cout << "smallest value seen: " << smallest.load() << '\n';
    return 0;
}
```
`CMakeLists.txt` is identical to the starter's. The smallest candidate is `5000 - 3999 = 1001`. Relaxed is enough: the program reads the result after the join, and no other data depends on the value.
</details>

## Check yourself
1. Define a data race in one sentence.
   <details><summary>Answer</summary>Two threads access the same memory location, at least one writes, they are not both atomic operations and neither happens before the other; the behaviour is undefined.</details>
2. Predict: which relation makes `seen == 42` guaranteed in `message_passing`?
   <details><summary>Answer</summary>The acquire load that reads <code>true</code> synchronizes with the release store; together with sequencing in each thread this makes the write of <code>payload</code> happen before the read.</details>
3. When is `memory_order_relaxed` enough?
   <details><summary>Answer</summary>When only the atomic variable itself matters (a counter or statistic) and nothing else is published through it; the result is read after a join or another synchronisation.</details>
4. Why does `Padded` use `alignas(64)`?
   <details><summary>Answer</summary>To place each counter in its own cache line so that cores do not invalidate each other's line (false sharing).</details>
5. Can you run ThreadSanitizer with MSVC on Windows?
   <details><summary>Answer</summary>No. Use GCC or Clang on Linux or macOS (for example WSL 2 on Windows), or a CI job.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| Typical message from CMake: "MSVC has no ThreadSanitizer. Use GCC or Clang on Linux or macOS ..." | `-DSANITIZE_THREAD=ON` on Windows with Visual Studio | Run the sanitizer build on Linux, macOS or WSL |
| Typical message from the compiler: "invalid argument '-fsanitize=address' not allowed with '-fsanitize=thread'" | Both sanitizers in one build | Use a separate build folder for each |
| `FATAL: ThreadSanitizer: unexpected memory mapping ...` when a TSan program starts (typical, new Linux kernels with older compilers) | The kernel's address randomisation is wider than the sanitizer runtime expects | Update GCC or Clang, or run `sudo sysctl vm.mmap_rnd_bits=28` and start the program again |
| PowerShell: `wsl` is not recognized, or `wsl --list --verbose` shows no `Ubuntu` row | WSL or Ubuntu is not installed | Administrator PowerShell: `wsl --install -d Ubuntu`, restart, create the Linux user, check again |
| ThreadSanitizer prints `data race` for code that uses `std::atomic_thread_fence` | TSan does not model standalone fences | Prefer operations with memory orders, or suppress after a review |
| A counter ends below the expected total | A plain `long` or non-atomic update shared between threads | `std::atomic` with `fetch_add`, or a mutex |
| Typical message: "alignment specifier ... padded" warning C4324 on MSVC | `alignas` on a member pads the structure | Expected here; the pragma in the lesson silences it |
| Output `smallest value seen: 1000000` | You ran the unfinished starter | Complete the TODO and rebuild |
| `cmake` cannot find `CMakeLists.txt` | The terminal is in the wrong folder | `Set-Location "$HOME/code101/cpp301/lesson05"` (or `cd`) |

## Best practice
Prefer no sharing; then locks with RAII; use atomics only for single words and document the reasoning for every non-default memory order. Source: [C++ Core Guidelines, CP.100 and CP.101](https://isocpp.github.io/CppCoreGuidelines/CppCoreGuidelines#cp100-dont-use-lock-free-programming-unless-you-absolutely-have-to) (do not use lock-free programming unless you absolutely have to; distrust your hardware/compiler combination) and [CP.8](https://isocpp.github.io/CppCoreGuidelines/CppCoreGuidelines#cp8-dont-try-to-use-volatile-for-synchronization) (do not use `volatile` for synchronisation); reference: [cppreference: memory model](https://en.cppreference.com/w/cpp/language/memory_model) and [`std::memory_order`](https://en.cppreference.com/w/cpp/atomic/memory_order); tool: [Clang ThreadSanitizer](https://clang.llvm.org/docs/ThreadSanitizer.html).

## Going further
- The same ideas in Rust, with the compiler enforcing `Send` and `Sync`: [Rust 301 lesson 04](../../../rust/301-super-hero-to-legendary/phase-1-advanced-language/04-send-sync-and-fearless-concurrency.md).
- [cppreference: `std::atomic`](https://en.cppreference.com/w/cpp/atomic/atomic), [`std::hardware_destructive_interference_size`](https://en.cppreference.com/w/cpp/thread/hardware_destructive_interference_size), and `std::atomic_ref` and the C++20 `wait`/`notify` operations.
- Hazard pointers and RCU are being added to the standard in C++26; check your library before relying on them.
- C programmers: the same model exists in C11 `<stdatomic.h>`; see the [C track](../../../c/README.md).

## Summary
- You defined a data race and named the three relations that end one.
- You chose memory orders for a flag, a counter, a lock and a compare-and-swap loop and defended each choice.
- You explained false sharing and designed its measurement.
- You described how to run ThreadSanitizer on Linux or macOS and stated that MSVC has none.

## Next lesson
[06. Measure first: benchmarks, allocation and caches](06-measure-first-performance.md): a measurement protocol, Catch2 benchmarks, allocation counting with `std::pmr`, and why contiguous data tends to win.
