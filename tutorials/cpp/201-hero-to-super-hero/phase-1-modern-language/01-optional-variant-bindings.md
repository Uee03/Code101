---
track: cpp
level: 201
phase: 1
phase_name: modern-language
lesson: "01"
title: "Optional, variant and structured bindings"
time: 50 min
prerequisites: [cpp-101]
versions: { cmake: "3.28 or newer", cxx: "C++20" }
verified: 2026-12-06 on Windows 11, MSVC 19.52, CMake 4.3.1
source: source/cpp/201-hero-to-super-hero/phase-1-modern-language/01-optional-variant-bindings/
assets: []
---

# 01. Optional, variant and structured bindings


## What you will be able to do
By the end of this lesson you will be able to:
- return "a value or nothing" with `std::optional` instead of a magic number;
- store one of several types in a `std::variant` and handle every case with `std::visit`;
- unpack pairs, structs and map entries with structured bindings;
- predict the output of a program that mixes all three.

## Recap
1. In 101 lesson 07 you wrote `for (const auto& [word, count] : counts)`. What is `[word, count]` called?
   <details><summary>Answer</summary>A structured binding: names for the parts of a pair (or a struct).</details>
2. In 101 lesson 06, what did `find` return when nothing matched?
   <details><summary>Answer</summary><code>std::string::npos</code>, a special "not found" number that is easy to forget to check.</details>
3. Why is the "special number means failure" style risky?
   <details><summary>Answer</summary>Nothing forces the caller to check it, and the special value can be mistaken for a real one.</details>

## Why it matters
A key on a ring of keys either opens the door or it does not. A good lock never answers "maybe 7". Plain C++ functions often answer with a magic number (`-1`, `npos`, a null pointer) that looks like a real answer. C++17 added vocabulary types that make the shape of an answer part of its type: `std::optional<T>` is "a `T` or nothing", and `std::variant<A, B, C>` is "exactly one of A, B or C". The compiler then helps you handle every case. Most modern C++ code, including the [desktop capstone](../../../../capstones/desktop-cpp/README.md), uses these types at its edges (parsing, configuration, JSON).

## What you will build
A small settings reader. It turns text such as `8080`, `true` or `notes` into a typed value, describes each value, and looks up a port with a safe default. It runs in a terminal and prints eleven lines.

## Before you start
- Prerequisite lessons: recommended C++ 101 lessons 05 to 12 (functions, `std::map`, structured bindings, exceptions).
- Tools for lessons 01 to 06: a C++20 compiler, CMake 3.28 or newer and VS Code. All three were installed in [C++ 101 lesson 01](../../101-zero-to-hero/phase-1-foundations/01-hello-cpp.md#step-2-install-a-compiler-and-cmake) (Steps 2 to 4); nothing else is installed before lesson 07. Check them in a **new** terminal (**Windows:** PowerShell; **macOS/Linux:** Terminal). If a check fails, run the install command from the table, close the terminal, open a new one and check again.

| Tool | Version | Why | Install: Windows (PowerShell) | Install: macOS | Install: Linux (Debian/Ubuntu) | Check | Expected output |
|---|---|---|---|---|---|---|---|
| CMake | 3.28 or newer | Reads `CMakeLists.txt` and runs the compiler | `winget install --id Kitware.CMake -e` | `brew install cmake` | `sudo apt install cmake` | `cmake --version` | First line `cmake version 3.28.3` or a higher number (Windows with Visual Studio 2026 Build Tools: 4.2 or higher) |
| C++20 compiler | MSVC from Visual Studio 2022 or 2026 Build Tools, GCC 11+ or Clang 14+ | Turns your `.cpp` files into a program | `winget install --id Microsoft.VisualStudio.BuildTools -e --override "--passive --wait --add Microsoft.VisualStudio.Workload.VCTools --includeRecommended"` | `xcode-select --install` | `sudo apt install build-essential` | Windows: the `vswhere` command in [101 lesson 01, Step 3](../../101-zero-to-hero/phase-1-foundations/01-hello-cpp.md#step-3-check-the-tools); macOS: `clang++ --version`; Linux: `g++ --version` | Windows: a line such as `Visual Studio Build Tools 2026` (2022 is fine); macOS: `Apple clang version 15.0.0` or newer; Linux: `g++ (...) 11.x` or a higher major number |
| Visual Studio Code | current release | Write and save the files | `winget install --id Microsoft.VisualStudioCode -e` | `brew install --cask visual-studio-code` | `sudo snap install code --classic` | `code --version` | A version number on the first line |

  Download pages: https://cmake.org/download/, https://visualstudio.microsoft.com/downloads/ (Build Tools), https://code.visualstudio.com/download. Other Windows compilers (MSYS2 GCC) and other Linux distributions are covered in 101 lesson 01, Step 2.
- Time: 50 minutes (about 25 for reading and typing, 15 for the program, 10 for the exercise).
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/cpp/201-hero-to-super-hero/phase-1-modern-language/01-optional-variant-bindings/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).
- Folders and build commands are shown in Step 1 and in Run it below; the same pattern is used in lessons 02 to 06. Background: [How every C++ 201 lesson works](../../README.md#c-201-hero-to-super-hero).

## Steps

### Step 1. Create the folder
Use a new folder for each lesson. Open a terminal (**Windows:** PowerShell; **macOS/Linux:** Terminal) and run the commands for your system. The commands print nothing when they work. **Windows PowerShell**:

**File: terminal (not a saved file)**
```powershell
New-Item -ItemType Directory -Force -Path "$HOME/code101/cpp201/lesson01" | Out-Null
Set-Location "$HOME/code101/cpp201/lesson01"
```

**macOS/Linux**:

**File: terminal (not a saved file)**
```bash
mkdir -p "$HOME/code101/cpp201/lesson01"
cd "$HOME/code101/cpp201/lesson01"
```
Open only this folder in VS Code: **File > Open Folder**, choose `lesson01`, then **Terminal > New Terminal** (the terminal starts in `lesson01`; check with `Get-Location` or `pwd`). To get back to the folder in any other terminal, run the same `Set-Location` or `cd` line again.

### Step 2. Write the build recipe
In VS Code create the file `CMakeLists.txt` in `lesson01` (hover over the folder name in the Explorer, choose **New File**), paste the text below and save with **Ctrl+S** (macOS **Cmd+S**). This is the 101 recipe with the program called `values`. The lines mean the same as in 101 lesson 01: C++20, extensions off, warnings on.

**File: `CMakeLists.txt`**
```cmake
cmake_minimum_required(VERSION 3.28)
project(values LANGUAGES CXX)

# Put the finished program in build/out on every system.
set(CMAKE_RUNTIME_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/$<1:out>")

add_executable(values main.cpp)
target_compile_features(values PRIVATE cxx_std_20)
set_target_properties(values PROPERTIES CXX_EXTENSIONS OFF)

if(MSVC)
  target_compile_options(values PRIVATE /W4 /permissive-)
else()
  target_compile_options(values PRIVATE -Wall -Wextra -Wpedantic)
endif()
```

### Step 3. Write the program
Create `main.cpp` in the same folder (**New File**), type it whole and save it. The explanation comes after you run it, in the order the code runs.

**File: `main.cpp`**
```cpp
#include <charconv>
#include <iostream>
#include <map>
#include <optional>
#include <string>
#include <system_error>
#include <variant>

using Setting = std::variant<int, bool, std::string>;

struct Endpoint {
    std::string host;
    int port;
};

std::optional<int> parse_int(const std::string& text) {
    int value{};
    const char* first = text.data();
    const char* last = text.data() + text.size();
    const auto [end, error] = std::from_chars(first, last, value);
    if (error != std::errc{} || end != last) {
        return std::nullopt;
    }
    return value;
}

Setting parse_setting(const std::string& text) {
    if (text == "true") {
        return true;
    }
    if (text == "false") {
        return false;
    }
    if (const auto number = parse_int(text)) {
        return *number;
    }
    return text;
}

struct Describe {
    std::string operator()(int value) const { return "number " + std::to_string(value); }
    std::string operator()(bool value) const { return value ? "yes" : "no"; }
    std::string operator()(const std::string& value) const { return "text '" + value + "'"; }
};

std::optional<Endpoint> split_endpoint(const std::string& text) {
    const auto colon = text.rfind(':');
    if (colon == std::string::npos) {
        return std::nullopt;
    }
    const auto port = parse_int(text.substr(colon + 1));
    if (!port) {
        return std::nullopt;
    }
    return Endpoint{text.substr(0, colon), *port};
}

int main() {
    const std::map<std::string, std::string> raw{
        {"port", "8080"}, {"debug", "true"}, {"name", "notes"}, {"timeout", "30s"}};

    for (const auto& [key, text] : raw) {
        const Setting setting = parse_setting(text);
        std::cout << key << " = " << std::visit(Describe{}, setting) << '\n';
    }

    const Setting port_setting = parse_setting("8080");
    if (const int* number = std::get_if<int>(&port_setting)) {
        std::cout << "port as int: " << *number << '\n';
    }
    std::cout << "holds text? " << std::boolalpha << std::holds_alternative<std::string>(port_setting) << '\n';

    if (const auto found = raw.find("port"); found != raw.end()) {
        std::cout << "port is " << parse_int(found->second).value_or(-1) << '\n';
    }
    std::cout << "eighty: " << (parse_int("eighty") ? "a number" : "not a number") << '\n';
    std::cout << "empty with default: " << parse_int("").value_or(3) << '\n';

    if (const auto endpoint = split_endpoint("example.org:443")) {
        const auto& [host, port] = *endpoint;
        std::cout << "host " << host << ", port " << port << '\n';
    }
    if (!split_endpoint("example.org")) {
        std::cout << "no port in 'example.org'\n";
    }
}
```

**Predict before you run:** the map keeps its keys sorted. In which order will the first four lines print, and which of the four values will be described as `text`? Write your answer down, then run the program.

## Run it
In `lesson01`:

**File: terminal (not a saved file)**
```text
cmake -S . -B build
cmake --build build
```
What you see: the first command ends with `-- Build files have been written to: ` and your folder; the second ends without a line containing `error` (warnings are possible; read them). If you use the MSYS2 compiler of 101 lesson 01, add `-G Ninja` to the first command.

Run it: Windows PowerShell `.\build\out\values.exe`; macOS/Linux `./build/out/values`.

Expected output (typical):

**File: terminal output (program output only, not a saved file)**
```text
debug = yes
name = text 'notes'
port = number 8080
timeout = text '30s'
port as int: 8080
holds text? false
port is 8080
eighty: not a number
empty with default: 3
host example.org, port 443
no port in 'example.org'
```
`timeout` is text because `30s` is not a *whole* number: `30` parses but the `s` is left over.

## How it works
1. **`std::optional<int>`** (header `<optional>`) holds either an `int` or nothing. `return value;` makes it "full", `return std::nullopt;` makes it "empty". The caller tests it like a bool (`if (!port)`), reads it with `*port`, or takes a default with `.value_or(3)`. Misconception: an optional is not a pointer. It stores the value inside itself and never allocates.
2. **`std::from_chars`** (header `<charconv>`) converts text to a number without exceptions, without locale surprises and without allocation. It returns a small struct: `ptr` (where it stopped) and `ec` (an error code). The structured binding `const auto [end, error] = ...` names both parts. `parse_int` accepts the text only when there was no error *and* the whole text was used (`end == last`); that is why `30s` and the empty text fail.
3. **`std::variant<int, bool, std::string>`** (header `<variant>`) holds exactly one of its alternatives at a time and always knows which. `return true;` stores the `bool`, `return *number;` stores the `int`, `return text;` copies the string. Misconception: a variant is not a `union` with a hidden tag you must manage; it keeps the tag for you and calls the right destructor.
4. **`std::visit(Describe{}, setting)`** calls the right `operator()` of the `Describe` object for whichever alternative is stored. The visitor must be callable with every alternative, so adding `double` to `Setting` later makes the compiler complain about every visitor that cannot take a `double`. Caveat: "callable" includes implicit conversions. A visitor with only `operator()(int)` and `operator()(const std::string&)` would quietly accept a `bool` alternative (it converts to `int`). With `Describe` and a new `double` alternative, `double` converts equally well to `int` and to `bool`, so the call is *ambiguous* and the build fails. Give every alternative its own exact overload. `std::get_if<int>(&v)` is the "is it an `int`? give me a pointer or `nullptr`" form, and `std::holds_alternative<T>(v)` only asks.
5. **`if (init; condition)`** (C++17): `if (const auto found = raw.find("port"); found != raw.end())` declares `found` and tests it in one statement. `found` exists only inside the `if`, so it cannot be misused later. The shorter form `if (const auto number = parse_int(text))` declares and tests in one go because an optional converts to `bool`.
6. **Structured bindings** unpack things with named parts: a map entry (`[key, text]`), the result struct of `from_chars`, and your own `Endpoint` (`[host, port]`). `const auto&` avoids copying. Binding names are only names; `host` and `port` are references to the members of `*endpoint`.
7. **`split_endpoint`** shows the optional being the return type of a function that can fail in an ordinary way: no colon, or a port that is not a number, both give `std::nullopt`.

**Why this, not that**

| Need | Instead of | Use | Why |
|---|---|---|---|
| A result that may be missing | `-1`, `npos`, a null pointer, an output parameter | `std::optional<T>` | The type tells the reader "may be empty"; the missing case cannot be mistaken for a real value |
| Failure that needs a reason | `std::optional` | `std::expected` (lesson 06) | An empty optional says *that* it failed, not *why* |
| One of several types | a `union`, or a base class with a type field | `std::variant` | Safe: it tracks which alternative is active and destroys it correctly |
| A closed set of cases | an open class hierarchy | `std::variant` + `std::visit` | The compiler checks that every alternative can be handled (with exact overloads, no case is silently forgotten) |

```mermaid
flowchart LR
    T["text from a file"] --> P["parse_setting"]
    P -->|"true / false"| B["variant holds bool"]
    P -->|"whole number"| I["variant holds int"]
    P -->|"anything else"| S["variant holds string"]
    B --> V["std::visit(Describe)"]
    I --> V
    S --> V
    V --> O["one line of text"]
```

## Try it

**Rung 1, guided.** Copy `exercise/starter` and rename the copy `try01` next to `lesson01` (do not put `starter` *inside* a folder named `try01`; the try folder must directly contain `CMakeLists.txt`). Without the source, create `try01` and type the two files below. The `CMakeLists.txt` is exactly the one in Step 2.

The starter's `main.cpp` has `parse_int` finished and a `find_int` function with a TODO. Make `find_int` return the number stored under a key, or `std::nullopt` when the key is missing or its text is not a whole number.

**File: `try01/main.cpp (starter)`**
```cpp
#include <charconv>
#include <iostream>
#include <map>
#include <optional>
#include <string>
#include <system_error>

std::optional<int> parse_int(const std::string& text) {
    int value{};
    const char* first = text.data();
    const char* last = text.data() + text.size();
    const auto [end, error] = std::from_chars(first, last, value);
    if (error != std::errc{} || end != last) {
        return std::nullopt;
    }
    return value;
}

// TODO: return the number stored under key, or std::nullopt when the key is missing
// or its text is not a whole number. Use map::find and parse_int.
std::optional<int> find_int(const std::map<std::string, std::string>& settings, const std::string& key) {
    (void)settings;
    (void)key;
    return std::nullopt;
}

int main() {
    const std::map<std::string, std::string> settings{{"port", "8080"}, {"name", "notes"}};
    for (const std::string key : {"port", "missing", "name"}) {
        const auto value = find_int(settings, key);
        if (value) {
            std::cout << key << ": " << *value << '\n';
        } else {
            std::cout << key << ": none\n";
        }
    }
}
```
Build and run in `try01`. Expected output after you finish the TODO:

**File: terminal output (program output only, not a saved file)**
```text
port: 8080
missing: none
name: none
```
Before the change every line says `none`.

**Rung 2, change.** In the finished lesson program add a fourth alternative `double` to `Setting` (the variant now lists `int, bool, std::string, double`) and build. The build fails because `std::visit` must be able to call `Describe` with a `double`; read the first error (typically an "ambiguous" call, since a `double` converts equally well to `int` and `bool`). Then make the program print `ratio = decimal 0.500000` for a new map entry `{"ratio", "0.5"}`, which sorts between `port` and `timeout`. You need three changes: a `Describe` overload, a `parse_setting` branch that tries a decimal number after the whole-number attempt, and the new map entry. (Floating-point `std::from_chars` is missing from some older standard libraries, including libc++ before version 20 on macOS; if yours lacks it, use `std::stod` inside a `try`/`catch` and compare its second argument with the text length so that `30s` stays text.) `std::to_string(0.5)` produces `0.500000`.

**Rung 3, stretch (optional).** Write `std::optional<Setting> parse_optional_setting(const std::string&)` that returns `std::nullopt` for empty text. Decide whether an empty string should be `text ''` or "no setting", and write down why.

<details><summary>Solution (Rung 1)</summary>

Only `find_int` changes. Replace the starter's function (comment lines and body) with:

**File: `try01/main.cpp (solution, the find_int function)`**
```cpp
std::optional<int> find_int(const std::map<std::string, std::string>& settings, const std::string& key) {
    const auto found = settings.find(key);
    if (found == settings.end()) {
        return std::nullopt;
    }
    return parse_int(found->second);
}
```
`parse_int` already returns an `std::optional<int>`, so the last line passes its answer straight on. The finished project is in `exercise/solution`.

</details>

## Check yourself
1. What does `std::optional<int>` say that a plain `int` return value of `-1` does not?
   <details><summary>Answer</summary>That "no value" is a normal, expected answer, and the type forces the caller to deal with it; `-1` could be a real value.</details>
2. What happens if you add a fourth alternative to a `std::variant` and the visitor has no overload that fits it?
   <details><summary>Answer</summary>The program does not compile: <code>std::visit</code> must be able to call the visitor with every alternative. Watch out: implicit conversions count, so a missing <code>bool</code> overload is silently served by an <code>int</code> overload.</details>
3. Predict: what does `parse_int("12 ")` return, and why?
   <details><summary>Answer</summary><code>std::nullopt</code>. <code>from_chars</code> reads <code>12</code> and stops at the space, so <code>end != last</code>.</details>
4. What is `found` in `if (const auto found = raw.find("port"); found != raw.end())`, and where can you use it?
   <details><summary>Answer</summary>An iterator to the entry; only inside that <code>if</code> and its <code>else</code> branches.</details>

## Common mistakes
The compiler messages are typical; exact wording depends on your compiler.

| Symptom or error text | Cause | Fix |
|---|---|---|
| `no member named 'optional' in namespace 'std'` / `'optional' is not a member of 'std'` | `#include <optional>` missing, or the compiler runs in C++11/14 mode | Add the include; make sure `cxx_std_20` is in `CMakeLists.txt` and re-run `cmake -S . -B build` |
| Compile error mentioning `std::visit` and "no matching function" or "ambiguous" | The visitor has no overload that fits one of the alternatives | Add an exact `operator()` for every alternative |
| `std::bad_variant_access` at run time (only if you change the code to call `std::get<int>(v)`) | You used `std::get<int>(v)` while the variant holds another type | Test first with `std::holds_alternative` or use `std::get_if` |
| `std::bad_optional_access` at run time (only if you change the code to call `opt.value()`) | You used `opt.value()` on an empty optional | Test `if (opt)` first, or use `value_or` |
| Undefined behaviour with no message (only if you write `*opt` without a check) | You wrote `*opt` on an empty optional (no check at all) | Always test before `*`; the `*` form is unchecked on purpose |
| `cmake: command not found` (PowerShell: "The term 'cmake' is not recognized") | CMake is not on PATH in this terminal | Open a new terminal after installing CMake (101 lesson 01) |
| `port: none` for a key that exists (exercise) | `parse_int` got text such as `8080 ` with a trailing space or `30s` | A *whole* number is required: `from_chars` must use all the text |

## Best practice
Use `std::variant` instead of a "naked" `union`, and make a possibly missing result part of the return type instead of a special value. Source: C++ Core Guidelines, C.181 "Avoid 'naked' unions" https://isocpp.github.io/CppCoreGuidelines/CppCoreGuidelines#c181-avoid-naked-unions and cppreference `std::optional` https://en.cppreference.com/w/cpp/utility/optional

## Going further
- `std::variant` and `std::visit` on cppreference: https://en.cppreference.com/w/cpp/utility/variant
- `std::from_chars`: https://en.cppreference.com/w/cpp/utility/from_chars
- The capstone's JSON models parse optional fields the same way: [desktop-cpp chapter 02](../../../../capstones/desktop-cpp/tutorials/phase-2-http/02-http-and-json-client.md).

## Summary
- You returned "a value or nothing" with `std::optional` and used `value_or` for a default.
- You stored one of three types in a `std::variant` and handled all of them with `std::visit`.
- You unpacked map entries, a `from_chars` result and your own struct with structured bindings.
- You predicted the output of a program that mixes these types.

## Next lesson
[02. Views: string_view and span](02-views-string-view-span.md): look at text and arrays without copying them, and learn when that is dangerous.
