---
track: cpp
level: 301
phase: 1
phase_name: advanced-language
lesson: "03"
title: "Coroutines: generators, tasks and awaitables"
time: 95 min (two sittings, break after Run it)
prerequisites: [cpp-201-05, cpp-301-02]
versions: { cmake: "3.28 or newer", cxx: "C++20", compilers: "Visual Studio 2022 or newer, GCC 11+ (GCC 10 with -fcoroutines), Clang 14+ with libstdc++ 11+ or libc++" }
verified: 2026-12-06 on Windows 11, MSVC 19.52, CMake 4.3.1 (run by the maintainer)
source: source/cpp/301-super-hero-to-legendary/phase-1-advanced-language/03-coroutines/
assets: []
---

# 03. Coroutines: generators, tasks and awaitables


## What you will be able to do
By the end of this lesson you will be able to:
- explain what a C++20 coroutine is (a function whose frame lives on the heap and that can suspend), and what the promise type, handle and awaiter each do;
- write a lazy generator and a task type with `co_await`, and trace a round-robin schedule by hand;
- list the lifetime pitfalls (reference parameters, temporaries, destroyed frames) and fix each one;
- say honestly what the standard library gives you (`std::generator` in C++23) and what it does not (no task type, no scheduler).

## Recap
1. From lesson 02: why does `Describable` have a private constructor and `friend Derived`?
   <details><summary>Answer</summary>So that only the intended derived class can use the base; the base casts itself to <code>Derived</code>, which is only safe if the cast is true.</details>
2. From C++ 201 lesson 05: what happens to a moved-from object?
   <details><summary>Answer</summary>It stays valid but its value is unspecified; you may destroy it or assign to it. The coroutine types below set the old handle to empty so the destructor does nothing.</details>
3. From C++ 101 lesson 09: what does RAII mean?
   <details><summary>Answer</summary>A resource is taken in the constructor and given back in the destructor. A coroutine frame is a resource, and <code>Generator</code> and <code>Task</code> are its RAII owners.</details>

## Why it matters
A cook who stops stirring one pot to attend another, and returns exactly where they left off, is a coroutine. Some code reads naturally as "do a bit, wait, continue": a generator that produces values on demand, a parser that is fed chunks, an I/O operation that waits for the network. Coroutines let you write that as straight-line code. C++20 supplies only the *mechanism* (the keywords `co_await`, `co_yield`, `co_return` and a set of customisation points); the library types you actually use are your own or come from a library. That is flexible and easy to get wrong, and this lesson is about the second half of that sentence.

## What you will build
A header `coro.hpp` with three small types: `Generator<T>` (lazy, pull-style), `Task<T>` (lazy, awaitable result) and `Scheduler` (single-threaded round robin), and a program `coroutines` that uses all three and prints thirteen lines. The scheduler trace is worked out by hand in "How it works".

## Before you start
- **Folder:** `$HOME/code101/cpp301/lesson03` (Step 1 creates it).
- **Lessons first (recommended):** lessons 01 and 02, C++ 201 lesson 05.
- **Time:** 95 minutes, in two sittings. Take a break after "Run it".
- **Tools.** Nothing new to install: the compiler and CMake of [lesson 01](01-compile-time-programming.md#before-you-start) (installed in [C++ 101 lesson 01, Step 2](../../101-zero-to-hero/phase-1-foundations/01-hello-cpp.md#step-2-install-a-compiler-and-cmake)). Check them:

| Tool | Version this lesson uses | Check (any folder) | Expected result |
|---|---|---|---|
| C++20 compiler with coroutines | Course machine: MSVC 19.52 (Visual Studio 2026 Build Tools). Minimum: Visual Studio 2019 16.8 (2022 or newer recommended), GCC 10 (the `CMakeLists.txt` adds `-fcoroutines` for GCC), Clang 14 with a C++20 standard library; the exact versions are in cppreference's C++20 compiler support table | Windows: **Developer PowerShell for VS**, then `cl`; Linux: `g++ --version`; macOS: `clang++ --version` | Windows: `Microsoft (R) C/C++ Optimizing Compiler Version 19.xx` (typical); Linux: GCC major version 10 or higher |
| CMake | Course machine: 4.3.1. Minimum: 3.28 | `cmake --version` | `cmake version 3.28.x` or higher |

  Linux and macOS commands are shown and marked "not run on this OS".
- **Source pack (optional):** every file is shown in full in this lesson. The finished code, the exercise starter and the solution are in the course repository https://github.com/Uee03/Code101 under `source/cpp/301-super-hero-to-legendary/phase-1-advanced-language/03-coroutines/` (on that page choose **Code, Download ZIP**, or run `git clone https://github.com/Uee03/Code101.git`).

## Steps

### Step 1. Create the folder
**File: terminal (not a saved file), Windows PowerShell**
```powershell
New-Item -ItemType Directory -Force -Path "$HOME/code101/cpp301/lesson03" | Out-Null
Set-Location "$HOME/code101/cpp301/lesson03"
```

**File: terminal (not a saved file), macOS/Linux**
```bash
mkdir -p "$HOME/code101/cpp301/lesson03"
cd "$HOME/code101/cpp301/lesson03"
```
Open only this folder in VS Code (**File > Open Folder...**). What you see: no output; `Get-Location` (PowerShell) or `pwd` prints a path ending in `cpp301/lesson03`.

### Step 2. Write the build recipe
Create a file `CMakeLists.txt` in this folder, paste the content below and save it.
**File: `CMakeLists.txt`**
```cmake
cmake_minimum_required(VERSION 3.28)
project(coroutines LANGUAGES CXX)

# Put the finished program in build/out on every system.
set(CMAKE_RUNTIME_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/$<1:out>")

add_executable(coroutines main.cpp coro.hpp)
target_compile_features(coroutines PRIVATE cxx_std_20)
set_target_properties(coroutines PROPERTIES CXX_EXTENSIONS OFF)

if(MSVC)
  target_compile_options(coroutines PRIVATE /W4 /permissive-)
else()
  target_compile_options(coroutines PRIVATE -Wall -Wextra -Wpedantic)
endif()

# GCC 10 needs this flag; newer GCC accepts it too.
if(CMAKE_CXX_COMPILER_ID STREQUAL "GNU")
  target_compile_options(coroutines PRIVATE -fcoroutines)
endif()
```
Listing `coro.hpp` among the sources makes IDEs show it; it is not compiled on its own.

### Step 3. Write the coroutine types
Create a file `coro.hpp` in the same folder and type the content below. Read it slowly; each class is explained in "How it works".

**File: `coro.hpp`**
```cpp
#pragma once

#include <coroutine>
#include <deque>
#include <exception>
#include <iterator>
#include <optional>
#include <utility>

// A lazy, single-pass sequence: the coroutine runs only when the consumer asks for the next value.
template <class T>
class Generator {
public:
    struct promise_type {
        T current{};
        std::exception_ptr error;

        Generator get_return_object() {
            return Generator{std::coroutine_handle<promise_type>::from_promise(*this)};
        }
        std::suspend_always initial_suspend() noexcept { return {}; }
        std::suspend_always final_suspend() noexcept { return {}; }
        std::suspend_always yield_value(T value) {
            current = std::move(value);
            return {};
        }
        void return_void() noexcept {}
        void unhandled_exception() { error = std::current_exception(); }
    };

    using handle_type = std::coroutine_handle<promise_type>;

    class Iterator {
    public:
        explicit Iterator(handle_type handle) noexcept : handle_{handle} {}
        const T& operator*() const { return handle_.promise().current; }
        Iterator& operator++() {
            Generator::advance(handle_);
            return *this;
        }
        bool operator==(std::default_sentinel_t) const noexcept { return handle_.done(); }

    private:
        handle_type handle_;
    };

    Generator(const Generator&) = delete;
    Generator& operator=(const Generator&) = delete;
    Generator(Generator&& other) noexcept : handle_{std::exchange(other.handle_, {})} {}
    Generator& operator=(Generator&& other) noexcept {
        if (this != &other) {
            if (handle_) {
                handle_.destroy();
            }
            handle_ = std::exchange(other.handle_, {});
        }
        return *this;
    }
    ~Generator() {
        if (handle_) {
            handle_.destroy();
        }
    }

    Iterator begin() {
        advance(handle_);
        return Iterator{handle_};
    }
    std::default_sentinel_t end() const noexcept { return std::default_sentinel; }

private:
    explicit Generator(handle_type handle) noexcept : handle_{handle} {}

    static void advance(handle_type handle) {
        handle.resume();
        if (handle.promise().error) {
            std::rethrow_exception(handle.promise().error);
        }
    }

    handle_type handle_;
};

// A lazy task that produces one value. `co_await task` starts it and resumes the caller when it finishes.
template <class T>
class Task {
public:
    struct promise_type {
        std::optional<T> value;
        std::exception_ptr error;
        std::coroutine_handle<> continuation;

        Task get_return_object() {
            return Task{std::coroutine_handle<promise_type>::from_promise(*this)};
        }
        std::suspend_always initial_suspend() noexcept { return {}; }

        struct FinalAwaiter {
            bool await_ready() const noexcept { return false; }
            std::coroutine_handle<> await_suspend(std::coroutine_handle<promise_type> finished) const noexcept {
                const std::coroutine_handle<> next = finished.promise().continuation;
                return next ? next : std::noop_coroutine();
            }
            void await_resume() const noexcept {}
        };
        FinalAwaiter final_suspend() noexcept { return {}; }

        void return_value(T result) { value = std::move(result); }
        void unhandled_exception() { error = std::current_exception(); }
    };

    struct Awaiter {
        std::coroutine_handle<promise_type> task;
        bool await_ready() const noexcept { return false; }
        std::coroutine_handle<> await_suspend(std::coroutine_handle<> caller) const noexcept {
            task.promise().continuation = caller;
            return task;
        }
        T await_resume() const {
            if (task.promise().error) {
                std::rethrow_exception(task.promise().error);
            }
            return std::move(*task.promise().value);
        }
    };

    Task(const Task&) = delete;
    Task& operator=(const Task&) = delete;
    Task(Task&& other) noexcept : handle_{std::exchange(other.handle_, {})} {}
    Task& operator=(Task&& other) noexcept {
        if (this != &other) {
            if (handle_) {
                handle_.destroy();
            }
            handle_ = std::exchange(other.handle_, {});
        }
        return *this;
    }
    ~Task() {
        if (handle_) {
            handle_.destroy();
        }
    }

    Awaiter operator co_await() const noexcept { return Awaiter{handle_}; }
    std::coroutine_handle<> handle() const noexcept { return handle_; }
    bool done() const noexcept { return handle_.done(); }
    T result() const {
        if (handle_.promise().error) {
            std::rethrow_exception(handle_.promise().error);
        }
        return *handle_.promise().value;
    }

private:
    explicit Task(std::coroutine_handle<promise_type> handle) noexcept : handle_{handle} {}

    std::coroutine_handle<promise_type> handle_;
};

// A single-threaded round-robin scheduler: a suspended coroutine goes to the back of the queue.
class Scheduler {
public:
    struct YieldAwaiter {
        Scheduler& scheduler;
        bool await_ready() const noexcept { return false; }
        void await_suspend(std::coroutine_handle<> handle) const { scheduler.ready_.push_back(handle); }
        void await_resume() const noexcept {}
    };

    YieldAwaiter yield() noexcept { return YieldAwaiter{*this}; }

    void spawn(std::coroutine_handle<> handle) { ready_.push_back(handle); }

    void run() {
        while (!ready_.empty()) {
            const std::coroutine_handle<> next = ready_.front();
            ready_.pop_front();
            next.resume();
        }
    }

private:
    std::deque<std::coroutine_handle<>> ready_;
};
```

### Step 4. Write the program
Create a file `main.cpp` in the same folder and type the content below.

**Predict before you run:** the scheduler holds two tasks, `A` (three steps) and `pipeline` (which awaits an `inner` worker of two steps). Before you run the program, write down the order of the six lines that start with `A step`, `inner step` and `inner returned`.

**File: `main.cpp`**
```cpp
#include <cstdint>
#include <iostream>
#include <stdexcept>
#include <string>

#include "coro.hpp"

Generator<int> count_to(int last) {
    for (int i = 1; i <= last; ++i) {
        co_yield i;
    }
}

Generator<std::uint64_t> fibonacci() {
    std::uint64_t a = 0;
    std::uint64_t b = 1;
    while (true) {
        co_yield a;
        const std::uint64_t next = a + b;
        a = b;
        b = next;
    }
}

// The text is taken by value: the coroutine frame keeps its own copy.
Generator<char> letters(std::string text) {
    for (const char ch : text) {
        co_yield ch;
    }
}

Generator<int> countdown_then_fail(int from) {
    for (int i = from; i > 0; --i) {
        co_yield i;
    }
    throw std::runtime_error("countdown finished badly");
}

Task<int> worker(Scheduler& scheduler, std::string name, int steps) {
    int total = 0;
    for (int i = 1; i <= steps; ++i) {
        std::cout << name << " step " << i << '\n';
        total += i;
        co_await scheduler.yield();
    }
    co_return total;
}

Task<int> pipeline(Scheduler& scheduler) {
    const int first = co_await worker(scheduler, "inner", 2);
    std::cout << "inner returned " << first << '\n';
    co_return first * 10;
}

int main() {
    std::cout << "count_to(4):";
    for (const int value : count_to(4)) {
        std::cout << ' ' << value;
    }
    std::cout << '\n';

    std::cout << "fibonacci:";
    int taken = 0;
    for (const std::uint64_t value : fibonacci()) {
        if (taken == 10) {
            break;
        }
        ++taken;
        std::cout << ' ' << value;
    }
    std::cout << '\n';

    std::cout << "letters:";
    for (const char ch : letters("coro")) {
        std::cout << ' ' << ch;
    }
    std::cout << '\n';

    try {
        for (const int value : countdown_then_fail(2)) {
            std::cout << "tick " << value << '\n';
        }
    } catch (const std::runtime_error& error) {
        std::cout << "caught: " << error.what() << '\n';
    }

    Scheduler scheduler;
    Task<int> a = worker(scheduler, "A", 3);
    Task<int> b = pipeline(scheduler);
    scheduler.spawn(a.handle());
    scheduler.spawn(b.handle());
    scheduler.run();
    std::cout << "A result " << a.result() << ", pipeline result " << b.result() << '\n';
    return 0;
}
```

## Run it
Run these commands in the lesson folder (Step 1).

**File: terminal (not a saved file), Windows PowerShell, in `$HOME/code101/cpp301/lesson03`**
```powershell
cmake -S . -B build
cmake --build build
.\build\out\coroutines.exe
```
**macOS/Linux** (not run on this OS):
```bash
cmake -S . -B build
cmake --build build
./build/out/coroutines
```
What you see: the configure step ends with `-- Build files have been written to: ...`, the build with a line such as `coroutines.vcxproj -> ...\build\out\coroutines.exe` (typical). Expected output of the program (typical):
```text
count_to(4): 1 2 3 4
fibonacci: 0 1 1 2 3 5 8 13 21 34
letters: c o r o
tick 2
tick 1
caught: countdown finished badly
A step 1
inner step 1
A step 2
inner step 2
A step 3
inner returned 3
A result 6, pipeline result 30
```
Break here if you like. When you come back, read how the last six lines come about.

## How it works
**The three pieces of a coroutine.** A function is a coroutine when its body contains `co_await`, `co_yield` or `co_return`. The compiler then (1) allocates a *coroutine frame* (normally on the heap) that holds the parameters, the local variables and the suspension point; (2) creates a *promise object* in that frame, found through `T::promise_type` where `T` is the return type; (3) returns the object made by the promise's `get_return_object()` to the caller. The caller holds a *handle* (`std::coroutine_handle`) that can `resume()` the coroutine and `destroy()` its frame. The frame is **not** freed automatically when the coroutine finishes if it stopped at `final_suspend`; some owner must call `destroy()`. In this lesson `Generator` and `Task` are those owners (RAII).

**What the compiler does with the keywords.**

| Expression | Rewritten roughly as |
|---|---|
| `co_yield x` | `co_await promise.yield_value(x)` |
| `co_return v;` | `promise.return_value(v); goto final suspend` (`return_void()` when there is no value) |
| `co_await e` | ask the awaiter: `await_ready()`; if false, suspend and call `await_suspend(handle)`; on resume call `await_resume()` and use its result |
| start of the body | `co_await promise.initial_suspend()` |
| end of the body | `co_await promise.final_suspend()` (must be `noexcept`) |
| uncaught exception | `promise.unhandled_exception()`, then final suspend |

**`Generator`.** `initial_suspend` returns `suspend_always`, so nothing runs until the first `begin()`: that makes the generator *lazy*. `begin()` resumes the coroutine, which runs to the first `co_yield`; `yield_value` stores the value in the promise and suspends. `operator*` reads it; `operator++` resumes again. When the body ends, `final_suspend` suspends and `done()` becomes true, which equals `end()`. An exception in the body is caught by `unhandled_exception`, kept as a `std::exception_ptr` and rethrown in the consumer's call (`advance`): that is why the `countdown_then_fail` loop prints two ticks and then `caught: ...`. `fibonacci` is an infinite sequence; the loop takes ten values and `break`s, and the temporary `Generator` is destroyed at the end of the loop, which destroys the suspended frame (its locals are destroyed correctly).

**`Task` and symmetric transfer.** A `Task<int>` is lazy too. `co_await task` (`operator co_await`) returns an `Awaiter`. Its `await_suspend(caller)` stores the caller's handle as the task's *continuation* and *returns the task's own handle*: returning a handle from `await_suspend` tells the compiler "suspend me, then resume that other coroutine right now", without growing the stack (*symmetric transfer*). When the task ends, `FinalAwaiter::await_suspend` returns the continuation, so the caller continues; a top-level task has no continuation and returns `std::noop_coroutine()`, which does nothing and returns control to whoever called `resume()`. `await_resume` returns the value or rethrows the stored exception.

**The schedule, step by step.** The queue starts as `[A, pipeline]`.

| Step | Resumed | What it does | Queue afterwards |
|---|---|---|---|
| 1 | A | prints `A step 1`, yields | `[pipeline, A]` |
| 2 | pipeline | creates `inner`, awaits it, so `inner` runs at once: prints `inner step 1`, yields | `[A, inner]` |
| 3 | A | `A step 2`, yields | `[inner, A]` |
| 4 | inner | `inner step 2`, yields | `[A, inner]` |
| 5 | A | `A step 3`, yields | `[inner, A]` |
| 6 | inner | loop ends, returns 3; final awaiter resumes `pipeline`, which prints `inner returned 3` and finishes with 30 | `[A]` |
| 7 | A | loop ends, returns 6 | `[]` |

The lines come out exactly as in the expected output. Because the scheduler only gets control when a coroutine suspends, **there is no data race**: everything runs on one thread. That is also why a coroutine that never yields blocks all the others.

**Lifetime rules (the part that bites).**
- *Reference and pointer parameters are copied as references.* `Generator<char> letters(const std::string& text)` would keep a reference to the caller's string; `letters(std::string{"temp"})` then reads freed memory the second time it is resumed. The program takes `std::string text` **by value**, because the frame copies or moves by-value parameters. `worker` takes `Scheduler&` on purpose: the scheduler outlives all tasks.
- *Lambda coroutines and captures.* A lambda's captures live in the lambda object, not in the coroutine frame. If the lambda is a temporary, the frame points at a destroyed object. Capture nothing, or pass what you need as parameters.
- *Temporaries in a `co_await` expression* live until the end of the full expression, which is across the suspension, so `co_await worker(...)` is safe: the child `Task` object is destroyed after `await_resume`.
- *Never `resume()` a destroyed or finished coroutine*, and never destroy one that another party will still resume (for example a handle stored in the scheduler queue).
- *Do not hold a lock across `co_await`* (the coroutine may resume on another thread with a thread-owning lock such as `std::mutex`, which must be unlocked by the thread that locked it).
- *Allocation:* the frame is allocated even if you never suspend. Compilers may remove it (heap allocation elision) when the lifetime is nested in the caller, but the standard does not require it; check with a measurement before you use coroutines in a hot loop.

**What is in the standard library.** C++20 gave the language support and `std::coroutine_handle`, `suspend_always`, `suspend_never`, `noop_coroutine`. C++23 added `std::generator<T>` (header `<generator>`, feature macro `__cpp_lib_generator`): a ready-made generator that also handles recursion with `co_yield std::ranges::elements_of(...)`. According to cppreference's C++23 compiler support table it is available in GCC 14 and MSVC 19.43 (Visual Studio 2022 17.13) with `/std:c++latest`; no Clang or libc++ version was listed when this lesson was written, so check the table for your compiler. There is no standard `Task` or scheduler yet (C++26 adds `std::execution`, a different sender/receiver model). For real asynchronous work use a library (for example Boost.Asio's `awaitable`, cppcoro or libunifex, or your platform's executor), not a hand-written scheduler.

For comparison, the C++23 form of the first generator, shown here only as text and **not part of the pack and not run**:
```cpp
#include <generator>

std::generator<int> count_to(int last) {
    for (int i = 1; i <= last; ++i) {
        co_yield i;
    }
}
```

```mermaid
flowchart LR
    C["caller"] -->|"call"| F["frame allocated, promise created"]
    F --> I{"initial_suspend"}
    I -->|"suspend_always: lazy"| H["handle returned to the caller"]
    H -->|"resume"| B["body runs to co_yield or co_await"]
    B -->|"suspend"| H
    B -->|"end of body"| Z["final_suspend, then destroy by the owner"]
```

### Decision record (ADR-03): hand-written generator and task types in a lesson, a library in production
- **Context:** the team wants asynchronous code that reads like straight-line code.
- **Decision:** write the small types here to understand the mechanism; in production use `std::generator` where the compiler supports it, and a maintained library for tasks and executors. Treat "coroutine in a public header" as an API decision (lifetime of parameters is part of the contract).
- **Consequences:** fewer subtle bugs in promise types; dependence on a library's lifetime and threading rules; a team-wide rule "by-value parameters or documented long-lived references".

### When not to use coroutines
- When a plain loop, a callback or an algorithm is just as clear: a coroutine adds a frame and a suspension point you must reason about.
- When you cannot control lifetimes of what the coroutine references.
- When per-call allocation matters and you have not measured that elision works on your compiler.
- When a debugger or crash dump must show a normal call stack: suspended coroutines are heap objects, and tools show them differently.

### Failure modes to review
- Dangling reference parameters and dangling captures (above).
- A `Task` destroyed while suspended in a queue (use-after-free on the next `resume`), or one that is never resumed (leaked work).
- Exceptions: forgetting `unhandled_exception` stores them; the consumer must rethrow, or the error is silently lost. With `std::terminate` as the default in some designs, a throw in an unobserved task ends the program.
- Stack overflow from a long chain of `co_await`s that resume each other recursively; symmetric transfer (returning a handle from `await_suspend`) prevents it, `handle.resume()` inside `await_suspend` does not.
- Blocking calls inside a coroutine stall the whole scheduler.
- Resuming on a different thread than expected; thread-local state and locks.

### Measurements to take
- Allocation count and frame size: count `operator new` calls (lesson 06 shows a counting resource) while running the coroutine in a loop, once without and once with optimisations, and check whether the allocation disappears.
- Cost per suspension: a benchmark that resumes a trivial coroutine N times against a callback or function pointer doing the same work. No numbers are quoted here because they depend on the compiler and the optimiser.
- Tail latency in a scheduler: record the longest time any coroutine runs between suspensions.

## Try it
All three rungs use a second folder, `try03`, next to `lesson03`. Create it, copy `coro.hpp` from `lesson03` into it (the file is the same), and save the `CMakeLists.txt` and `main.cpp` of Rung 1 in it (type them from this page; the same files are in the course repository under `exercise/starter/`).

**File: terminal (not a saved file), Windows PowerShell**
```powershell
New-Item -ItemType Directory -Force -Path "$HOME/code101/cpp301/try03" | Out-Null
Copy-Item "$HOME/code101/cpp301/lesson03/coro.hpp" "$HOME/code101/cpp301/try03/coro.hpp"
Set-Location "$HOME/code101/cpp301/try03"
```

**File: terminal (not a saved file), macOS/Linux**
```bash
mkdir -p "$HOME/code101/cpp301/try03"
cp "$HOME/code101/cpp301/lesson03/coro.hpp" "$HOME/code101/cpp301/try03/coro.hpp"
cd "$HOME/code101/cpp301/try03"
```
The folder must directly contain `CMakeLists.txt`, `main.cpp` and `coro.hpp`.

### Rung 1. Guided practice
Write `multiples(step, count)`, a lazy generator that yields `step`, `2 * step`, ... for `count` values.

**File: `try03/CMakeLists.txt`**
```cmake
cmake_minimum_required(VERSION 3.28)
project(multiples LANGUAGES CXX)

# Put the finished program in build/out on every system.
set(CMAKE_RUNTIME_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/$<1:out>")

add_executable(multiples main.cpp coro.hpp)
target_compile_features(multiples PRIVATE cxx_std_20)
set_target_properties(multiples PROPERTIES CXX_EXTENSIONS OFF)

if(MSVC)
  target_compile_options(multiples PRIVATE /W4 /permissive-)
else()
  target_compile_options(multiples PRIVATE -Wall -Wextra -Wpedantic)
endif()

# GCC 10 needs this flag; newer GCC accepts it too.
if(CMAKE_CXX_COMPILER_ID STREQUAL "GNU")
  target_compile_options(multiples PRIVATE -fcoroutines)
endif()
```

**File: `try03/main.cpp` (starter)**
```cpp
#include <iostream>

#include "coro.hpp"

// Goal: yield step, 2 * step, 3 * step ... (count values in total), lazily, with co_yield.
Generator<int> multiples(int step, int count) {
    // TODO: replace these lines with a loop that yields each multiple.
    (void)step;
    (void)count;
    co_return;
}

int main() {
    std::cout << "multiples(3, 4):";
    for (const int value : multiples(3, 4)) {
        std::cout << ' ' << value;
    }
    std::cout << '\n';
    return 0;
}
```
The untouched starter prints `multiples(3, 4):` and nothing after it. Target output:
```text
multiples(3, 4): 3 6 9 12
```
Build and run in `try03` (first with the untouched starter, then after you replace the TODO and save):

**File: terminal (not a saved file), Windows PowerShell, in `$HOME/code101/cpp301/try03`**
```powershell
cmake -S . -B build
cmake --build build
.\build\out\multiples.exe
```
**macOS/Linux** (not run on this OS): the same two `cmake` lines, then `./build/out/multiples`.

### Rung 2. Change the behaviour
Write `Generator<int> take(Generator<int> source, int limit)` in `try03/main.cpp` (or in a copy of the finished `lesson03` program) that yields at most `limit` values of another generator, and use it to print the first 5 values of `fibonacci()` (change the type of `fibonacci` to `Generator<int>` for this experiment). Rebuild with `cmake --build build` in that folder and run the program as above. Why is it correct that `take` receives its argument by value, and what would be wrong with `Generator<int>& source`?

### Rung 3. Stretch (optional)
Add an awaiter `Scheduler::sleep_for_turns(int turns)` that suspends a task for the given number of scheduler rounds instead of one. Describe how you would test it deterministically, and what has to change if tasks must resume on a different thread.

<details><summary>Solution for Rung 1</summary>

A `for` loop with `co_yield` inside is the whole function. The frame keeps `step` and `count` because they are by-value parameters.

**File: `exercise/solution/main.cpp`**
```cpp
#include <iostream>

#include "coro.hpp"

// Goal: yield step, 2 * step, 3 * step ... (count values in total), lazily, with co_yield.
Generator<int> multiples(int step, int count) {
    for (int i = 1; i <= count; ++i) {
        co_yield step * i;
    }
}

int main() {
    std::cout << "multiples(3, 4):";
    for (const int value : multiples(3, 4)) {
        std::cout << ' ' << value;
    }
    std::cout << '\n';
    return 0;
}
```
`CMakeLists.txt` and `coro.hpp` are identical to the starter's. Rung 2 hint: by value moves the generator into the new frame, so the new coroutine owns it and the source cannot be destroyed while `take` is suspended.
</details>

## Check yourself
1. What makes a function a coroutine, and where does its local data live?
   <details><summary>Answer</summary>The presence of <code>co_await</code>, <code>co_yield</code> or <code>co_return</code> in its body. The parameters and locals live in a coroutine frame, normally on the heap, that survives suspension.</details>
2. Predict: what is the first line printed by the scheduler part, and why not `inner step 1`?
   <details><summary>Answer</summary><code>A step 1</code>: <code>A</code> is first in the queue. <code>inner</code> only starts when <code>pipeline</code> awaits it, which happens in the second step.</details>
3. Why is `letters(const std::string&)` a bug when called with a temporary?
   <details><summary>Answer</summary>The frame stores the reference, not a copy; the temporary is destroyed at the end of the call expression, so later resumes read freed memory.</details>
4. What does returning a handle from `await_suspend` do?
   <details><summary>Answer</summary>It suspends the current coroutine and immediately resumes the returned one without a nested call (symmetric transfer), so chains of awaits do not grow the stack.</details>
5. Which standard coroutine facilities exist in C++23, and which does not exist yet?
   <details><summary>Answer</summary><code>std::generator</code> exists (compiler support varies); there is no standard task type or scheduler for general asynchronous work.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| Typical message: "unable to find the promise type for this coroutine" (Clang) or "'promise_type' is not a member of 'std::coroutine_traits<...>'" (GCC) | The return type has no nested `promise_type`, or `<coroutine>` is not included | Include `<coroutine>` and use `Generator<T>` / `Task<T>` as the return type |
| Typical message: "coroutines require -fcoroutines" or "use of 'co_await' requires ... /std:c++20" | The compiler was not told to compile coroutines | Use `cxx_std_20` through CMake as in this lesson (GCC adds `-fcoroutines`); on MSVC use `/std:c++20` or newer |
| Typical message: "the coroutine return type has no member 'return_void'/'return_value'" | A coroutine ends without `co_return value;` but the promise has `return_value` only | For `Task<T>` end every path with `co_return value;` |
| Crash or garbage text from `letters` | A reference parameter or captured reference outlived its owner | Take parameters by value |
| The program exits without printing the scheduler lines | The tasks were never `spawn`ed, or `run()` was not called | Check the two `spawn` calls and `scheduler.run()` |
| Output `multiples(3, 4):` with nothing after it | You ran the unfinished starter | Complete the TODO and rebuild |
| `cmake` cannot find `CMakeLists.txt` | The terminal is in the wrong folder | `Set-Location "$HOME/code101/cpp301/lesson03"` (or `cd`) |

## Best practice
Treat every reference or pointer that enters a coroutine as a lifetime contract: pass by value unless the referent provably outlives the coroutine, and never write a coroutine lambda with captures. Source: [C++ Core Guidelines, CP.51, CP.52 and CP.53](https://isocpp.github.io/CppCoreGuidelines/CppCoreGuidelines#cp51-do-not-use-capturing-lambdas-that-are-coroutines) (coroutine lambdas, locks across suspension, reference parameters); reference: [cppreference: coroutines](https://en.cppreference.com/w/cpp/language/coroutines).

## Going further
- [cppreference: `std::generator`](https://en.cppreference.com/w/cpp/coroutine/generator) and the [coroutine library](https://en.cppreference.com/w/cpp/coroutine).
- The deeper explanation of promise and awaiter customisation points in the [C++ draft, [dcl.fct.def.coroutine]](https://eel.is/c++draft/dcl.fct.def.coroutine).
- The capstone does concurrency with `std::jthread` and a UI queue, not coroutines: [desktop-cpp phase 4](../../../../capstones/desktop-cpp/tutorials/phase-4-screens/04-screens-threading-state.md). Lesson 04 builds the same ideas from threads.

## Summary
- You explained frame, promise, handle and awaiter and what each keyword becomes.
- You wrote a lazy generator and a task with symmetric transfer and traced a schedule by hand.
- You fixed the lifetime traps: by-value parameters, no capturing coroutine lambdas, no locks across suspension.
- You stated what the standard library provides and what you must bring yourself.

## Next lesson
[04. Threads, stop tokens and synchronisation](../phase-2-concurrency-and-performance/04-threads-and-synchronisation.md): run work on real threads with `std::jthread`, cancel it cooperatively, and guard shared data with mutexes and condition variables.
