# C++ glossary

Definitions follow the first introduction in the 101 lessons.

## 01. Hello, C++

- **terminal:** A window for typing commands and pressing Enter.
- **prompt:** The text before your cursor; not part of a command.
- **current folder:** The folder a command works in.
- **compiler:** A tool that translates source text into a program the processor can run.
- **CMake:** A build tool that reads `CMakeLists.txt` and drives the compiler on any operating system.
- **configure (CMake):** The first CMake command: reads the recipe and prepares the `build` folder.
- **build:** The second command: runs the compiler and linker to create the program.
- **linker:** The step that joins compiled pieces into one program.
- **editor:** An application for writing and saving text files.
- **source file:** A text file of program instructions; C++ source files end in `.cpp`.
- **header:** A file of declarations you include, such as `<iostream>`.
- **function:** A named block of instructions; every program starts at `main`.
- **namespace:** A family name for names; `std::` means the standard library.
- **string literal:** Text between double quotes in the source.
- **statement:** An instruction that ends with a semicolon.
- **warning:** A compiler message that does not stop the build but points at something probably wrong.

## 02. Types and output

- **variable:** A named place in memory with a type and a value.
- **type:** The kind of value a variable holds, such as `int` or `double`.
- **brace initialisation:** Giving a variable its starting value with `{ }`; it refuses narrowing conversions.
- **const:** Marks a value that never changes after it is set.
- **assignment:** Storing a new value in a variable with `=`.
- **sticky (stream manipulator):** A setting such as `std::fixed` that stays on for later output.
- **narrowing conversion:** A conversion that could lose information, for example `double` to `int`.

## 03. Input and decisions

- **standard input stream (`std::cin`):** What the user types in the terminal.
- **failed state:** The condition of a stream after a read did not work.
- **condition:** A true-or-false test.
- **comparison operators:** `<`, `>`, `<=`, `>=`, `==`, `!=`.
- **logical operators:** `&&` (and), `||` (or), `!` (not).
- **magic constant:** A bare number in code whose meaning is not named.

## 04. Loops

- **loop:** Code that repeats.
- **iteration:** One pass through a loop's block.
- **infinite loop:** A loop whose condition never becomes false; stop it with Ctrl+C.
- **range-based for:** A loop that visits each item of a container or string.
- **off-by-one error:** A loop that runs one time too few or too many.

## 05. Functions and references

- **return type, parameter, argument, body:** The output type, the named inputs, the actual values given in a call, and the code inside the braces.
- **pass by value:** The function gets its own copy.
- **struct:** A new type that bundles named values (its members).
- **void:** The return type of a function that returns nothing.
- **reference:** Another name for an existing variable; `double&`.
- **const reference:** A read-only reference, `const std::string&`, which avoids a copy.

## 06. Strings and vectors

- **std::string:** A type that owns and grows text.
- **position / index:** A place in a string or vector, counting from 0.
- **npos:** The special value `find` returns when nothing matches.
- **std::size_t:** The whole-number type used for sizes and positions.
- **std::vector:** A list of items of one type that grows on demand.
- **undefined behaviour:** A bug that the language does not promise to report; the program may crash or appear to work.

## 07. Maps and algorithms

- **std::map:** A container of unique keys, kept sorted, each with a value.
- **key / value:** The lookup name and what is stored under it.
- **structured binding:** `[word, count]`: names for the parts of a pair.
- **auto:** Lets the compiler work out a type.
- **iterator:** A marker pointing at an item; `begin()` is the first, `end()` is just past the last.
- **algorithm:** A ready-made operation on a range, such as `std::sort`.

## 08. Pointers and references

- **address:** Where an item lives in memory.
- **pointer:** A variable that holds an address; `int*`.
- **dereference:** Using `*pointer` to reach the value at the address.
- **nullptr:** The pointer value that points at nothing.
- **dangling pointer:** A pointer to something that no longer exists.
- **non-owning (borrowed) pointer:** A pointer that only looks; someone else owns the object.

## 09. Classes and RAII

- **class:** A type with private data and member functions that protect its rules.
- **member function:** A function that belongs to a class.
- **invariant:** A rule that must always hold for an object.
- **constructor:** The function that sets up an object; same name as the class.
- **member initialiser list:** `: owner_{owner}`, which sets members while the object is built.
- **explicit:** Stops a one-argument constructor being used for accidental conversions.
- **const member function:** A member function that promises not to change the object.
- **destructor:** The function `~Name()` that runs automatically when an object's scope ends.
- **scope:** The region of code between braces in which a name exists.
- **RAII:** Resource Acquisition Is Initialisation: take a resource in the constructor, give it back in the destructor.

## 10. Smart pointers

- **free store (heap):** Memory whose lifetime is chosen while the program runs.
- **std::unique_ptr:** A smart pointer that is the single owner of an object and deletes it when destroyed.
- **std::make_unique:** Creates an object and returns the `unique_ptr` that owns it.
- **ownership:** The responsibility to clean up an object.
- **std::move:** Hands ownership to someone else; the source becomes empty.

## 11. Files and errors

- **std::ofstream / std::ifstream:** Streams that write to or read from a file.
- **relative path:** A file name looked up from the current folder.
- **exception:** An error object that is thrown and travels outward to a matching `catch`.
- **throw / try / catch:** Raise an exception, guard code, handle an exception.
- **std::runtime_error:** The standard exception type for failures found while running.

## 12. Project: expense tracker

- **include guard (`#pragma once`):** Makes a header be read only once.
- **linker error:** A build error when a promised function has no body in any compiled file.
- **std::istringstream:** A stream that reads from a string.
- **std::ostringstream:** A stream that writes into a string.
- **anonymous namespace:** `namespace { ... }`: helpers private to one file.
- **command loop:** A loop that reads a command, runs it and repeats.

# Level 201 terms

Definitions follow the first introduction in the 201 lessons.

## 201-01. Optional, variant and structured bindings

- **std::optional:** A type that holds either a value or nothing; the standard way to say "a result may be missing".
- **std::nullopt:** The value that means "no value inside" an optional.
- **std::variant:** A type that holds exactly one value out of a fixed list of types and always knows which one.
- **std::visit:** Calls the right function for whichever type a variant currently holds.
- **visitor:** An object with one call operator for each type a variant can hold.
- **if with initializer:** `if (init; condition)`: declares a variable that exists only inside the `if` statement.

## 201-02. Views: string_view and span

- **view:** An object that looks at data owned by someone else, without copying it.
- **std::string_view:** A pointer plus a length that refers to characters owned elsewhere.
- **std::span:** A pointer plus a count that refers to a run of items in an array or vector.
- **dangling view:** A view whose owner has been destroyed; using it is undefined behaviour.

## 201-03. STL algorithms and ranges

- **range:** Anything you can loop over, such as a vector or a string; range algorithms take the whole range.
- **projection:** A function (often a member pointer) that an algorithm applies to each element before comparing or testing it.
- **lambda:** A small unnamed function written where it is used, such as `[](int x) { return x > 0; }`.
- **lazy view:** A view such as `views::filter` that does its work only when you iterate it.
- **pipeline:** Views joined with `|`, read left to right.
- **erase-remove idiom:** The old two-step way to delete matching elements; `std::erase_if` does it in one call.

## 201-04. Templates and concepts

- **template:** Code with type placeholders that the compiler turns into real code for each type you use.
- **instantiation:** The compiler generating the real code for one set of template arguments.
- **concept:** A named requirement on a type, such as "can be printed" or "is a number".
- **requires clause:** Text after a template header that states the concepts its arguments must satisfy.
- **if constexpr:** An `if` decided at compile time; the branch not taken is not compiled.
- **class template:** A template that produces classes, such as `std::vector<T>`.

## 201-05. Move semantics and smart pointers

- **lvalue and rvalue:** A named object that lives on, and a temporary that is about to disappear.
- **move:** Handing a resource to a new owner and leaving the old one valid but empty.
- **moved-from object:** An object whose resources were moved away; you may assign to it or destroy it but not rely on its value.
- **move constructor:** The constructor `T(T&&)` that takes over the resources of a temporary or an object marked with `std::move`.
- **noexcept:** A promise that a function never throws; containers rely on it to move instead of copy.
- **rule of zero / rule of five:** Declare none of the five special member functions when members manage themselves; otherwise decide each of the five.
- **custom deleter:** A callable given to `unique_ptr` that releases a resource other than plain memory.
- **std::shared_ptr:** A smart pointer with a counter that lets several owners share one object.
- **std::weak_ptr:** A non-owning observer of a shared object; `lock()` gives a `shared_ptr` while the object is alive.
- **reference cycle:** Two objects that own each other through `shared_ptr`; neither is ever destroyed.

## 201-06. Errors: exceptions and std::expected

- **std::expected:** A C++23 type that holds either a value or an error; `tl::expected` offers the same in C++20.
- **monadic operations:** `transform`, `and_then` and `or_else`: ways to chain steps that may fail.
- **exception safety guarantee:** What a function promises when it fails: basic (no leaks), strong (nothing changed) or no-throw.
- **stack unwinding:** Destroying local objects, in reverse order, while an exception travels to its `catch`.
- **feature-test macro:** A macro such as `__cpp_lib_expected` that tells whether the compiler's library has a feature.

## 201-07. Dependencies and CMake presets with vcpkg

- **package manager:** A tool that fetches and builds the libraries a project needs.
- **vcpkg:** Microsoft's open-source package manager for C and C++ libraries.
- **manifest (`vcpkg.json`):** The file in which a project lists its libraries.
- **baseline (`builtin-baseline`):** A commit of the vcpkg catalogue that fixes the version of every package.
- **triplet:** The name that selects CPU, operating system and how libraries are linked, such as `x64-linux`.
- **CMake preset:** A named set of configure, build or test options stored in `CMakePresets.json`.
- **toolchain file:** A CMake file that teaches CMake about extra tools; vcpkg's one makes `find_package` find vcpkg libraries.
- **target (CMake):** A thing CMake builds (a library or program) together with the options it passes on to its users.
- **static library:** A library whose code is copied into the program at link time.
- **raw string literal:** `R"(...)"`: text in which quotes and backslashes need no escaping.

## 201-08. Unit tests and sanitizers

- **unit test:** A small automatic check that calls one piece of code with known input and compares the answer.
- **Catch2:** A C++ test framework with `TEST_CASE`, `REQUIRE`, `CHECK`, `SECTION` and `GENERATE`.
- **CTest:** CMake's test runner; `ctest` lists and runs the registered tests.
- **fixture, section:** Shared set-up for several checks; in Catch2 a `SECTION` runs in a fresh pass through its test case.
- **sanitizer:** A compiler option that adds run-time checks to find a class of bugs.
- **AddressSanitizer:** The sanitizer that finds out-of-bounds access, use after free and (with LeakSanitizer) leaks.
- **UndefinedBehaviorSanitizer:** The sanitizer that reports things such as signed overflow and null dereference.
- **test first:** Writing a failing test before the code that makes it pass.

## 201-09. SQLite from C++

- **SQLite:** A database engine in a library, stored in one file, with no server.
- **prepared statement:** SQL text compiled once, with placeholders for values.
- **bound parameter:** A value given to a placeholder separately from the SQL text, so it can never be read as SQL.
- **SQL injection:** An attack in which user text pasted into SQL changes what the SQL does.
- **transaction:** A group of changes that either all happen or none do.
- **constraint:** A rule such as `NOT NULL` or `CHECK` that the database enforces itself.
- **rollback:** Undoing the changes of an unfinished transaction.
- **in-memory database:** A database (`:memory:`) that lives only as long as its connection.

## 201-10. A desktop window with Dear ImGui

- **immediate-mode GUI:** A toolkit in which your code describes the whole screen every frame and widgets return their result at once.
- **retained-mode GUI:** A toolkit in which you build widget objects once and they keep their own state.
- **frame loop:** The loop that reads events, draws one frame and repeats.
- **model and view:** Keeping the data and its rules (model) apart from the code that draws them (view).
- **widget ID:** The name Dear ImGui uses to tell widgets apart, built from labels and `PushID`.
- **display scale:** The factor by which the operating system enlarges the interface on high-resolution or zoomed screens.
- **accessibility tree:** The description of a window's widgets that screen readers use; Dear ImGui does not provide one.
- **RAII wrapper (C library):** A small class that acquires a C resource in its constructor and releases it in its destructor.

## 201-11. Project: Pocket Notes

- **layer:** A part of a program that may use the layers below it but not the ones above.
- **core library:** The part of an application with no window code, so tests can use it alone.
- **error translation:** Turning an internal error into the sentence a person should read, at the outermost layer.
- **overlay (exercise):** An exercise folder that holds only the files to put on top of a copy of the finished project.

