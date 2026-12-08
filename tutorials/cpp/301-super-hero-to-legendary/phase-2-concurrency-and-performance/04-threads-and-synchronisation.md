---
track: cpp
level: 301
phase: 2
phase_name: concurrency-and-performance
lesson: "04"
title: "Threads, stop tokens and synchronisation"
time: 90 min
prerequisites: [cpp-201-05, cpp-301-03]
versions: { cmake: "3.28 or newer", cxx: "C++20", compilers: "Visual Studio 2022 or newer, GCC 11+, Clang 17+ with libc++ -fexperimental-library or libstdc++ 11+" }
verified: 2026-12-06 on Windows 11, MSVC 19.52, CMake 4.3.1 (run by the maintainer)
source: source/cpp/301-super-hero-to-legendary/phase-2-concurrency-and-performance/04-threads-and-synchronisation/
assets: []
---

# 04. Threads, stop tokens and synchronisation


## What you will be able to do
By the end of this lesson you will be able to:
- start and stop worker threads safely with `std::jthread` and `std::stop_token`;
- write a bounded blocking queue with `std::mutex` and `std::condition_variable_any`, and explain why every wait needs a predicate;
- avoid a lock-ordering deadlock with `std::scoped_lock`;
- review a threaded design for its failure modes (lost wake-ups, unbounded queues, work under a lock, exceptions in threads) and name what to measure.

## Recap
1. From lesson 03: why is a scheduler of coroutines free of data races, and when does it stop being free of them?
   <details><summary>Answer</summary>Everything runs on one thread, one coroutine at a time. As soon as coroutines resume on several threads, they share data like any threads and need the tools of this lesson.</details>
2. From C++ 201 lesson 05: what does RAII do for a resource?
   <details><summary>Answer</summary>The destructor releases it, even when an exception leaves the scope. Locks and joining threads are RAII objects for the same reason.</details>
3. From lesson 03: what is a reference parameter captured by a coroutine a risk of?
   <details><summary>Answer</summary>A dangling reference. Threads have the same rule: a lambda that captures by reference must not outlive what it references.</details>

## Why it matters
A restaurant kitchen has a pass: a counter where cooks put finished plates and waiters pick them up. The counter holds only a few plates; when it is full, cooks wait, when it is empty, waiters wait, and when the restaurant closes, everyone finishes what is on the counter and goes home. That is a bounded queue with cooperative shutdown, the most useful building block of concurrent programs. This lesson builds it, and then shows what can go wrong with it. It rests on the rules that C++11 introduced and C++20 completed with `std::jthread` and `std::stop_token`. The capstone's `Worker` class (`src/core/Concurrency.hpp`) uses exactly this design.

## What you will build
A program `workers` with three small experiments: a pipeline of one producer and three worker threads that square the numbers 1 to 20 through a queue of capacity 4; a thread that is blocked on an empty queue and is woken by a stop request; and two threads that transfer money between two accounts in opposite directions without deadlock. The output has three lines.

## Before you start
- **Folder:** `$HOME/code101/cpp301/lesson04` (Step 1 creates it).
- **Lessons first (recommended):** lessons 01 to 03.
- **Time:** 90 minutes.
- **Tools.** Nothing new to install in the Steps: the compiler and CMake of [lesson 01](../phase-1-advanced-language/01-compile-time-programming.md#before-you-start) (installed in [C++ 101 lesson 01, Step 2](../../101-zero-to-hero/phase-1-foundations/01-hello-cpp.md#step-2-install-a-compiler-and-cmake)). Check them:

| Tool | Version this lesson uses | Check (any folder) | Expected result |
|---|---|---|---|
| C++20 compiler with `<stop_token>` and `std::jthread` | Course machine: MSVC 19.52. Minimum: Visual Studio 2019 16.9 (2022 or newer recommended), GCC 10, Clang 17 with libc++ (still marked experimental there: some versions need `-fexperimental-library`) or Clang with libstdc++ 11 or newer. macOS: compare `clang++ --version` with the cppreference C++20 compiler support table; if Apple Clang lacks `std::jthread`, install GCC with `brew install gcc` and build with it | Windows: **Developer PowerShell for VS**, then `cl`; Linux: `g++ --version`; macOS: `clang++ --version` | Windows: `Microsoft (R) C/C++ Optimizing Compiler Version 19.xx` (typical); Linux: GCC major version 11 or higher |
| CMake | Course machine: 4.3.1. Minimum: 3.28 | `cmake --version` | `cmake version 3.28.x` or higher |

  The profilers named in "Measurements to take" are optional and not used in the Steps; their install and check commands are in the table there. Linux and macOS commands are shown and marked "not run on this OS".
- **Source pack (optional):** every file is shown in full in this lesson. The finished code, the exercise starter and the solution are in the course repository https://github.com/Uee03/Code101 under `source/cpp/301-super-hero-to-legendary/phase-2-concurrency-and-performance/04-threads-and-synchronisation/` (on that page choose **Code, Download ZIP**, or run `git clone https://github.com/Uee03/Code101.git`).

## Steps

### Step 1. Create the folder
**File: terminal (not a saved file), Windows PowerShell**
```powershell
New-Item -ItemType Directory -Force -Path "$HOME/code101/cpp301/lesson04" | Out-Null
Set-Location "$HOME/code101/cpp301/lesson04"
```

**File: terminal (not a saved file), macOS/Linux**
```bash
mkdir -p "$HOME/code101/cpp301/lesson04"
cd "$HOME/code101/cpp301/lesson04"
```
Open only this folder in VS Code (**File > Open Folder...**). What you see: no output; `Get-Location` (PowerShell) or `pwd` prints a path ending in `cpp301/lesson04`.

### Step 2. Write the build recipe
Create a file `CMakeLists.txt` in this folder, paste the content below and save it.
**File: `CMakeLists.txt`**
```cmake
cmake_minimum_required(VERSION 3.28)
project(workers LANGUAGES CXX)

# Put the finished program in build/out on every system.
set(CMAKE_RUNTIME_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/$<1:out>")

find_package(Threads REQUIRED)

add_executable(workers main.cpp)
target_compile_features(workers PRIVATE cxx_std_20)
set_target_properties(workers PROPERTIES CXX_EXTENSIONS OFF)
target_link_libraries(workers PRIVATE Threads::Threads)

if(MSVC)
  target_compile_options(workers PRIVATE /W4 /permissive-)
else()
  target_compile_options(workers PRIVATE -Wall -Wextra -Wpedantic)
endif()
```
New compared with earlier lessons: `find_package(Threads REQUIRED)` finds the system's thread library and `Threads::Threads` links it. On Windows and on current Linux systems it adds nothing, on older Linux systems it adds `-pthread`; writing it always keeps the recipe portable.

### Step 3. Write the program
Create a file `main.cpp` in the same folder and type the content below.

**Predict before you run:** three workers share the numbers 1 to 20 in an unknown order, so which thread squares which number is not predictable. What *is* predictable about the first line, and why?

**File: `main.cpp`**
```cpp
#include <condition_variable>
#include <cstddef>
#include <deque>
#include <iostream>
#include <mutex>
#include <optional>
#include <stop_token>
#include <thread>
#include <utility>
#include <vector>

// A bounded blocking queue. Waiting also ends when the caller's stop token is triggered.
template <class T>
class BoundedQueue {
public:
    explicit BoundedQueue(std::size_t capacity) : capacity_{capacity} {}

    // Returns false when stop was requested before there was room.
    bool push(T item, std::stop_token stop) {
        std::unique_lock lock{mutex_};
        if (!not_full_.wait(lock, stop, [this] { return items_.size() < capacity_; })) {
            return false;
        }
        items_.push_back(std::move(item));
        lock.unlock();
        not_empty_.notify_one();
        return true;
    }

    // Returns an empty optional when stop was requested and nothing is left to take.
    std::optional<T> pop(std::stop_token stop) {
        std::unique_lock lock{mutex_};
        if (!not_empty_.wait(lock, stop, [this] { return !items_.empty(); })) {
            return std::nullopt;
        }
        T item = std::move(items_.front());
        items_.pop_front();
        lock.unlock();
        not_full_.notify_one();
        return item;
    }

private:
    std::mutex mutex_;
    std::condition_variable_any not_empty_;
    std::condition_variable_any not_full_;
    std::deque<T> items_;
    std::size_t capacity_;
};

struct Account {
    explicit Account(long start) : balance{start} {}

    std::mutex mutex;
    long balance;
};

// scoped_lock takes both mutexes without risking a deadlock, whatever the order of the arguments.
void transfer(Account& from, Account& to, long amount) {
    if (&from == &to) {
        return;
    }
    const std::scoped_lock lock{from.mutex, to.mutex};
    from.balance -= amount;
    to.balance += amount;
}

void run_pipeline() {
    BoundedQueue<int> queue{4};
    std::mutex totals_mutex;
    long sum_of_squares = 0;
    int processed = 0;

    std::vector<std::jthread> workers;
    for (int id = 0; id < 3; ++id) {
        workers.emplace_back([&queue, &totals_mutex, &sum_of_squares, &processed](std::stop_token stop) {
            long local_sum = 0;
            int local_count = 0;
            while (const std::optional<int> item = queue.pop(stop)) {
                local_sum += static_cast<long>(*item) * *item;
                ++local_count;
            }
            const std::scoped_lock lock{totals_mutex};
            sum_of_squares += local_sum;
            processed += local_count;
        });
    }

    for (int value = 1; value <= 20; ++value) {
        queue.push(value, std::stop_token{});
    }
    for (auto& worker : workers) {
        worker.request_stop();
    }
    workers.clear();
    std::cout << "processed " << processed << " items, sum of squares " << sum_of_squares << '\n';
}

void run_cancellation() {
    BoundedQueue<int> idle{1};
    bool woke_empty = false;
    std::jthread waiter([&idle, &woke_empty](std::stop_token stop) {
        woke_empty = !idle.pop(stop).has_value();
    });
    waiter.request_stop();
    waiter.join();
    std::cout << "waiter woke up empty-handed: " << std::boolalpha << woke_empty << '\n';
}

void run_transfers() {
    Account a{1000};
    Account b{1000};
    {
        std::jthread forward([&] {
            for (int i = 0; i < 1000; ++i) {
                transfer(a, b, 1);
            }
        });
        std::jthread backward([&] {
            for (int i = 0; i < 400; ++i) {
                transfer(b, a, 1);
            }
        });
    }
    std::cout << "a=" << a.balance << " b=" << b.balance << " total=" << a.balance + b.balance << '\n';
}

int main() {
    run_pipeline();
    run_cancellation();
    run_transfers();
    return 0;
}
```

## Run it
Run these commands in the lesson folder (Step 1).

**File: terminal (not a saved file), Windows PowerShell, in `$HOME/code101/cpp301/lesson04`**
```powershell
cmake -S . -B build
cmake --build build
.\build\out\workers.exe
```
**macOS/Linux** (not run on this OS):
```bash
cmake -S . -B build
cmake --build build
./build/out/workers
```
What you see: during configure, a line `Found Threads: TRUE` (typical), then the build line `workers.vcxproj -> ...\build\out\workers.exe`. If the program does not finish within a few seconds, press **Ctrl+C** and see "Common mistakes". Expected output of the program (typical):
```text
processed 20 items, sum of squares 2870
waiter woke up empty-handed: true
a=400 b=1600 total=2000
```
`2870` is 1 + 4 + ... + 400, that is 20 * 21 * 41 / 6. The totals are the same whichever worker handled which number: that is the predictable part. The last line: `a` gives away 1000 and receives 400, so 1000 - 1000 + 400 = 400; `b` ends with 1000 + 1000 - 400 = 1600; the total of 2000 is the **invariant** that the locks protect.

## How it works
**Threads: `std::thread` versus `std::jthread`.** A `std::thread` that is still joinable when it is destroyed calls `std::terminate`: forgetting `join()` kills the program. `std::jthread` (C++20) fixes that: its destructor calls `request_stop()` and then `join()`. It also owns a `std::stop_source` and passes the matching `std::stop_token` as the first argument to the thread function if the function accepts one. In `run_pipeline`, `workers.clear()` destroys the `jthread` objects, which joins every thread before the result is read; the join is also what makes the workers' writes visible to the main thread (lesson 05 explains this as *synchronizes-with*).

**Stop is a request, not a kill.** `request_stop()` sets a flag and runs registered callbacks; the thread must look at the token (here, inside `wait`) and return by itself. Nothing is interrupted in the middle of a statement, so destructors and cleanup run normally.

**The mutex protects an invariant, not a variable.** For `BoundedQueue` the invariant is "`items_` never has more than `capacity_` elements and is only changed under `mutex_`". Every access to `items_` is under the lock; the state is private so that no caller can bypass it. Lock types:

| Type | Use it for |
|---|---|
| `std::lock_guard` | simple, always-held scope |
| `std::unique_lock` | when you must unlock early or hand it to a condition variable (as in `push` and `pop`) |
| `std::scoped_lock` | one or more mutexes at once, deadlock-free (as in `transfer`) |
| `std::shared_mutex` with `std::shared_lock` | many readers, rare writers (measure first) |

**Condition variables: wait for a condition, not for a signal.** `not_empty_.wait(lock, stop, predicate)` does what this loop does: while the predicate is false and stop has not been requested, release the lock, sleep, and re-take the lock when woken, then test the predicate again. Two facts make the predicate mandatory: *spurious wake-ups* (a wait may return without a notify) and *lost wake-ups* (a notify with nobody waiting is forgotten, so the condition must be stored in data, here `items_`, and tested). With a stop token the wait returns `false` only if stop was requested **and** the predicate is still false: that is why the workers drain the queue before they exit, and why the total is always 20 items. `std::condition_variable_any` is used because only the `_any` variant accepts a stop token; plain `std::condition_variable` works with `std::unique_lock<std::mutex>` and no token.

**Notify after unlocking.** `lock.unlock(); not_empty_.notify_one();` wakes a waiter that can take the lock at once instead of blocking on it immediately. Notifying under the lock is also correct; it is only a performance question.

**Deadlock.** If thread 1 locks `a` then `b` while thread 2 locks `b` then `a`, each can hold one and wait forever for the other. Deadlock needs four things (hold and wait, no pre-emption, mutual exclusion, circular wait); removing circular wait is the practical cure. `std::scoped_lock lock{from.mutex, to.mutex}` locks both with a deadlock-avoidance algorithm. A second cure is a global lock order that is written down. `if (&from == &to) return;` matters: locking the same `std::mutex` twice in one thread is undefined behaviour.

**Misconception:** "a mutex makes the program thread-safe". It makes *one critical section* safe. A check followed by an action in two separate critical sections (`if (queue.empty()) ... queue.pop()`) is still a race; that is why `pop` waits and takes the item in one critical section.

```mermaid
flowchart LR
    P["producer: push"] -->|"waits if full"| Q["BoundedQueue, capacity 4"]
    Q -->|"waits if empty"| W1["worker 1: pop"]
    Q --> W2["worker 2: pop"]
    Q --> W3["worker 3: pop"]
    S["request_stop"] -.->|"wakes waiters; they drain the queue, then return"| W1
```

### Decision record (ADR-04): a bounded queue between stages, shared state only for results
- **Context:** work items are produced faster than they are processed, and the program must stop cleanly.
- **Options:** (a) a thread per item; (b) a shared vector guarded by one big mutex that every thread polls; (c) a bounded queue with a fixed number of `std::jthread` workers.
- **Decision:** (c). The capacity gives back-pressure (the producer slows down instead of exhausting memory), the worker count bounds the resource use, and stop tokens give a defined shutdown. Results are accumulated in thread-local variables and merged once under a lock.
- **Consequences:** a queue is a contention point; one lock per push and pop. If measurements show contention, batch items or use a library's concurrent queue; do not invent lock-free code first (lesson 05).

### When not to use these tools
- Do not start a thread per task: thread creation and stacks cost; use a fixed pool as above or a library's pool.
- Do not use a condition variable for a one-shot "done" signal; `std::promise`/`std::future`, `std::latch` or `std::barrier` (C++20) say it more directly.
- Do not write your own queue for production if your project already has `oneTBB`, `Boost.Lockfree` or a platform queue; this one teaches the mechanism.
- Do not share mutable data when you can give every thread its own part and merge afterwards (the exercise).

### Failure modes to review
- Waiting without a predicate (spurious wake-up bugs) and notifying before the state changes (lost wake-up).
- Unbounded queues: memory grows when the consumer is slower.
- Holding a lock while calling code you do not control (callbacks, logging, I/O): a hidden lock order and long hold times.
- Exceptions leaving a thread function: `std::terminate`. Catch at the top of the thread function and report (the capstone's `Worker::run` does).
- Members that are used by a thread must be constructed before the thread starts and destroyed after it ends: declare the thread member **last**, as the capstone does.
- `std::thread::detach` and detached threads that capture references; shutdown order at program exit.
- `std::thread::hardware_concurrency()` may return 0 ("not known"): never divide by it unchecked.
- Priority inversion and starvation: a low-priority thread holds a lock that a high-priority thread needs.

### Measurements to take
- **Scaling:** run the pipeline with 1, 2, 4, 8 workers and your real per-item work, and record items per second. Stop adding threads where the curve flattens or falls.
- **Queue capacity:** try capacities 1, 4, 64, 1024 and look at throughput and at peak memory; the best value is usually small.
- **Wait time:** time spent blocked in `push` and `pop` tells you which side is the bottleneck.
- **Contention:** an OS profiler (optional, not used in the Steps). Install and check once:

  | Profiler | Version | Install | Check | Where to start it |
  |---|---|---|---|---|
  | Visual Studio Performance Profiler (Windows) | the version of your Visual Studio (Community edition is free; the Build Tools alone do not include the profiler window) | Installer from https://visualstudio.microsoft.com/downloads/ with the workload **Desktop development with C++** | Open Visual Studio, menu **Debug > Performance Profiler** | Choose **CPU Usage**, start with your program built in Release |
  | Windows Performance Recorder `wpr` and Windows Performance Analyzer (Windows) | `wpr` ships with Windows; WPA is part of the Windows ADK (https://learn.microsoft.com/en-us/windows-hardware/test/wpt/windows-performance-analyzer) and is also offered in the Microsoft Store as "Windows Performance Analyzer" | Install WPA from the Store page or the ADK installer (WPA only) | PowerShell: `wpr -help` prints the usage text | `wpr -start CPU` ... `wpr -stop trace.etl` in an **administrator** PowerShell, then open `trace.etl` in WPA |
  | `perf` (Linux) | the version that matches your kernel; record it with the result | Ubuntu: `sudo apt install linux-tools-generic` (also `linux-tools-$(uname -r)` when apt asks for it); not available in a stock WSL 2 kernel | `perf --version` prints `perf version ...` | `perf stat ./build/out/workers`, `perf record -g ./build/out/workers`, `perf report` |
  | Instruments (macOS) | the version of your Xcode | Install Xcode from the Mac App Store | Xcode menu **Xcode > Open Developer Tool > Instruments** opens it | Template **System Trace** |

  Not run by the author on any system. A profiler needs symbols: build Release with debug information (`/Zi` and linker `/DEBUG` for MSVC, `-g` for GCC and Clang).
- **Correctness:** run the program under ThreadSanitizer on Linux or macOS (lesson 05). MSVC has no ThreadSanitizer.

## Try it
All three rungs use a second folder, `try04`, next to `lesson04`. Create it and save the two files of Rung 1 in it (type them from this page; the same files are in the course repository under `exercise/starter/`).

**File: terminal (not a saved file), Windows PowerShell**
```powershell
New-Item -ItemType Directory -Force -Path "$HOME/code101/cpp301/try04" | Out-Null
Set-Location "$HOME/code101/cpp301/try04"
```

**File: terminal (not a saved file), macOS/Linux**
```bash
mkdir -p "$HOME/code101/cpp301/try04"
cd "$HOME/code101/cpp301/try04"
```
The folder must directly contain `CMakeLists.txt`.

### Rung 1. Guided practice
Finish `parallel_sum`: each thread sums its own part of the vector into its own slot of `partial`, and the function returns the total. No mutex is needed. Why?

**File: `try04/CMakeLists.txt`**
```cmake
cmake_minimum_required(VERSION 3.28)
project(parallel_sum LANGUAGES CXX)

# Put the finished program in build/out on every system.
set(CMAKE_RUNTIME_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/$<1:out>")

find_package(Threads REQUIRED)

add_executable(parallel_sum main.cpp)
target_compile_features(parallel_sum PRIVATE cxx_std_20)
set_target_properties(parallel_sum PROPERTIES CXX_EXTENSIONS OFF)
target_link_libraries(parallel_sum PRIVATE Threads::Threads)

if(MSVC)
  target_compile_options(parallel_sum PRIVATE /W4 /permissive-)
else()
  target_compile_options(parallel_sum PRIVATE -Wall -Wextra -Wpedantic)
endif()
```

**File: `try04/main.cpp` (starter)**
```cpp
#include <algorithm>
#include <cstddef>
#include <iostream>
#include <numeric>
#include <thread>
#include <vector>

// Goal: sum `values` with `thread_count` threads. Every thread sums its own chunk into its own
// slot of `partial`, so no mutex is needed: different slots are different objects.
long parallel_sum(const std::vector<int>& values, std::size_t thread_count) {
    const std::size_t workers = std::max<std::size_t>(thread_count, 1);
    const std::size_t chunk = (values.size() + workers - 1) / workers;
    std::vector<long> partial(workers, 0);
    {
        std::vector<std::jthread> threads;
        for (std::size_t t = 0; t < workers; ++t) {
            // TODO: start a thread that adds values[begin] .. values[end - 1] to partial[t],
            //       with begin = t * chunk and end = begin + chunk, both limited to values.size().
            (void)t;
        }
        (void)chunk;
    }
    // TODO: return the sum of all partial results.
    (void)partial;
    return 0;
}

int main() {
    std::vector<int> values(100);
    std::iota(values.begin(), values.end(), 1);
    std::cout << "sum of 1..100 with 4 threads: " << parallel_sum(values, 4) << '\n';
    std::cout << "sum of nothing with 3 threads: " << parallel_sum({}, 3) << '\n';
    return 0;
}
```
The untouched starter prints `0` in both lines. Target output:
```text
sum of 1..100 with 4 threads: 5050
sum of nothing with 3 threads: 0
```
Build and run in `try04` (first with the untouched starter, then after you fill the TODOs and save):

**File: terminal (not a saved file), Windows PowerShell, in `$HOME/code101/cpp301/try04`**
```powershell
cmake -S . -B build
cmake --build build
.\build\out\parallel_sum.exe
```
**macOS/Linux** (not run on this OS): the same two `cmake` lines, then `./build/out/parallel_sum`.

### Rung 2. Change the behaviour
Make `parallel_sum` in `try04/main.cpp` return `std::optional<long>` (add `#include <optional>`, change the two `main` lines to print the result with `.value_or(-1)`, rebuild with `cmake --build build` and run again): if any chunk contains a negative number, the function returns an empty optional, and the other workers stop early (share one `std::stop_source`; each worker checks `stop_requested()` in its loop). Which memory is written by more than one thread in your design, and how did you protect it?

### Rung 3. Stretch (optional)
Write a one-page design note for a thumbnail service: images arrive in bursts, resizing takes tens of milliseconds, memory is limited. Decide the queue capacity policy (block, drop oldest, reject), the number of workers, and the shutdown behaviour (drain or discard). List the three measurements you would take first.

<details><summary>Solution for Rung 1</summary>

Every thread writes only to `partial[t]`, and different elements of a vector are different objects, so two threads never write the same memory: no data race and no lock. The `jthread` objects are destroyed at the closing brace of the inner block, which joins them before the results are added.

**File: `exercise/solution/main.cpp`**
```cpp
#include <algorithm>
#include <cstddef>
#include <iostream>
#include <numeric>
#include <thread>
#include <vector>

// Goal: sum `values` with `thread_count` threads. Every thread sums its own chunk into its own
// slot of `partial`, so no mutex is needed: different slots are different objects.
long parallel_sum(const std::vector<int>& values, std::size_t thread_count) {
    const std::size_t workers = std::max<std::size_t>(thread_count, 1);
    const std::size_t chunk = (values.size() + workers - 1) / workers;
    std::vector<long> partial(workers, 0);
    {
        std::vector<std::jthread> threads;
        for (std::size_t t = 0; t < workers; ++t) {
            const std::size_t begin = std::min(t * chunk, values.size());
            const std::size_t end = std::min(begin + chunk, values.size());
            threads.emplace_back([&values, &partial, t, begin, end] {
                for (std::size_t i = begin; i < end; ++i) {
                    partial[t] += values[i];
                }
            });
        }
    }
    return std::accumulate(partial.begin(), partial.end(), 0L);
}

int main() {
    std::vector<int> values(100);
    std::iota(values.begin(), values.end(), 1);
    std::cout << "sum of 1..100 with 4 threads: " << parallel_sum(values, 4) << '\n';
    std::cout << "sum of nothing with 3 threads: " << parallel_sum({}, 3) << '\n';
    return 0;
}
```
`CMakeLists.txt` is identical to the starter's. Note that the neighbouring slots of `partial` share cache lines; correct, but possibly slow. Lesson 05 explains *false sharing* and how to measure it.
</details>

## Check yourself
1. What happens when a joinable `std::thread` is destroyed? And a `std::jthread`?
   <details><summary>Answer</summary><code>std::thread</code>: <code>std::terminate</code>. <code>std::jthread</code>: it requests stop and joins.</details>
2. Predict: why does `run_cancellation` print `true` even if `request_stop` runs before the waiter thread starts?
   <details><summary>Answer</summary>A wait with a stop token checks <code>stop_requested()</code> before sleeping; stop was requested and the queue is empty, so the wait returns false and <code>pop</code> returns an empty optional.</details>
3. Why does the pipeline always count 20 items, although a stop is requested while items may still be queued?
   <details><summary>Answer</summary>The wait returns false only if the predicate is false as well. While items remain the predicate is true, so workers keep taking them; they leave only when the queue is empty.</details>
4. How does `std::scoped_lock` prevent the deadlock of two opposite transfers?
   <details><summary>Answer</summary>It acquires all its mutexes with a deadlock-avoidance algorithm, so the order of the arguments (and therefore of the threads' requests) does not matter.</details>
5. Why must a wait have a predicate?
   <details><summary>Answer</summary>Wake-ups can be spurious and notifications can be lost; the predicate tests the real condition stored in shared data each time.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| The program ends with `terminate called ...` (GCC/Clang) or an abort dialog | A `std::thread` was destroyed while joinable, or an exception escaped a thread function | Use `std::jthread`; catch exceptions inside the thread function |
| The program never finishes | A worker waits for an item that will never come, or a lock order deadlock | Request stop and join; use `scoped_lock` for several mutexes; check that every `wait` has a stop path |
| Typical message: "'jthread' is not a member of 'std'" or "no template named 'jthread' in namespace 'std'" | The standard library does not support `std::jthread` yet or C++20 is off | Use a newer compiler or library; with libc++ check the experimental option; the CMake recipe sets `cxx_std_20` |
| Typical message: "undefined reference to `pthread_create`" | Linux with an old glibc and the thread library missing from the link | Keep `find_package(Threads REQUIRED)` and `target_link_libraries(... Threads::Threads)` |
| Different totals on different runs | A shared variable is changed without the lock, or read before the threads are joined | Put every access under the mutex, or read after `join()` |
| Output `0` in the exercise | You ran the unfinished starter | Complete the TODOs and rebuild |
| `cmake` cannot find `CMakeLists.txt` | The terminal is in the wrong folder | `Set-Location "$HOME/code101/cpp301/lesson04"` (or `cd`) |

## Best practice
Own every thread with an RAII object, take locks with RAII types only, wait on conditions with predicates, and take several mutexes at once with `std::scoped_lock`. Source: [C++ Core Guidelines, CP.20, CP.21 and CP.42](https://isocpp.github.io/CppCoreGuidelines/CppCoreGuidelines#cp20-use-raii-never-plain-lockunlock) (RAII locks, multiple mutexes, never wait without a condition); reference: [cppreference: `std::jthread`](https://en.cppreference.com/w/cpp/thread/jthread), [`std::condition_variable_any::wait`](https://en.cppreference.com/w/cpp/thread/condition_variable_any/wait) and [`std::stop_token`](https://en.cppreference.com/w/cpp/thread/stop_token).

## Going further
- Capstone use of the same design: [desktop-cpp phase 4, threading and state](../../../../capstones/desktop-cpp/tutorials/phase-4-screens/04-screens-threading-state.md) (`Worker`, `UiQueue`, `stop_token` per job).
- [cppreference: `std::latch`, `std::barrier` and `std::counting_semaphore`](https://en.cppreference.com/w/cpp/thread) for one-shot and counting synchronisation.
- Rust's version of the same design, with the compiler checking `Send` and `Sync`: [Rust 301 lesson 04](../../../rust/301-super-hero-to-legendary/phase-1-advanced-language/04-send-sync-and-fearless-concurrency.md).

## Summary
- You started and stopped threads with `std::jthread` and `std::stop_token`.
- You wrote a bounded blocking queue and explained predicates, spurious and lost wake-ups.
- You avoided a lock-ordering deadlock with `std::scoped_lock`.
- You listed the failure modes of threaded designs and the measurements that guide the worker count and queue size.

## Next lesson
[05. Atomics, the memory model and ThreadSanitizer](05-atomics-and-the-memory-model.md): what the compiler and the processor may reorder, how release and acquire make data visible, and how to find data races with a tool.
