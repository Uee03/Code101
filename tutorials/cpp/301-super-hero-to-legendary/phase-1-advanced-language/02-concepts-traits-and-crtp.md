---
track: cpp
level: 301
phase: 1
phase_name: advanced-language
lesson: "02"
title: "Concepts, type traits and CRTP"
time: 80 min
prerequisites: [cpp-201-04, cpp-301-01]
versions: { cmake: "3.28 or newer", cxx: "C++20", compilers: "Visual Studio 2022 or newer, GCC 11+, Clang 14+" }
verified: 2026-12-06 on Windows 11, MSVC 19.52, CMake 4.3.1 (run by the maintainer)
source: source/cpp/301-super-hero-to-legendary/phase-1-advanced-language/02-concepts-traits-and-crtp/
assets: []
---

# 02. Concepts, type traits and CRTP


## What you will be able to do
By the end of this lesson you will be able to:
- design a concept-constrained API and say which requirements a concept can and cannot check;
- write a type trait that selects a type, and explain why the old detection idiom is replaced by a concept;
- predict which of two constrained overloads the compiler picks (subsumption);
- decide between CRTP and a concept for a given design, and name the one job CRTP still does better.

## Recap
1. From lesson 01: what does `consteval` guarantee that `constexpr` does not?
   <details><summary>Answer</summary>That every call is evaluated by the compiler; a call with run-time data is an error.</details>
2. From C++ 201 lesson 04: where do you write a `requires` clause?
   <details><summary>Answer</summary>After the template parameter list (or after the function declarator), or you use a concept name in place of <code>class</code>/<code>typename</code>.</details>
3. From C++ 201 lesson 05: what does a non-virtual destructor in a base class imply?
   <details><summary>Answer</summary>Nobody may delete a derived object through a base pointer (undefined behaviour). It matters again below: the CRTP bases have protected destructors.</details>

## Why it matters
A socket wrench set fits many bolts because every socket has the same square drive: the *interface* is the drive, not the bolt. A concept writes that drive down for templates. Before C++20 the same intent needed `std::enable_if`, `std::void_t` and pages of error text. In a large code base, constrained templates are an API: their requirements are read by every caller and are hard to change later. This lesson shows how to write that API, when to leave a trait or a CRTP base alone, and how to avoid the traps (a concept checks syntax, not meaning).

## What you will build
A program `constraints` with five parts, one per section of the source: a `Sensor` concept with an `average_reading` function; a trait `in_param_t<T>` that picks "by value" or "by const reference"; the old `void_t` detector next to a concept; a CRTP `Describable` base next to the concept that replaces it; and a CRTP `InstanceCounter` that concepts cannot replace. It prints fifteen lines.

## Before you start
- **Folder:** `$HOME/code101/cpp301/lesson02` (Step 1 creates it).
- **Lessons first (recommended):** lesson 01 and C++ 201 lessons 04 and 05.
- **Time:** 80 minutes.
- **Tools.** Nothing new to install: the compiler and CMake of [lesson 01](01-compile-time-programming.md#before-you-start) (installed in [C++ 101 lesson 01, Step 2](../../101-zero-to-hero/phase-1-foundations/01-hello-cpp.md#step-2-install-a-compiler-and-cmake)). Check them:

| Tool | Version this lesson uses | Check (any folder) | Expected result |
|---|---|---|---|
| C++20 compiler (concepts, `requires`) | Course machine: MSVC 19.52. Minimum: Visual Studio 2022, GCC 11, Clang 14 | Windows: **Developer PowerShell for VS**, then `cl`; Linux: `g++ --version`; macOS: `clang++ --version` | Windows: `Microsoft (R) C/C++ Optimizing Compiler Version 19.xx` (typical); Linux: GCC major version 11 or higher |
| CMake | Course machine: 4.3.1. Minimum: 3.28 | `cmake --version` | `cmake version 3.28.x` or higher |

  Linux and macOS commands are shown and marked "not run on this OS". Build-time reports named in "Measurements to take" are compiler options; nothing is installed for them.
- **Source pack (optional):** every file is shown in full in this lesson. The finished code, the exercise starter and the solution are in the course repository https://github.com/Uee03/Code101 under `source/cpp/301-super-hero-to-legendary/phase-1-advanced-language/02-concepts-traits-and-crtp/` (on that page choose **Code, Download ZIP**, or run `git clone https://github.com/Uee03/Code101.git`).

## Steps

### Step 1. Create the folder
**File: terminal (not a saved file), Windows PowerShell**
```powershell
New-Item -ItemType Directory -Force -Path "$HOME/code101/cpp301/lesson02" | Out-Null
Set-Location "$HOME/code101/cpp301/lesson02"
```

**File: terminal (not a saved file), macOS/Linux**
```bash
mkdir -p "$HOME/code101/cpp301/lesson02"
cd "$HOME/code101/cpp301/lesson02"
```
Open only this folder in VS Code (**File > Open Folder...**). What you see: no output; `Get-Location` (PowerShell) or `pwd` prints a path ending in `cpp301/lesson02`.

### Step 2. Write the build recipe
Create a file `CMakeLists.txt` in this folder, paste the content below and save it.
**File: `CMakeLists.txt`**
```cmake
cmake_minimum_required(VERSION 3.28)
project(constraints LANGUAGES CXX)

# Put the finished program in build/out on every system.
set(CMAKE_RUNTIME_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/$<1:out>")

add_executable(constraints main.cpp)
target_compile_features(constraints PRIVATE cxx_std_20)
set_target_properties(constraints PROPERTIES CXX_EXTENSIONS OFF)

if(MSVC)
  target_compile_options(constraints PRIVATE /W4 /permissive-)
else()
  target_compile_options(constraints PRIVATE -Wall -Wextra -Wpedantic)
endif()
```
The same recipe as lesson 01 with the name `constraints`.

### Step 3. Write the program
Create a file `main.cpp` in the same folder and type the whole file.
**Predict before you run:** `Cell<std::string>::get()` returns `in_param_t<std::string>`. Is that a copy or a reference? And after the inner block closes, how many `Widget` objects are alive?

**File: `main.cpp`**
```cpp
#include <concepts>
#include <cstddef>
#include <iostream>
#include <string>
#include <string_view>
#include <type_traits>
#include <utility>

// 1. A constrained API: the concept says what a sensor must offer.
template <class T>
concept Sensor = requires(T sensor) {
    { sensor.read() } -> std::convertible_to<double>;
    { sensor.name() } -> std::convertible_to<std::string_view>;
};

template <Sensor S>
double average_reading(S& sensor, int samples) {
    double total = 0.0;
    for (int i = 0; i < samples; ++i) {
        total += sensor.read();
    }
    return samples > 0 ? total / samples : 0.0;
}

struct Fixed {
    double value;
    double read() { return value; }
    std::string_view name() const { return "fixed"; }
};

struct Ramp {
    double next = 1.0;
    double read() { return next++; }
    std::string_view name() const { return "ramp"; }
};

struct NoName {
    double read() { return 0.0; }
};

static_assert(Sensor<Fixed>);
static_assert(Sensor<Ramp>);
static_assert(!Sensor<NoName>);
static_assert(!Sensor<int>);

// 2. A trait that chooses a type: small trivial types by value, everything else by const reference.
template <class T>
inline constexpr bool is_cheap_to_copy_v = std::is_trivially_copyable_v<T> && sizeof(T) <= 2 * sizeof(void*);

template <class T>
using in_param_t = std::conditional_t<is_cheap_to_copy_v<T>, T, const T&>;

struct Pair {
    int a;
    int b;
};

static_assert(std::is_same_v<in_param_t<int>, int>);
static_assert(std::is_same_v<in_param_t<std::string>, const std::string&>);

template <class T>
class Cell {
public:
    explicit Cell(in_param_t<T> value) : value_{value} {}
    in_param_t<T> get() const { return value_; }

private:
    T value_;
};

// 3. The old detection idiom next to the concept that replaces it.
template <class T, class = void>
struct has_size_old : std::false_type {};

template <class T>
struct has_size_old<T, std::void_t<decltype(std::declval<const T&>().size())>> : std::true_type {};

template <class T>
concept HasSize = requires(const T& value) { value.size(); };

template <class T>
concept Printable = requires(std::ostream& out, const T& value) { out << value; };

template <class T>
concept Measurable = Printable<T> && HasSize<T>;

template <Printable T>
std::string_view kind(const T&) {
    return "printable";
}

template <Measurable T>
std::string_view kind(const T&) {
    return "printable and sized";
}

// 4. CRTP: the base adds a member function to the derived class.
template <class Derived>
class Describable {
public:
    void describe() const {
        std::cout << "I am " << static_cast<const Derived&>(*this).label() << '\n';
    }

private:
    Describable() = default;
    friend Derived;
};

struct Robot : Describable<Robot> {
    std::string_view label() const { return "robot"; }
};

template <class T>
concept Labelled = requires(const T& item) {
    { item.label() } -> std::convertible_to<std::string_view>;
};

void describe(const Labelled auto& item) {
    std::cout << "I am " << item.label() << '\n';
}

// 5. CRTP that concepts cannot replace: a per-type instance counter.
template <class Derived>
class InstanceCounter {
public:
    static std::size_t alive() noexcept { return alive_; }

protected:
    InstanceCounter() noexcept { ++alive_; }
    InstanceCounter(const InstanceCounter&) noexcept { ++alive_; }
    InstanceCounter& operator=(const InstanceCounter&) noexcept = default;
    ~InstanceCounter() { --alive_; }

private:
    inline static std::size_t alive_ = 0;
};

struct Widget : InstanceCounter<Widget> {};
struct Gadget : InstanceCounter<Gadget> {};

int main() {
    std::cout << std::boolalpha;

    Ramp ramp;
    Fixed fixed{21.5};
    std::cout << ramp.name() << " average: " << average_reading(ramp, 4) << '\n';
    std::cout << fixed.name() << " average: " << average_reading(fixed, 3) << '\n';
    std::cout << "Sensor<NoName>: " << Sensor<NoName> << '\n';

    std::cout << "int cheap to copy: " << is_cheap_to_copy_v<int> << '\n';
    std::cout << "Pair cheap to copy: " << is_cheap_to_copy_v<Pair> << '\n';
    std::cout << "std::string cheap to copy: " << is_cheap_to_copy_v<std::string> << '\n';
    Cell<int> number{7};
    Cell<std::string> text{"hello"};
    std::cout << "Cell<int> holds " << number.get() << '\n';
    std::cout << "Cell<std::string> holds " << text.get() << '\n';

    std::cout << "detector and concept agree: "
              << (has_size_old<std::string>::value == HasSize<std::string> &&
                  has_size_old<int>::value == HasSize<int>)
              << '\n';
    std::cout << "kind(42): " << kind(42) << '\n';
    std::cout << "kind(std::string): " << kind(std::string{"text"}) << '\n';

    Robot robot;
    robot.describe();
    describe(robot);

    Widget first;
    {
        [[maybe_unused]] Widget copy = first;
        [[maybe_unused]] Gadget gadget;
        std::cout << "inside: widgets " << Widget::alive() << ", gadgets " << Gadget::alive() << '\n';
    }
    std::cout << "after: widgets " << Widget::alive() << ", gadgets " << Gadget::alive() << '\n';
    return 0;
}
```
Save the file.

## Run it
Run these commands in the lesson folder (Step 1).

**File: terminal (not a saved file), Windows PowerShell, in `$HOME/code101/cpp301/lesson02`**
```powershell
cmake -S . -B build
cmake --build build
.\build\out\constraints.exe
```
**macOS/Linux** (not run on this OS):
```bash
cmake -S . -B build
cmake --build build
./build/out/constraints
```
What you see: the configure step ends with `-- Build files have been written to: ...`, the build with a line such as `constraints.vcxproj -> ...\build\out\constraints.exe` (typical). If the build stops, the compiler names the line and the failed requirement: see "Common mistakes". Expected output (typical):
```text
ramp average: 2.5
fixed average: 21.5
Sensor<NoName>: false
int cheap to copy: true
Pair cheap to copy: true
std::string cheap to copy: false
Cell<int> holds 7
Cell<std::string> holds hello
detector and concept agree: true
kind(42): printable
kind(std::string): printable and sized
I am robot
I am robot
inside: widgets 2, gadgets 1
after: widgets 1, gadgets 0
```
The ramp reads 1, 2, 3, 4 (sum 10, divided by 4 gives 2.5). The three `static_assert` lines of part 1 and the two of part 2 are checked while compiling; the output only shows what cannot be proven at compile time.

## How it works
**A concept checks syntax, never meaning.** `Sensor` says "has a `read()` that yields something convertible to `double` and a `name()` that yields something convertible to `string_view`". It cannot say "`read()` is cheap", "`read()` is thread-safe" or "`name()` never changes". Those rules belong in the documentation next to the concept and in tests. A requires-expression has four kinds of requirement:

| Kind | Example | Checks |
|---|---|---|
| Simple | `value.size();` | the expression is valid |
| Type | `typename T::value_type;` | the type exists |
| Compound | `{ item.label() } -> std::convertible_to<std::string_view>;` | valid, and the type of the result satisfies a concept (the result is tested as `decltype((expr))`) |
| Nested | `requires sizeof(T) <= 8;` | a boolean constant expression is true |

**Subsumption chooses the more specific overload.** `kind(std::string{...})` matches both overloads. `Measurable` is defined as `Printable<T> && HasSize<T>`, so it *contains* the requirements of `Printable` and the compiler prefers it: this is subsumption. It works because both overloads use the same named concepts; if you wrote the same expression twice with `requires` instead of using a concept name, the compiler could not see that one implies the other and would report an ambiguity.

**Traits compute types and constants.** `is_cheap_to_copy_v<T>` is a variable template, `in_param_t<T>` an alias template over `std::conditional_t`. They are the building blocks that `if constexpr` and concepts use. Important limit: in `template <class T> void f(in_param_t<T> x)` the compiler cannot deduce `T` (a *non-deduced context*); that is why `in_param_t` is used inside a class template, where `T` is already known.

**The old detection idiom and its replacement.** `has_size_old` is the pre-C++20 way: a primary template that says "false", a partial specialisation that says "true" when `decltype(...size())` is valid (`std::void_t` turns any list of types into `void`). `HasSize` is the same test in one line. The `static`-style check in `main` prints `true` for both on `std::string` and on `int`. Prefer the concept in new code; keep the idiom only when you must support C++17.

**CRTP (curiously recurring template pattern).** `Robot` derives from `Describable<Robot>`, so the base can call `Robot`'s `label()` through `static_cast<const Derived&>(*this)` with no virtual call. Two safety measures: the base's constructor is private and `friend Derived;` lets only the derived class construct it, so `struct Oops : Describable<Robot>` does not compile (without that, `Oops` would cast itself to `Robot` and cause undefined behaviour); and the member function body is where `Derived` is used, because `Derived` is still incomplete in the base's declarations.

**When a concept replaces CRTP.** `describe(const Labelled auto&)` does what `Describable::describe` does, works for any type with a `label()` and requires no inheritance. Use that when CRTP is only there to call a method of the derived class. Since C++23, "deducing this" (`void describe(this const auto& self)`) lets a base class get the derived type without a template parameter; it needs a recent compiler (check the cppreference C++23 table) and is not used here.

**When CRTP is still right.** `InstanceCounter<Widget>` and `InstanceCounter<Gadget>` are different classes with their own static `alive_`, and the base injects a constructor, a copy constructor and a destructor into the derived class. A concept cannot add members or behaviour to a type; it can only describe it. Standard examples are `std::enable_shared_from_this` and `std::ranges::view_interface`. The counter bases declare a copy constructor (so that copies are counted) and leave out the move constructor on purpose: a move of a `Widget` then calls the base copy constructor, which counts the new object too.

### Decision record (ADR-02): concepts for interfaces, CRTP only for injected members
- **Context:** several types must be usable by one generic algorithm, and some should also get shared member functions or counters.
- **Decision:** express the algorithm's requirements as concepts; use CRTP only when a base must add members, state or special member functions to the derived type; use plain virtual functions when the type is only known at run time.
- **Consequences:** call sites stay free of inheritance; constraint errors name the failed requirement; CRTP types are harder to read and cannot be stored in one container (every `Derived` is a different base type).

### When not to use these tools
- Do not write a concept for a template used with one type; a concept with one user is noise.
- Do not use a concept to check run-time facts or semantics ("sorted", "thread-safe").
- Do not use CRTP only for code reuse of free functions; a function template is simpler.
- Do not use `in_param_t`-style traits as a performance claim: whether a small type is faster by value depends on the ABI and on the call; measure (lesson 06) and prefer what the C++ Core Guidelines say (F.16) unless a measurement disagrees.

### Failure modes to review
- Constraints that are too weak (accept a type that then fails deep inside the template) or too strong (reject types that would work); test both with `static_assert(Concept<T>)` and `static_assert(!Concept<U>)`, as the program does.
- Changing a published concept breaks every caller: it is part of the API.
- Two overloads with equivalent but separately written constraints are ambiguous.
- CRTP: `class Cat : Describable<Dog>` (wrong argument), using `Derived` members in the base's data members, and slicing through a base reference. The private constructor plus `friend Derived` stops the first.
- Non-deduced contexts (`in_param_t<T>` in a function parameter) surprise callers.

### Measurements to take
- Compile time with and without heavy concepts: Clang `-ftime-trace`, GCC `-ftime-report`, MSVC `/Bt+`.
- Diagnostic quality: deliberately pass a wrong type and keep the compiler's message in your review notes; a concept that gives a clear message is doing its job.
- Run-time effect of by-value versus by-reference parameters: a benchmark per lesson 06, never an assumption.

## Try it
All three rungs use a second folder, `try02`, next to `lesson02`. Create it and save the two files of Rung 1 in it (type them from this page; the same files are in the course repository under `exercise/starter/`).

**File: terminal (not a saved file), Windows PowerShell**
```powershell
New-Item -ItemType Directory -Force -Path "$HOME/code101/cpp301/try02" | Out-Null
Set-Location "$HOME/code101/cpp301/try02"
```

**File: terminal (not a saved file), macOS/Linux**
```bash
mkdir -p "$HOME/code101/cpp301/try02"
cd "$HOME/code101/cpp301/try02"
```
The folder must directly contain `CMakeLists.txt`.

### Rung 1. Guided practice
Write the `Resettable` concept (a type with a member `reset()` returning `void`) and constrain `reset_all` with it.

**File: `try02/CMakeLists.txt`**
```cmake
cmake_minimum_required(VERSION 3.28)
project(resettable LANGUAGES CXX)

# Put the finished program in build/out on every system.
set(CMAKE_RUNTIME_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/$<1:out>")

add_executable(resettable main.cpp)
target_compile_features(resettable PRIVATE cxx_std_20)
set_target_properties(resettable PROPERTIES CXX_EXTENSIONS OFF)

if(MSVC)
  target_compile_options(resettable PRIVATE /W4 /permissive-)
else()
  target_compile_options(resettable PRIVATE -Wall -Wextra -Wpedantic)
endif()
```

**File: `try02/main.cpp` (starter)**
```cpp
#include <concepts>
#include <iostream>
#include <vector>

// Goal: a concept Resettable (a type with a member reset() that returns void)
// and a function reset_all that accepts only vectors of Resettable items.

// TODO 1: replace `true` with a requires-expression.
template <class T>
concept Resettable = true;

// TODO 2: constrain reset_all with Resettable and call reset() on every item.
template <class T>
void reset_all(std::vector<T>& items) {
    (void)items;
}

struct Counter {
    int value = 5;
    void reset() { value = 0; }
};

struct Label {
    int id = 1;
};

// TODO 3: when the concept works, remove the comment marks so that the compiler checks it.
// static_assert(Resettable<Counter>);
// static_assert(!Resettable<Label>);

int main() {
    std::vector<Counter> counters(3);
    reset_all(counters);
    std::cout << "values after reset: " << counters[0].value << counters[1].value << counters[2].value << '\n';
    return 0;
}
```
The untouched starter prints `values after reset: 555`. Target output:
```text
values after reset: 000
```
Build and run in `try02` (first with the untouched starter, then after you finish the three TODOs and save):

**File: terminal (not a saved file), Windows PowerShell, in `$HOME/code101/cpp301/try02`**
```powershell
cmake -S . -B build
cmake --build build
.\build\out\resettable.exe
```
**macOS/Linux** (not run on this OS): the same two `cmake` lines, then `./build/out/resettable`. If a `static_assert` you enabled fails, the build stops with `static assertion failed` and the line of the assertion.

### Rung 2. Change the behaviour
In the finished `lesson02` program (edit `$HOME/code101/cpp301/lesson02/main.cpp`, then run `cmake --build build` and the program as in "Run it") add a third type `Drone` with a `label()` that returns `"drone"`. Call `describe(drone)`. Then try `drone.describe()` and explain the compiler error. Which of the two designs needed no change to existing code when `Drone` was added, and what would you have to write for the CRTP route?

### Rung 3. Stretch (optional)
`InstanceCounter` is not thread-safe: two threads that create `Widget` objects race on `alive_`. Write down two ways to fix it (a different type for `alive_`, or a different design) and the cost of each. Lesson 05 gives you the tools.

<details><summary>Solution for Rung 1</summary>

A compound requirement checks that the call is valid and that its type is `void`; `reset_all` uses the concept name instead of `class`.

**File: `exercise/solution/main.cpp`**
```cpp
#include <concepts>
#include <iostream>
#include <vector>

// Goal: a concept Resettable (a type with a member reset() that returns void)
// and a function reset_all that accepts only vectors of Resettable items.

template <class T>
concept Resettable = requires(T item) {
    { item.reset() } -> std::same_as<void>;
};

template <Resettable T>
void reset_all(std::vector<T>& items) {
    for (auto& item : items) {
        item.reset();
    }
}

struct Counter {
    int value = 5;
    void reset() { value = 0; }
};

struct Label {
    int id = 1;
};

static_assert(Resettable<Counter>);
static_assert(!Resettable<Label>);

int main() {
    std::vector<Counter> counters(3);
    reset_all(counters);
    std::cout << "values after reset: " << counters[0].value << counters[1].value << counters[2].value << '\n';
    return 0;
}
```
`CMakeLists.txt` is identical to the starter's. Rung 2 hint: `drone.describe()` fails because `Drone` does not derive from `Describable<Drone>`; the free function needs only `label()`.
</details>

## Check yourself
1. Name one thing a concept cannot check.
   <details><summary>Answer</summary>Meaning: complexity, thread-safety, ordering, or that two functions agree. It checks that expressions are valid and that types fit.</details>
2. Predict: why does `kind(std::string{"text"})` pick the "printable and sized" overload and not report an ambiguity?
   <details><summary>Answer</summary><code>Measurable</code> is defined with <code>Printable</code> inside it, so its constraint subsumes <code>Printable</code>'s and the more constrained overload wins.</details>
3. Why is `Describable`'s constructor private with `friend Derived`?
   <details><summary>Answer</summary>So that only the intended derived class can inherit from <code>Describable&lt;Derived&gt;</code>; a wrong derived type would be cast to a type it is not.</details>
4. What can `InstanceCounter` do that a concept cannot?
   <details><summary>Answer</summary>Add state and special member functions (a per-type counter, constructors, a destructor) to the derived class.</details>
5. Why can the compiler not deduce `T` from a call `f(x)` for `template <class T> void f(in_param_t<T>)`?
   <details><summary>Answer</summary><code>in_param_t&lt;T&gt;</code> is an alias for <code>std::conditional_t&lt;...&gt;</code>, a non-deduced context; the compiler cannot work backwards from the result type to <code>T</code>.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| Typical message: "constraints not satisfied" with a note naming the failed requirement (for example "the required expression 'sensor.name()' is invalid") | The argument type lacks a member the concept needs | Read the note below the first line: it names the requirement; add the member or pick another type |
| Typical message: "call of overloaded 'kind(...)' is ambiguous" | The two overloads use equivalent constraints written separately, so neither subsumes the other | Build the stricter concept from the looser one by name (`Printable<T> && HasSize<T>`) |
| Typical message: "'Describable<Robot>::Describable()' is private within this context" | A class other than `Robot` derives from `Describable<Robot>` | Derive each class from `Describable<Itself>` |
| Typical message: "could not deduce template argument for 'T'" | Calling a function whose parameter is `in_param_t<T>` without naming `T` | Write `f<int>(5)` or move the trait inside a class template |
| Output `values after reset: 555` | You ran the unfinished starter | Finish the TODOs and rebuild |
| `cmake` cannot find `CMakeLists.txt` | The terminal is in the wrong folder | `Set-Location "$HOME/code101/cpp301/lesson02"` (or `cd`) |

## Best practice
Constrain templates with concepts so that requirements are stated at the interface, and keep each concept small and named for the role it describes. Source: [C++ Core Guidelines, T.10 and T.11](https://isocpp.github.io/CppCoreGuidelines/CppCoreGuidelines#t10-specify-concepts-for-all-template-arguments); reference: [cppreference: constraints and concepts](https://en.cppreference.com/w/cpp/language/constraints) and [type traits](https://en.cppreference.com/w/cpp/header/type_traits).

## Going further
- [cppreference: the standard concepts library](https://en.cppreference.com/w/cpp/concepts) (`std::regular`, `std::invocable`, ...): reuse them before writing your own.
- [cppreference: explicit object parameter ("deducing this")](https://en.cppreference.com/w/cpp/language/member_functions#Explicit_object_parameter) for the C++23 replacement of the simplest CRTP uses.
- Capstone use of constrained, mockable seams: the `Transport` interface in the [desktop-cpp capstone, phase 2](../../../../capstones/desktop-cpp/tutorials/phase-2-http/02-http-and-json-client.md).

## Summary
- You wrote and tested a concept-constrained API and knew what a concept cannot promise.
- You wrote a selecting trait and replaced a `void_t` detector with a concept.
- You predicted the overload the compiler picks and why.
- You compared CRTP with a concept and named the job only CRTP can do.

## Next lesson
[03. Coroutines](03-coroutines.md): suspend and resume functions, write a generator and a task type, and learn the lifetime rules that make coroutines easy to get wrong.
