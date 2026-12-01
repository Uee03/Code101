# C++ cheat sheet

> **Written for:** C++20 (`cxx_std_20`, extensions off), CMake 3.28 or newer; GCC 11+, Clang 14+, MSVC from Visual Studio 2022 Build Tools; standard library only in 101. Level 201 uses vcpkg baseline `9eec002df1cd109f8f104cd966a763daf9751489` (release 2026.10.16): nlohmann-json 3.12.0, tl-expected 1.3.1, catch2 3.16.0, sqlite3 3.53.4, imgui 1.92.9, sdl3 3.4.18. Official docs: [cppreference](https://en.cppreference.com/), [C++ Core Guidelines](https://isocpp.github.io/CppCoreGuidelines/), [CMake](https://cmake.org/cmake/help/latest/), [vcpkg](https://learn.microsoft.com/vcpkg/).

## Build

| I want to | Command |
|-----------|---------|
| Configure and build | `cmake -S . -B build` then `cmake --build build` |
| Use a preset | `cmake --preset windows` (or `linux`), `cmake --build --preset windows-debug` |
| Run tests | `ctest --preset windows` |
| Sanitizer build (Linux) | `cmake --preset linux-asan`, `cmake --build --preset linux-asan`, `ctest --preset linux-asan` |
| Check CMake | `cmake --version` (3.28 or newer) |

```cmake
cmake_minimum_required(VERSION 3.28)
project(lesson LANGUAGES CXX)
add_executable(app main.cpp expense.cpp)          # list every .cpp
target_compile_features(app PRIVATE cxx_std_20)
set_target_properties(app PROPERTIES CXX_EXTENSIONS OFF)
```

## Everyday C++

```cpp
#include <iostream>
#include <map>
#include <memory>
#include <optional>
#include <string>
#include <vector>

struct Expense { std::string name; long long cents; };       // money in whole cents

std::optional<int> parse(const std::string& s);               // maybe a value
void print(const std::vector<Expense>& list);                 // const& : look, don't copy

int main() {
    std::vector<Expense> list{{"tea", 250}};
    list.push_back({"cake", 410});
    for (const auto& e : list) std::cout << e.name << ' ' << e.cents << '\n';
    std::map<std::string, int> counts; ++counts["tea"];
    auto owned = std::make_unique<Expense>(Expense{"pie", 300});   // freed automatically (RAII)
    auto moved = std::move(owned);                                  // transfer ownership
}
```

| Need | Use |
|------|-----|
| Strings and vectors | `std::string`, `std::vector<T>`; `std::string_view` / `std::span` to look without copying |
| Algorithms | `std::sort`, `std::find_if`, `std::ranges::...` |
| Cleanup | RAII: constructor acquires, destructor releases; no raw `new`/`delete` |
| Ownership | `std::unique_ptr` (sole owner), `std::shared_ptr` (shared), raw pointer/reference = borrow |
| Errors | exceptions, `std::optional`, `tl::expected<T, E>` |
| Templates | `template <typename T> requires std::totally_ordered<T>` (concepts) |
| Tests | Catch2 3.16.0 in 201; run with sanitizers (`-fsanitize=address,undefined`) |
| SQL | SQLite with prepared statements and bound parameters, never string concatenation |

## Common mistakes

> - **`cmake` is not recognized**: install CMake, close the terminal, open a new one.
> - **`undefined reference to 'ExpenseBook::add(...)'`** (MSVC `LNK2019`): list both `.cpp` files in `CMakeLists.txt`.
> - **`use of deleted function ... unique_ptr(const unique_ptr&)`**: give it away with `std::move(p)`, or pass `*p` as a reference.
> - **`'optional' is not a member of 'std'`**: add the include and `cxx_std_20`, then re-run `cmake -S . -B build`.
> - **Garbage text after a function returns**: a `string_view` outlived its owner; return `std::string`.

**Learn it:** [Hello, C++](../../tutorials/cpp/101-zero-to-hero/phase-1-foundations/01-hello-cpp.md), [Classes and RAII](../../tutorials/cpp/101-zero-to-hero/phase-3-real-programs/09-classes-and-raii.md), [Smart pointers](../../tutorials/cpp/101-zero-to-hero/phase-3-real-programs/10-smart-pointers.md), [optional, variant, bindings](../../tutorials/cpp/201-hero-to-super-hero/phase-1-modern-language/01-optional-variant-bindings.md), [Templates and concepts](../../tutorials/cpp/201-hero-to-super-hero/phase-1-modern-language/04-templates-and-concepts.md), [Move semantics](../../tutorials/cpp/201-hero-to-super-hero/phase-1-modern-language/05-move-semantics-and-smart-pointers.md), [vcpkg and CMake presets](../../tutorials/cpp/201-hero-to-super-hero/phase-2-tools-and-quality/07-vcpkg-and-cmake-presets.md), [SQLite from C++](../../tutorials/cpp/201-hero-to-super-hero/phase-3-desktop-and-data/09-sqlite-from-cpp.md). Terms: [C++ glossary](../../tutorials/cpp/GLOSSARY.md). Track guide: [C++ README](../../tutorials/cpp/README.md).
