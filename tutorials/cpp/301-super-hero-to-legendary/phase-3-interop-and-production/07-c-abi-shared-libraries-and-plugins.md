---
track: cpp
level: 301
phase: 3
phase_name: interop-and-production
lesson: "07"
title: "The C ABI, shared libraries and plugins"
time: 110 min (two sittings, break after Run it)
prerequisites: [cpp-201-05, cpp-301-04, c-201-04]
versions: { cmake: "3.28 or newer", cxx: "C++20", python: "3.8 or newer, 64-bit (for the ctypes part)" }
verified: 2026-12-06 on Windows 11, MSVC 19.52, CMake 4.3.1 (run by the maintainer)
source: source/cpp/301-super-hero-to-legendary/phase-3-interop-and-production/07-c-abi-shared-libraries-and-plugins/
assets: []
---

# 07. The C ABI, shared libraries and plugins


## What you will be able to do
By the end of this lesson you will be able to:
- explain the difference between an API and an ABI, and why C++ has no stable ABI between compilers;
- design a C interface in front of C++ code (opaque handle, status codes, caller-supplied buffers, no exception crossing, no foreign allocations) and export only that interface;
- load a shared library at run time on Windows and on POSIX systems, check its version and unload it safely;
- call the same library from Python with `ctypes`, and state the security limits of in-process plugins.

## Recap
1. From C 201 lesson 04: what is an opaque type, and why does a C library use one?
   <details><summary>Answer</summary>A type whose definition is hidden from callers (<code>typedef struct counter counter;</code>); the library can change the layout without breaking callers.</details>
2. From lesson 04: what happens if an exception leaves a thread function?
   <details><summary>Answer</summary><code>std::terminate</code>. The same idea applies at a C boundary: an exception that reaches a caller that knows nothing about exceptions is undefined behaviour or a crash.</details>
3. From C++ 201 lesson 05: who must free memory, the code that allocated it or the caller?
   <details><summary>Answer</summary>The owner, normally the code that allocated it with its own allocator. Across a library boundary the safest rule is: whoever creates an object also destroys it.</details>

## Why it matters
Two companies agree on a plug socket: its pin layout is a contract that outlives any one appliance. A library boundary is the same: other programs (written in Python, C#, Rust or an older C++ compiler) will be compiled against your binary, and you cannot rebuild them. The *source-level* contract is the API; the *binary-level* contract is the ABI: calling convention, type layout, symbol names, who frees what, how errors travel. C has a simple, stable ABI on every platform. C++ does not: name mangling, the layout of `std::string`, exceptions and virtual tables all depend on the compiler, its version and its flags. So the practical rule for anything that crosses a binary boundary is: **a C interface in front, C++ behind**. This lesson builds one and then loads it as a plugin.

## What you will build
A shared library `wordstat` (a word counter written in C++20) behind a pure C header, a host program `host` that loads the library at run time with `LoadLibraryExW` (Windows) or `dlopen` (Linux, macOS), checks the library's ABI version and calls it, and a Python script that uses the same library through `ctypes`. The host prints eight lines, the script three.

## Before you start
- **Folder:** `$HOME/code101/cpp301/lesson07` (Step 1 creates it, with the subfolders `include`, `src`, `host` and `python`).
- **Lessons first (recommended):** C++ 201 lessons 05 and 06, lesson 04 of this level, and the C track lesson [04. Modules and opaque types](../../../c/201-hero-to-super-hero/phase-2-safety-and-tools/04-modules-and-opaque-types.md).
- **Time:** 110 minutes, in two sittings. Break after "Run it".
- **Tools.** The compiler and CMake are the ones of [lesson 01](../phase-1-advanced-language/01-compile-time-programming.md#before-you-start). **New in this lesson: Python** (only for Step 6), and the symbol viewers `dumpbin` (Windows) and `nm` (Linux, macOS). Check everything:

| Tool | Version this lesson uses | Why | Install if missing | Check | Expected result |
|---|---|---|---|---|---|
| C++20 compiler | Course machine: MSVC 19.52 (64-bit). Minimum: Visual Studio 2022, GCC 11, Clang 14 | Builds the library and the host | See lesson 01 | Windows: **Developer PowerShell for VS**, then `cl`; Linux: `g++ --version`; macOS: `clang++ --version` | Windows: `Microsoft (R) C/C++ Optimizing Compiler Version 19.xx ... for x64`; Linux: GCC major version 11 or higher |
| CMake | Course machine: 4.3.1. Minimum: 3.28 | Builds the library and the host | See lesson 01 | `cmake --version` | `cmake version 3.28.x` or higher |
| Python | 3.8 or newer, **64-bit** (the course machine has 3.15.2; Python 3.12 or newer from [Python 101 lesson 01](../../../python/101-zero-to-hero/phase-1-foundations/01-hello-python.md) is fine). Same bitness as the library | Runs `use_wordstat.py` (module `ctypes` is part of Python) | Windows: `winget install --id Python.PythonInstallManager -e`; macOS: `brew install python`; Linux: `sudo apt install python3` | Windows: `python --version` and `python -c "import struct; print(struct.calcsize('P') * 8)"`; macOS/Linux: `python3 --version` and `python3 -c "import struct; print(struct.calcsize('P') * 8)"` | `Python 3.x.y` (x at least 8), then `64` |
| `dumpbin` (Windows) | installed with the C++ workload of Visual Studio or Build Tools | Lists what a DLL exports | See lesson 01 | In **Developer PowerShell for VS**: `dumpbin /?` | A usage text starting `Microsoft (R) COFF/PE Dumper` |
| `nm` (Linux, macOS) | the version of binutils (Linux) or the Xcode command line tools (macOS) | Lists what a `.so` or `.dylib` exports | Linux: `sudo apt install build-essential`; macOS: `xcode-select --install` | `nm --version` | A first line such as `GNU nm (...) 2.x` (macOS: an `LLVM version` line) |
| `abidiff` from libabigail (Linux, optional, only named in "Measurements to take") | the version of your distribution's package | Compares two library builds for ABI changes | Ubuntu: `sudo apt install abigail-tools` | `abidiff --version` | `abidiff: ...` followed by a version number |

  If `python` opens the Microsoft Store or is not found on Windows, follow the Windows notes of Python 101 lesson 01 (turn off the App execution alias); `py` is the launcher that the Python install manager adds, and `py python\use_wordstat.py ...` works in place of `python ...`. Linux and macOS commands are shown and marked "not run on this OS".
- **Source pack (optional):** every file is shown in full in this lesson. The finished code, the exercise starter and the solution are in the course repository https://github.com/Uee03/Code101 under `source/cpp/301-super-hero-to-legendary/phase-3-interop-and-production/07-c-abi-shared-libraries-and-plugins/` (on that page choose **Code, Download ZIP**, or run `git clone https://github.com/Uee03/Code101.git`).

## Steps

### Step 1. Create the folders
**File: terminal (not a saved file), Windows PowerShell**
```powershell
New-Item -ItemType Directory -Force -Path "$HOME/code101/cpp301/lesson07/include", "$HOME/code101/cpp301/lesson07/src", "$HOME/code101/cpp301/lesson07/host", "$HOME/code101/cpp301/lesson07/python" | Out-Null
Set-Location "$HOME/code101/cpp301/lesson07"
```

**File: terminal (not a saved file), macOS/Linux**
```bash
mkdir -p "$HOME/code101/cpp301/lesson07/include" "$HOME/code101/cpp301/lesson07/src" "$HOME/code101/cpp301/lesson07/host" "$HOME/code101/cpp301/lesson07/python"
cd "$HOME/code101/cpp301/lesson07"
```
Open only the `lesson07` folder in VS Code (**File > Open Folder...**). What you see: no output; `Get-Location` (PowerShell) or `pwd` prints a path ending in `cpp301/lesson07`.

### Step 2. The build recipe
Create a file `CMakeLists.txt` directly in `lesson07`, paste the content below and save it.
**File: `CMakeLists.txt`**
```cmake
cmake_minimum_required(VERSION 3.28)
project(wordstat_demo LANGUAGES CXX)

# Put the program and the library in build/out on every system.
set(CMAKE_RUNTIME_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/$<1:out>")
set(CMAKE_LIBRARY_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/$<1:out>")
set(CMAKE_CXX_EXTENSIONS OFF)

add_library(project_options INTERFACE)
target_compile_features(project_options INTERFACE cxx_std_20)
if(MSVC)
  target_compile_options(project_options INTERFACE /W4 /permissive-)
else()
  target_compile_options(project_options INTERFACE -Wall -Wextra -Wpedantic)
endif()

# The library: only functions marked WORDSTAT_API leave it.
add_library(wordstat SHARED src/wordstat.cpp)
target_include_directories(wordstat PUBLIC include)
target_compile_definitions(wordstat PRIVATE WORDSTAT_BUILDING)
target_link_libraries(wordstat PRIVATE project_options)
set_target_properties(wordstat PROPERTIES CXX_VISIBILITY_PRESET hidden VISIBILITY_INLINES_HIDDEN ON)

# The host does not link the library: it loads it at run time.
add_executable(host host/host.cpp)
target_include_directories(host PRIVATE include)
target_link_libraries(host PRIVATE project_options ${CMAKE_DL_LIBS})
add_dependencies(host wordstat)
```
What is new: `add_library(wordstat SHARED ...)` builds a DLL (Windows), `.so` (Linux) or `.dylib` (macOS). `CMAKE_LIBRARY_OUTPUT_DIRECTORY` sends the `.so` and `.dylib` to the same folder as the program (on Windows a DLL counts as a "runtime" output). `WORDSTAT_BUILDING` is defined only when compiling the library, to switch the export macro to `dllexport`. `CXX_VISIBILITY_PRESET hidden` compiles with `-fvisibility=hidden` on GCC and Clang, so that **nothing** is exported unless marked: this keeps the interface small and the symbol table clean (MSVC already exports nothing unless marked). `CMAKE_DL_LIBS` is `dl` on older Linux systems and empty elsewhere. `add_dependencies(host wordstat)` builds the library first although the host does not link to it.

### Step 3. The C header: the contract
This is the only file a caller needs. It is valid C and C++. Create it as `include/wordstat.h` (the `include` folder of Step 1).

**Predict before you run:** the header has no `std::string`, no class and no exception, yet the library counts words with an `std::unordered_map<std::string, ...>`. Where does the C++ hide, and what would break if the header exposed it?

**File: `include/wordstat.h`**
```c
#ifndef WORDSTAT_H
#define WORDSTAT_H

#include <stddef.h>
#include <stdint.h>

/* dllexport while the library is built, dllimport for programs that link it, visibility on other systems. */
#if defined(_WIN32)
#if defined(WORDSTAT_BUILDING)
#define WORDSTAT_API __declspec(dllexport)
#else
#define WORDSTAT_API __declspec(dllimport)
#endif
#else
#define WORDSTAT_API __attribute__((visibility("default")))
#endif

#ifdef __cplusplus
extern "C" {
#endif

/* Raised only when an existing function changes in a way that breaks callers. Added functions keep it. */
#define WORDSTAT_ABI_VERSION 1u

/* Opaque: callers only ever hold a pointer; the layout can change freely. */
typedef struct wordstat_counter wordstat_counter;

typedef enum wordstat_status {
    WORDSTAT_OK = 0,
    WORDSTAT_INVALID_ARGUMENT = 1,
    WORDSTAT_OUT_OF_MEMORY = 2,
    WORDSTAT_INTERNAL_ERROR = 3,
    WORDSTAT_BUFFER_TOO_SMALL = 4,
    WORDSTAT_EMPTY = 5
} wordstat_status;

WORDSTAT_API uint32_t wordstat_abi_version(void);
WORDSTAT_API const char* wordstat_status_text(wordstat_status status);

/* The library creates and destroys its own objects, so every allocation is freed by the code that made it. */
WORDSTAT_API wordstat_status wordstat_create(wordstat_counter** out_counter);
WORDSTAT_API void wordstat_destroy(wordstat_counter* counter);

/* Text is a pointer and a length (not necessarily zero-terminated). Words are runs of ASCII letters. */
WORDSTAT_API wordstat_status wordstat_add_text(wordstat_counter* counter, const char* text, size_t length);
WORDSTAT_API wordstat_status wordstat_count(const wordstat_counter* counter, const char* word, size_t length,
                                            uint64_t* out_count);
WORDSTAT_API uint64_t wordstat_total_words(const wordstat_counter* counter);

/* The caller supplies the buffer; the word is copied with its terminating zero. */
WORDSTAT_API wordstat_status wordstat_most_common(const wordstat_counter* counter, char* buffer, size_t capacity,
                                                  uint64_t* out_count);

#ifdef __cplusplus
}
#endif

#endif
```
Read it as a checklist of the rules of a C boundary:
- **`extern "C"`** (only when a C++ compiler reads the header) gives the functions C linkage: the symbol is exactly `wordstat_create`, with no mangling and no overloading. That is why every name carries the prefix `wordstat_`: C has one global namespace.
- **Only C types** cross: fixed-width integers (`uint32_t`, `uint64_t`, not `long`, whose size differs between Windows and Linux), `size_t`, pointers, an `enum` and an opaque struct. No `bool` (its size is not guaranteed in older C), no `std::` types, no references, no default arguments, no templates.
- **Opaque handle:** `wordstat_counter` is declared but never defined here; callers can only pass pointers around, and the library may change the layout in every release.
- **Errors are values.** Every function that can fail returns `wordstat_status`; there is also a function that turns a status into text. No exception may cross.
- **Memory:** `create` and `destroy` come as a pair and live in the library, so the allocator that frees is the allocator that allocated (a DLL and its host can link different C runtimes). The caller supplies the buffer for the one output string.
- **Strings are a pointer and a length**, so no zero terminator is assumed and no scan is needed.
- **Versioning:** `WORDSTAT_ABI_VERSION` is a single number that changes only when an existing function changes meaning. Adding functions does not change it: a caller that needs a new function looks it up by name and copes with its absence.
- **Export macro:** `__declspec(dllexport)` and `__declspec(dllimport)` on Windows, `visibility("default")` elsewhere, selected by `WORDSTAT_BUILDING`.

### Step 4. The implementation: C++ behind the wall
Create the file `src/wordstat.cpp` (the `src` folder of Step 1), paste the content below and save it.

**File: `src/wordstat.cpp`**
```cpp
#include "wordstat.h"

#include <cstddef>
#include <cstdint>
#include <cstring>
#include <new>
#include <string>
#include <unordered_map>

struct wordstat_counter {
    std::unordered_map<std::string, std::uint64_t> counts;
    std::uint64_t total = 0;
};

namespace {

// Every exported function runs its body here, so no C++ exception can cross the C boundary.
template <class Body>
wordstat_status guarded(Body&& body) noexcept {
    try {
        return body();
    } catch (const std::bad_alloc&) {
        return WORDSTAT_OUT_OF_MEMORY;
    } catch (...) {
        return WORDSTAT_INTERNAL_ERROR;
    }
}

bool is_letter(unsigned char ch) {
    return (ch >= 'a' && ch <= 'z') || (ch >= 'A' && ch <= 'Z');
}

char to_lower(unsigned char ch) {
    return static_cast<char>(ch >= 'A' && ch <= 'Z' ? ch + ('a' - 'A') : ch);
}

}  // namespace

std::uint32_t wordstat_abi_version() {
    return WORDSTAT_ABI_VERSION;
}

const char* wordstat_status_text(wordstat_status status) {
    switch (status) {
        case WORDSTAT_OK:
            return "ok";
        case WORDSTAT_INVALID_ARGUMENT:
            return "invalid argument";
        case WORDSTAT_OUT_OF_MEMORY:
            return "out of memory";
        case WORDSTAT_INTERNAL_ERROR:
            return "internal error";
        case WORDSTAT_BUFFER_TOO_SMALL:
            return "buffer too small";
        case WORDSTAT_EMPTY:
            return "no words counted yet";
    }
    return "unknown status";
}

wordstat_status wordstat_create(wordstat_counter** out_counter) {
    if (out_counter == nullptr) {
        return WORDSTAT_INVALID_ARGUMENT;
    }
    *out_counter = nullptr;
    return guarded([&] {
        *out_counter = new wordstat_counter{};
        return WORDSTAT_OK;
    });
}

void wordstat_destroy(wordstat_counter* counter) {
    delete counter;
}

wordstat_status wordstat_add_text(wordstat_counter* counter, const char* text, std::size_t length) {
    if (counter == nullptr || (text == nullptr && length != 0)) {
        return WORDSTAT_INVALID_ARGUMENT;
    }
    return guarded([&] {
        std::string word;
        const auto finish_word = [&] {
            if (!word.empty()) {
                ++counter->counts[word];
                ++counter->total;
                word.clear();
            }
        };
        for (std::size_t i = 0; i < length; ++i) {
            const auto ch = static_cast<unsigned char>(text[i]);
            if (is_letter(ch)) {
                word.push_back(to_lower(ch));
            } else {
                finish_word();
            }
        }
        finish_word();
        return WORDSTAT_OK;
    });
}

wordstat_status wordstat_count(const wordstat_counter* counter, const char* word, std::size_t length,
                               std::uint64_t* out_count) {
    if (counter == nullptr || out_count == nullptr || (word == nullptr && length != 0)) {
        return WORDSTAT_INVALID_ARGUMENT;
    }
    return guarded([&] {
        std::string key;
        key.reserve(length);
        for (std::size_t i = 0; i < length; ++i) {
            key.push_back(to_lower(static_cast<unsigned char>(word[i])));
        }
        const auto found = counter->counts.find(key);
        *out_count = found == counter->counts.end() ? std::uint64_t{0} : found->second;
        return WORDSTAT_OK;
    });
}

std::uint64_t wordstat_total_words(const wordstat_counter* counter) {
    return counter == nullptr ? std::uint64_t{0} : counter->total;
}

wordstat_status wordstat_most_common(const wordstat_counter* counter, char* buffer, std::size_t capacity,
                                     std::uint64_t* out_count) {
    if (counter == nullptr || buffer == nullptr || capacity == 0 || out_count == nullptr) {
        return WORDSTAT_INVALID_ARGUMENT;
    }
    return guarded([&] {
        const std::string* best = nullptr;
        std::uint64_t best_count = 0;
        for (const auto& entry : counter->counts) {
            const bool better = best == nullptr || entry.second > best_count ||
                                (entry.second == best_count && entry.first < *best);
            if (better) {
                best = &entry.first;
                best_count = entry.second;
            }
        }
        if (best == nullptr) {
            return WORDSTAT_EMPTY;
        }
        if (best->size() + 1 > capacity) {
            return WORDSTAT_BUFFER_TOO_SMALL;
        }
        std::memcpy(buffer, best->c_str(), best->size() + 1);
        *out_count = best_count;
        return WORDSTAT_OK;
    });
}
```
How it works, in the order of the file:
- `struct wordstat_counter` is the *definition* of the opaque type, visible only here. It uses `std::unordered_map` freely.
- `guarded` is the **exception firewall**: it runs the body and turns `std::bad_alloc` into `WORDSTAT_OUT_OF_MEMORY` and everything else into `WORDSTAT_INTERNAL_ERROR`. It is `noexcept`, so nothing can escape. Every function that allocates goes through it.
- The definitions have no `extern "C"` and no export macro: the declarations in the header already gave them C linkage and export, and a later definition inherits both.
- Arguments are validated first (null pointers, a null text with a non-zero length) and answered with a status, never with a crash. The library trusts nothing it receives.
- `wordstat_most_common` breaks ties alphabetically so that the answer does not depend on the hash table's order; the `memcpy` copies the word plus its terminating zero only after checking that it fits.
- `wordstat_destroy(nullptr)` is allowed (`delete nullptr` does nothing), like `free(NULL)`.
- The basic exception guarantee: if `wordstat_add_text` runs out of memory in the middle, words counted so far stay counted. The header does not promise more.

### Step 5. The host: loading the library at run time
Create the file `host/host.cpp` (the `host` folder of Step 1), paste the content below and save it.

**File: `host/host.cpp`**
```cpp
#include "wordstat.h"

#include <array>
#include <cstddef>
#include <cstdint>
#include <filesystem>
#include <iostream>
#include <memory>
#include <stdexcept>
#include <string>
#include <string_view>

#if defined(_WIN32)
#define WIN32_LEAN_AND_MEAN
#define NOMINMAX
#include <windows.h>
#else
#include <dlfcn.h>
#endif

// Owns one loaded shared library. Windows: LoadLibraryExW. Linux and macOS: dlopen.
class Library {
public:
    explicit Library(const std::filesystem::path& file) {
#if defined(_WIN32)
        // The path is absolute and only the default system folders and the library's own folder are searched.
        handle_ = ::LoadLibraryExW(file.c_str(), nullptr,
                                   LOAD_LIBRARY_SEARCH_DEFAULT_DIRS | LOAD_LIBRARY_SEARCH_DLL_LOAD_DIR);
        if (handle_ == nullptr) {
            throw std::runtime_error("LoadLibraryExW failed with Windows error " + std::to_string(::GetLastError()));
        }
#else
        handle_ = ::dlopen(file.c_str(), RTLD_NOW | RTLD_LOCAL);
        if (handle_ == nullptr) {
            throw std::runtime_error(std::string{"dlopen failed: "} + ::dlerror());
        }
#endif
    }

    Library(const Library&) = delete;
    Library& operator=(const Library&) = delete;

    ~Library() {
#if defined(_WIN32)
        ::FreeLibrary(handle_);
#else
        ::dlclose(handle_);
#endif
    }

    template <class Function>
    Function symbol(const char* name) const {
#if defined(_WIN32)
        const auto address = ::GetProcAddress(handle_, name);
#else
        const auto address = ::dlsym(handle_, name);
#endif
        if (address == nullptr) {
            throw std::runtime_error(std::string{"missing symbol: "} + name);
        }
        return reinterpret_cast<Function>(address);
    }

private:
#if defined(_WIN32)
    HMODULE handle_ = nullptr;
#else
    void* handle_ = nullptr;
#endif
};

// The functions of the library, resolved by name at run time.
struct Api {
    std::uint32_t (*abi_version)();
    const char* (*status_text)(wordstat_status);
    wordstat_status (*create)(wordstat_counter**);
    void (*destroy)(wordstat_counter*);
    wordstat_status (*add_text)(wordstat_counter*, const char*, std::size_t);
    wordstat_status (*count)(const wordstat_counter*, const char*, std::size_t, std::uint64_t*);
    std::uint64_t (*total_words)(const wordstat_counter*);
    wordstat_status (*most_common)(const wordstat_counter*, char*, std::size_t, std::uint64_t*);
};

Api load_api(const Library& library) {
    return Api{
        library.symbol<decltype(Api::abi_version)>("wordstat_abi_version"),
        library.symbol<decltype(Api::status_text)>("wordstat_status_text"),
        library.symbol<decltype(Api::create)>("wordstat_create"),
        library.symbol<decltype(Api::destroy)>("wordstat_destroy"),
        library.symbol<decltype(Api::add_text)>("wordstat_add_text"),
        library.symbol<decltype(Api::count)>("wordstat_count"),
        library.symbol<decltype(Api::total_words)>("wordstat_total_words"),
        library.symbol<decltype(Api::most_common)>("wordstat_most_common"),
    };
}

struct CounterDeleter {
    void (*destroy)(wordstat_counter*);
    void operator()(wordstat_counter* counter) const noexcept { destroy(counter); }
};
using CounterPtr = std::unique_ptr<wordstat_counter, CounterDeleter>;

void check(const Api& api, wordstat_status status) {
    if (status != WORDSTAT_OK) {
        throw std::runtime_error(std::string{"wordstat: "} + api.status_text(status));
    }
}

int main(int argc, char** argv) {
    if (argc != 2) {
        std::cerr << "usage: host <path of the wordstat library>\n";
        return 2;
    }
    try {
        // The library is declared first, so it is unloaded last: after every object it created is destroyed.
        const Library library{std::filesystem::absolute(argv[1])};
        const Api api = load_api(library);
        if (api.abi_version() != WORDSTAT_ABI_VERSION) {
            std::cerr << "incompatible library: ABI version " << api.abi_version() << ", expected "
                      << WORDSTAT_ABI_VERSION << '\n';
            return 3;
        }
        std::cout << "library ABI version: " << api.abi_version() << '\n';

        wordstat_counter* raw = nullptr;
        check(api, api.create(&raw));
        const CounterPtr counter{raw, CounterDeleter{api.destroy}};

        const std::string_view text = "The cat and the hat. THE END, and that is all.";
        check(api, api.add_text(counter.get(), text.data(), text.size()));
        std::cout << "total words: " << api.total_words(counter.get()) << '\n';

        for (const std::string_view word : {"the", "and", "dog"}) {
            std::uint64_t count = 0;
            check(api, api.count(counter.get(), word.data(), word.size(), &count));
            std::cout << word << ": " << count << '\n';
        }

        std::array<char, 32> buffer{};
        std::uint64_t top_count = 0;
        check(api, api.most_common(counter.get(), buffer.data(), buffer.size(), &top_count));
        std::cout << "most common: " << buffer.data() << " (" << top_count << ")\n";

        std::uint64_t ignored = 0;
        std::cout << "null word: " << api.status_text(api.count(counter.get(), nullptr, 3, &ignored)) << '\n';
        std::array<char, 3> tiny{};
        std::cout << "tiny buffer: "
                  << api.status_text(api.most_common(counter.get(), tiny.data(), tiny.size(), &ignored)) << '\n';
        return 0;
    } catch (const std::exception& error) {
        std::cerr << "error: " << error.what() << '\n';
        return 1;
    }
}
```
The pieces:
- **`Library`** is RAII for a loaded library (acquire in the constructor, release in the destructor), as in C++ 101 lesson 09. On Windows it calls `LoadLibraryExW` with the flags `LOAD_LIBRARY_SEARCH_DEFAULT_DIRS | LOAD_LIBRARY_SEARCH_DLL_LOAD_DIR` and an **absolute path**; on POSIX systems `dlopen` with `RTLD_NOW` (resolve every symbol now, so a missing one fails here and not later) and `RTLD_LOCAL` (do not make the library's symbols visible to other libraries). Why the flags matter is in the security notes below.
- **`symbol<Function>`** looks a name up (`GetProcAddress` or `dlsym`) and casts the address to a function pointer type. The cast is only as good as your declaration: the compiler cannot check the type of a symbol found by name, which is the main danger of dynamic loading.
- **`Api`** is a table of the functions the host uses. `decltype(Api::abi_version)` reuses the member's own type, so a name and its type are written once.
- **Order of destruction:** `library` is declared before `counter`, so `counter` is destroyed first (it calls the library's `destroy`), and only then is the library unloaded. Reverse the two and the program would call into unloaded code.
- **Version check first:** if `abi_version()` differs from the version of the header the host was compiled with, it refuses to continue.

### Step 6. The Python caller
Create the file `python/use_wordstat.py` (the `python` folder of Step 1), paste the content below and save it.

**File: `python/use_wordstat.py`**
```python
import ctypes
import pathlib
import sys

if len(sys.argv) != 2:
    sys.exit("usage: python use_wordstat.py <path of the wordstat library>")

library = ctypes.CDLL(str(pathlib.Path(sys.argv[1]).resolve()))

library.wordstat_abi_version.argtypes = []
library.wordstat_abi_version.restype = ctypes.c_uint32
library.wordstat_create.argtypes = [ctypes.POINTER(ctypes.c_void_p)]
library.wordstat_create.restype = ctypes.c_int
library.wordstat_destroy.argtypes = [ctypes.c_void_p]
library.wordstat_destroy.restype = None
library.wordstat_add_text.argtypes = [ctypes.c_void_p, ctypes.c_char_p, ctypes.c_size_t]
library.wordstat_add_text.restype = ctypes.c_int
library.wordstat_count.argtypes = [ctypes.c_void_p, ctypes.c_char_p, ctypes.c_size_t, ctypes.POINTER(ctypes.c_uint64)]
library.wordstat_count.restype = ctypes.c_int
library.wordstat_total_words.argtypes = [ctypes.c_void_p]
library.wordstat_total_words.restype = ctypes.c_uint64

print("python sees ABI version", library.wordstat_abi_version())

counter = ctypes.c_void_p()
if library.wordstat_create(ctypes.byref(counter)) != 0:
    sys.exit("wordstat_create failed")
try:
    text = b"The cat and the hat. THE END, and that is all."
    if library.wordstat_add_text(counter, text, len(text)) != 0:
        sys.exit("wordstat_add_text failed")
    print("python total words:", library.wordstat_total_words(counter))
    word = b"the"
    found = ctypes.c_uint64()
    if library.wordstat_count(counter, word, len(word), ctypes.byref(found)) != 0:
        sys.exit("wordstat_count failed")
    print("python the:", found.value)
finally:
    library.wordstat_destroy(counter)
```
`ctypes.CDLL` loads a library whose functions use the C calling convention (`cdecl`). For **every** function you must declare `argtypes` and `restype`: ctypes cannot read the header, and an undeclared return type defaults to a 32-bit `int`, which silently truncates a 64-bit value or a pointer. The opaque pointer is a `c_void_p`; an output pointer is passed with `byref`. The `try/finally` is the Python version of RAII.

## Run it
Run these commands in the lesson folder (Step 1).

**File: terminal (not a saved file), Windows PowerShell, in `$HOME/code101/cpp301/lesson07`**
```powershell
cmake -S . -B build
cmake --build build --config Release
.\build\out\host.exe .\build\out\wordstat.dll
```
**macOS/Linux** (not run on this OS; the library is `libwordstat.so` on Linux and `libwordstat.dylib` on macOS):
```bash
cmake -S . -B build -DCMAKE_BUILD_TYPE=Release
cmake --build build
./build/out/host ./build/out/libwordstat.so
```
What you see: the build prints lines such as `wordstat.vcxproj -> ...\build\out\wordstat.dll` and `host.vcxproj -> ...\build\out\host.exe` (typical). `host` takes the path of the library as its only argument: it does not link the library, it loads it. Expected output (typical):
```text
library ABI version: 1
total words: 11
the: 3
and: 2
dog: 0
most common: the (3)
null word: invalid argument
tiny buffer: buffer too small
```
The text has eleven words: `The cat and the hat` (5), `THE END` (2), `and that is all` (4). `the` is counted three times because the library lowercases ASCII letters (`The`, `the`, `THE`), and `and` twice; every other word appears once, so `the` is the most common word. `tiny buffer` fails because "the" needs four bytes (three letters and the terminating zero) and the buffer has three.

Now the Python caller, in the same folder (`$HOME/code101/cpp301/lesson07`). On Windows PowerShell (if `python` is not found, use `py` in its place):
```powershell
python python\use_wordstat.py build\out\wordstat.dll
```
macOS/Linux (not run on this OS): `python3 python/use_wordstat.py build/out/libwordstat.so`. Expected output:
```text
python sees ABI version 1
python total words: 11
python the: 3
```
Break here if you like.

### Look at what the library exports
A good habit: confirm that the library exports exactly what you intend. **Windows:** open **Developer PowerShell for VS** (Start menu; a normal PowerShell does not find `dumpbin`), go to the lesson folder and run the tool:
```powershell
Set-Location "$HOME/code101/cpp301/lesson07"
dumpbin /exports build\out\wordstat.dll
```
Expect (typical) a table of eight names, each exactly as written in the header (`wordstat_abi_version`, `wordstat_add_text`, `wordstat_count`, `wordstat_create`, `wordstat_destroy`, `wordstat_most_common`, `wordstat_status_text`, `wordstat_total_words`), with no extra names. **Linux** (not run on this OS): `nm -D --defined-only build/out/libwordstat.so`; **macOS** (not run on this OS): `nm -gU build/out/libwordstat.dylib`. For comparison, a C++ function `void foo();` without `extern "C"` appears as `_Z3foov` with the Itanium ABI (GCC, Clang) and as `?foo@@YAXXZ` with MSVC: the name encodes the namespaces and the parameter types, so two compilers cannot find each other's symbols.

## How it works
**API versus ABI.**

| | API | ABI |
|---|---|---|
| Level | source code: names, signatures, semantics | binary: symbol names, calling convention, sizes and layout of types, exception and RTTI handling, vtable layout, memory ownership |
| Breaks when | you change a signature | you change a struct layout, reorder virtual functions, change a compiler flag or standard library version, add a member to a class that callers allocate |
| Checked by | the compiler, at the caller's build | nobody, at load time: a mismatch is a crash |

**Why C++ has no portable ABI.** The language standard says nothing about it. Name mangling differs between the Itanium ABI (GCC, Clang on Linux and macOS) and the MSVC ABI; the layout of `std::string`, `std::vector`, `std::function` differs between standard libraries and has changed between versions (libstdc++ introduced a second `std::string` layout, selected by `_GLIBCXX_USE_CXX11_ABI`); exceptions are thrown with platform-specific unwinding; `/MD`, `/MT` and Debug builds on MSVC use different runtimes and heaps. Microsoft keeps the C++ runtime binary compatible across Visual Studio 2015, 2017, 2019 and 2022, but that is a vendor promise, not a language rule, and it covers the runtime, not your own classes.

**A C boundary removes each problem:** mangling (`extern "C"`), layout (opaque handle and fixed-width integers), exceptions (the firewall), allocation (the library frees what it allocates), strings (pointer and length). What remains is *your* discipline to keep it that way. C++ can still sit on both sides; only the middle is C. A thin C++ wrapper class in the caller (like `Library` and `CounterDeleter`) restores comfort.

**Versioning and evolution.** Rules that keep old callers working: never change or remove an exported function; never change an enum value; add functions at will (callers look them up by name and handle absence); when a break is unavoidable, add `wordstat2_...` functions or raise `WORDSTAT_ABI_VERSION` and ship a new library file name. For structs that must cross, put a `uint32_t size` first so that old and new callers can tell versions apart; this is how many Windows APIs evolve. On Linux, symbol-versioning linker scripts and the library's SONAME (`libwordstat.so.1`) are the usual tools; `abidiff` from libabigail compares two builds (not run here).

**Dynamic loading and plugins.** Linking a library at build time puts its needs in your program's import table: the loader finds it before `main`. Loading with `LoadLibraryExW` or `dlopen` finds it *when you ask*: that is how plugins, optional features and language bindings work. The host defines the interface (the header), plugins implement it, the host checks the version and looks up names. It is the same idea as a driver or an extension.

**Security notes for plugins (read before you build one).**
- **A plugin is code that runs inside your process with all of your privileges.** There is no sandbox. Loading a plugin means trusting its author as you trust yourself. Real isolation is a separate process (with a restricted user, an AppContainer or job object on Windows, seccomp or a container on Linux) that talks over a pipe or a socket; accept the cost of serialisation and a process boundary when the plugins are not trusted.
- **Load from a fixed, admin-owned location by absolute path.** A bare name such as `LoadLibrary("wordstat.dll")` is resolved through the search order (application folder, current folder in some configurations, `PATH`), and an attacker who can write to one of those folders makes your program load their DLL (*DLL planting* or *DLL hijacking*). The flags `LOAD_LIBRARY_SEARCH_DEFAULT_DIRS` and `LOAD_LIBRARY_SEARCH_DLL_LOAD_DIR` restrict where the DLL's own dependencies are looked up. On Linux and macOS, never rely on `LD_LIBRARY_PATH` or the working directory for a privileged program.
- **Verify what you load:** a signature (Authenticode on Windows, code signing on macOS) or at least a hash pinned by the application, checked before loading.
- **Validate everything that crosses in both directions:** the host must treat pointers and lengths returned by a plugin as untrusted, exactly as the library above treats its arguments.
- **Unloading is dangerous.** Do not `FreeLibrary` or `dlclose` while a thread of the plugin runs, while the plugin has registered callbacks with you, or while objects with the plugin's code (vtables, deleters) still exist. Many applications never unload plugins.
- **Never let exceptions or `longjmp` cross.** Never free memory that came from the other side with your own `free` or `delete`.

**C# and other languages.** Any language with a C foreign function interface can use this header. Shown as text only, **not part of the pack and not run**, the C# (`P/Invoke`) declaration of two functions:
```csharp
using System;
using System.Runtime.InteropServices;

static class WordStat
{
    [DllImport("wordstat", CallingConvention = CallingConvention.Cdecl)]
    public static extern int wordstat_create(out IntPtr counter);

    [DllImport("wordstat", CallingConvention = CallingConvention.Cdecl)]
    public static extern void wordstat_destroy(IntPtr counter);
}
```
`size_t` maps to `UIntPtr` (or `nuint`), strings must be passed as byte arrays with an explicit length, and a library found by bare name goes through the .NET and operating-system search rules, so use `NativeLibrary.Load` with a full path when it matters. C++ libraries with rich class interfaces use binding generators (pybind11, SWIG, cxx) instead of a hand-written C layer; they produce the same kind of boundary.

```mermaid
flowchart LR
    P["Python (ctypes)"] -->|"C ABI: wordstat_*"| L["wordstat library"]
    H["host.cpp"] -->|"LoadLibraryExW or dlopen, GetProcAddress or dlsym"| L
    L --> C["C++ inside: unordered_map, string, exceptions caught at the wall"]
```

### Decision record (ADR-07): a C facade over C++ code, loaded by absolute path
- **Context:** other teams and other languages need to use the word counter, built with other compilers.
- **Options:** (a) export the C++ class; (b) a COM-style interface of pure virtual functions; (c) a flat C API with an opaque handle.
- **Decision:** (c). It is the only option that every language and every compiler version can call, and the only one where the layout of the C++ types is free to change.
- **Consequences:** more boilerplate (every function validates, every body is guarded), no overloads or templates in the interface, and a documented ownership rule. Plugins are loaded by absolute path from a directory that only administrators can write.

### When not to use a shared library or plugin boundary
- When all code is built together with the same compiler and flags: use a static library or plain source; a binary boundary adds cost and risk.
- When the plugins are not trusted: use a separate process.
- When calls are tiny and very frequent: each call crosses the boundary, so batch the work (the library takes a whole text, not a character).
- When you cannot commit to the versioning rules for years.

### Failure modes to review
- An exception or `std::terminate` crossing the boundary; a function not wrapped in the guard.
- STL types, references, `bool`, `long` or `wchar_t` in the header.
- Allocating in one module and freeing in another; structs with changing layout passed by value.
- Missing `argtypes` and `restype` in Python (silent truncation), wrong bitness (32-bit Python with a 64-bit DLL: "not a valid Win32 application", typical).
- Unloading while code of the library is still reachable; static destructors in a library that is unloaded.
- Exporting too much (every symbol visible: bigger attack surface and accidental ABI).
- Search-path hijack; loading by bare name; an unchecked `GetProcAddress` result.
- Reading the C header from C++ without `extern "C"` (link error: undefined symbol with a mangled name).

### Measurements to take
- The export list: `dumpbin /exports` or `nm -D`: no unexpected names.
- File size and load time of the library with and without `-fvisibility=hidden` (Linux) to see what hiding gains.
- Cost per call across the boundary versus the work done per call; if the call is cheap and frequent, change the API to batch.
- ABI check between releases: `abidiff old.so new.so` (libabigail, Linux; install and check in "Before you start") and a test that loads yesterday's host against today's library.
- Memory: run the host under a leak detector (the library allocates, the host frees through it): AddressSanitizer with LeakSanitizer as in [C++ 201 lesson 08](../../201-hero-to-super-hero/phase-2-tools-and-quality/08-unit-tests-and-sanitizers.md).

## Try it
All three rungs use a second folder, `try07`, next to `lesson07`. Create it and save the Python file of Rung 1 in it (type it from this page; the same file is in the course repository under `exercise/starter/`). The script loads the library you built in `lesson07`, so finish "Run it" first.

**File: terminal (not a saved file), Windows PowerShell**
```powershell
New-Item -ItemType Directory -Force -Path "$HOME/code101/cpp301/try07" | Out-Null
Set-Location "$HOME/code101/cpp301/try07"
```

**File: terminal (not a saved file), macOS/Linux**
```bash
mkdir -p "$HOME/code101/cpp301/try07"
cd "$HOME/code101/cpp301/try07"
```

### Rung 1. Guided practice
Teach the Python script to call `wordstat_most_common`. The function wants a buffer: create it with `ctypes.create_string_buffer`.

**File: `try07/use_wordstat.py` (starter)**
```python
import ctypes
import pathlib
import sys

# Goal: also call wordstat_most_common from Python, with a buffer that Python provides.
# Usage: python use_wordstat.py <path of the wordstat library built in the lesson>

if len(sys.argv) != 2:
    sys.exit("usage: python use_wordstat.py <path of the wordstat library>")

library = ctypes.CDLL(str(pathlib.Path(sys.argv[1]).resolve()))

library.wordstat_create.argtypes = [ctypes.POINTER(ctypes.c_void_p)]
library.wordstat_create.restype = ctypes.c_int
library.wordstat_destroy.argtypes = [ctypes.c_void_p]
library.wordstat_destroy.restype = None
library.wordstat_add_text.argtypes = [ctypes.c_void_p, ctypes.c_char_p, ctypes.c_size_t]
library.wordstat_add_text.restype = ctypes.c_int
# TODO 1: declare argtypes and restype of wordstat_most_common
#         (counter, char buffer, size_t capacity, pointer to uint64_t; returns an int status).

counter = ctypes.c_void_p()
if library.wordstat_create(ctypes.byref(counter)) != 0:
    sys.exit("wordstat_create failed")
try:
    text = b"The cat and the hat. THE END, and that is all."
    if library.wordstat_add_text(counter, text, len(text)) != 0:
        sys.exit("wordstat_add_text failed")
    # TODO 2: create a 64-byte buffer with ctypes.create_string_buffer(64), call wordstat_most_common,
    #         check that the status is 0, then print "most common: <word> (<count>)".
    print("most common: ?")
finally:
    library.wordstat_destroy(counter)
```
Run it in `try07` (first with the untouched starter, then after you finish both TODOs and save). The script takes the path of the library as its argument:

**File: terminal (not a saved file), Windows PowerShell, in `$HOME/code101/cpp301/try07`**
```powershell
python use_wordstat.py "$HOME/code101/cpp301/lesson07/build/out/wordstat.dll"
```
**macOS/Linux** (not run on this OS): `python3 use_wordstat.py "$HOME/code101/cpp301/lesson07/build/out/libwordstat.so"` (`.dylib` on macOS). The untouched starter prints `most common: ?`. Target output:
```text
most common: the (3)
```

### Rung 2. Change the behaviour
Add a function `wordstat_distinct_words(const wordstat_counter*)` to the library in `lesson07` (`include/wordstat.h` and `src/wordstat.cpp`, same style as `wordstat_total_words`), call it from the host through the `Api` table (`host/host.cpp`), rebuild with `cmake --build build --config Release`, run the host as in "Run it" and print `distinct words: 8` (the words `the`, `cat`, `and`, `hat`, `end`, `that`, `is`, `all`). Does `WORDSTAT_ABI_VERSION` change? Which old callers keep working without a rebuild, and what must a *new* host do when it meets an *old* library?

### Rung 3. Stretch (optional)
Write the design for ABI version 2 in which `wordstat_add_text` gets a flags argument (for example "case sensitive"). Keep version 1 callers working. Choose between a new function name, a versioned options struct with a `size` field, and a second library file; list the cost of each for callers and for the maintainers.

<details><summary>Solution for Rung 1</summary>

The function takes a pointer to the buffer, its capacity and a pointer for the count; the buffer is a `create_string_buffer`, whose `.value` is the bytes up to the first zero.

**File: `exercise/solution/use_wordstat.py`**
```python
import ctypes
import pathlib
import sys

# Goal: also call wordstat_most_common from Python, with a buffer that Python provides.
# Usage: python use_wordstat.py <path of the wordstat library built in the lesson>

if len(sys.argv) != 2:
    sys.exit("usage: python use_wordstat.py <path of the wordstat library>")

library = ctypes.CDLL(str(pathlib.Path(sys.argv[1]).resolve()))

library.wordstat_create.argtypes = [ctypes.POINTER(ctypes.c_void_p)]
library.wordstat_create.restype = ctypes.c_int
library.wordstat_destroy.argtypes = [ctypes.c_void_p]
library.wordstat_destroy.restype = None
library.wordstat_add_text.argtypes = [ctypes.c_void_p, ctypes.c_char_p, ctypes.c_size_t]
library.wordstat_add_text.restype = ctypes.c_int
library.wordstat_most_common.argtypes = [ctypes.c_void_p, ctypes.c_char_p, ctypes.c_size_t, ctypes.POINTER(ctypes.c_uint64)]
library.wordstat_most_common.restype = ctypes.c_int

counter = ctypes.c_void_p()
if library.wordstat_create(ctypes.byref(counter)) != 0:
    sys.exit("wordstat_create failed")
try:
    text = b"The cat and the hat. THE END, and that is all."
    if library.wordstat_add_text(counter, text, len(text)) != 0:
        sys.exit("wordstat_add_text failed")
    buffer = ctypes.create_string_buffer(64)
    top_count = ctypes.c_uint64()
    status = library.wordstat_most_common(counter, buffer, ctypes.sizeof(buffer), ctypes.byref(top_count))
    if status != 0:
        sys.exit(f"wordstat_most_common failed with status {status}")
    print("most common:", buffer.value.decode("ascii"), "(" + str(top_count.value) + ")")
finally:
    library.wordstat_destroy(counter)
```
Rung 2 hint: adding a function does not change the version number; an old host never looks the name up; a new host looks it up and, if the symbol is missing, falls back or reports "library too old".
</details>

## Check yourself
1. Name three things that make the C++ ABI unstable between compilers.
   <details><summary>Answer</summary>Name mangling, the layout of standard library types (and of your classes), exception handling and runtime/heap differences; also vtable layout and compiler flags.</details>
2. Predict: what does `api.status_text(api.count(counter.get(), nullptr, 3, &ignored))` return, and why does the library not crash?
   <details><summary>Answer</summary><code>"invalid argument"</code>: the function checks <code>word == nullptr &amp;&amp; length != 0</code> before touching the pointer.</details>
3. Why does the library export `wordstat_create` and `wordstat_destroy` instead of letting the caller use `new` and `delete`?
   <details><summary>Answer</summary>The caller does not know the type's size or constructor, and the host and the library may use different heaps; the code that allocates must free.</details>
4. Why is `LoadLibrary("wordstat.dll")` risky?
   <details><summary>Answer</summary>A bare name is found through the search order; an attacker who controls a searched folder can plant their own DLL (DLL hijacking). Use an absolute path from a protected folder and restrict the search with <code>LoadLibraryExW</code> flags.</details>
5. Why must the host destroy the counter before unloading the library?
   <details><summary>Answer</summary>The deleter is code inside the library; after unloading it no longer exists, and calling it crashes.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| The host prints `error: LoadLibraryExW failed with Windows error 126` (typical: "module could not be found") | The path is wrong, or a dependency of the DLL is missing (for example the Visual C++ runtime) | Pass the absolute path of `build\out\wordstat.dll`; install the Visual C++ Redistributable |
| The host prints `error: LoadLibraryExW failed with Windows error 193` (typical: "not a valid Win32 application") | A 32-bit program and a 64-bit DLL (or the reverse) | Build both with the same architecture |
| Typical message from the linker: "unresolved external symbol ... `wordstat_create`" (when linking instead of loading) | The header was included in C++ without `extern "C"`, or the library was built without `WORDSTAT_BUILDING` | Use the header as shown (it has the guards); define `WORDSTAT_BUILDING` only for the library |
| `error: missing symbol: wordstat_create` | The function was not exported (no `WORDSTAT_API`) or its name is mangled | Check with `dumpbin /exports` or `nm -D`; the header must declare it inside `extern "C"` |
| `error: dlopen failed: ... cannot open shared object file` (typical, Linux) | A relative path without a slash, or a missing file | Pass `./build/out/libwordstat.so` (with a slash) |
| Python prints a wrong large number or crashes | `restype` or `argtypes` not declared (pointers truncated to 32-bit `int`) | Declare both for every function |
| Python: `OSError: ... %1 is not a valid Win32 application` (typical) | 32-bit Python and a 64-bit library | Install 64-bit Python |
| Output `most common: ?` in the exercise | You ran the unfinished starter | Complete both TODOs |
| `cmake` cannot find `CMakeLists.txt` | The terminal is in the wrong folder | `Set-Location "$HOME/code101/cpp301/lesson07"` (or `cd`) |

## Best practice
Keep the interface of anything that crosses a binary boundary in plain C types, hide the implementation, and let the code that allocates also free. Source: [Microsoft: C++ binary compatibility between Visual Studio versions](https://learn.microsoft.com/en-us/cpp/porting/binary-compat-2015-2017) and [Dynamic-link library security](https://learn.microsoft.com/en-us/windows/win32/dlls/dynamic-link-library-security); reference: [Itanium C++ ABI](https://itanium-cxx-abi.github.io/cxx-abi/abi.html), [`LoadLibraryExW`](https://learn.microsoft.com/en-us/windows/win32/api/libloaderapi/nf-libloaderapi-loadlibraryexw), [`dlopen`(3)](https://man7.org/linux/man-pages/man3/dlopen.3.html) and [`ctypes`](https://docs.python.org/3/library/ctypes.html).

## Going further
- The C view of the same idea: [C 201 lesson 04, Modules and opaque types](../../../c/201-hero-to-super-hero/phase-2-safety-and-tools/04-modules-and-opaque-types.md). Rust's side of a C boundary: [Rust 301 lesson 02, Unsafe Rust and FFI](../../../rust/301-super-hero-to-legendary/phase-1-advanced-language/02-unsafe-rust-and-ffi.md).
- The desktop capstone ships a static, self-contained program; read what it does and does not bundle: [desktop-cpp phase 5](../../../../capstones/desktop-cpp/tutorials/phase-5-ship/05-hardening-and-packaging.md).
- The C++ Core Guidelines section on interfaces (I.1 to I.30), in particular I.25 (prefer empty abstract classes as interfaces to class hierarchies) and I.26 (if you want a cross-compiler ABI, use a C-style subset).

## Summary
- You explained API versus ABI and why C++ has no stable ABI.
- You designed and wrote a C facade with an opaque handle, status codes, caller buffers and an exception firewall.
- You loaded the library at run time on Windows and POSIX, checked its version and unloaded it in the right order.
- You called it from Python and named the security limits of in-process plugins.

## Next lesson
[08. Enforcement, hardening and fuzzing](08-enforcement-hardening-and-fuzzing.md): make the Core Guidelines checkable by tools (clang-tidy, MSVC analysis), add hardening flags, and fuzz a parser.
