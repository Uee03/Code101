# C glossary

Definitions follow the first introduction in the 101 lessons.

## 01. Hello, C: install and first program

- **compiler:** A tool that translates your C source file into a program the computer can run.
- **terminal:** A window where you type commands and press Enter.
- **prompt:** The text before the typing area; not part of a command.
- **editor:** An application for writing and saving text files.
- **PATH:** The list of folders where the operating system looks for commands.
- **MSYS2 / gcc:** A free collection of developer tools for Windows / the GNU C compiler it installs.
- **Developer PowerShell for VS:** A PowerShell window, installed with Visual Studio or its Build Tools, in which the Microsoft `cl` compiler is found; a normal PowerShell does not know `cl`.
- **function:** A named block of steps; every C program starts in `main`.
- **string:** Text in double quotes, such as `"Hello"`.
- **escape sequence:** A backslash code inside text, such as `\n` for a new line.
- **standard input/output library:** The ready-made tools in `<stdio.h>`, such as `printf`.
- **building / compiling / running:** Translating the source into a program file / the translation step / starting the program.

## 02. Types, printf and scanf

- **variable:** A named place in memory that holds a value.
- **type:** The kind of value a variable holds (`int`, `double`, `char`).
- **declaration:** The line that creates a variable: type, name, first value.
- **const:** Marks a value that may not change after it is set.
- **format string / format code:** The first text of `printf`, with `%` holes filled by the following values.
- **address (first mention):** Where a variable lives in memory; `&x` is the address of `x`.
- **integer division:** Dividing two `int` values drops the fraction (`7 / 2` is 3).
- **remainder:** What is left after integer division; the `%` operator (`7 % 2` is 1).

## 03. Making decisions

- **condition:** A question whose answer is true or false.
- **comparison operators:** `==`, `!=`, `<`, `<=`, `>`, `>=`.
- **logical operators:** `&&` (and), `||` (or), `!` (not).
- **switch / case / break / default:** Choose between fixed whole-number values; `break` leaves the switch.

## 04. Loops

- **loop:** A block of statements repeated while a condition stays true.
- **for / while / do ... while:** The three loop forms; `do ... while` always runs at least once.
- **`i++`, `i--`, `+=`:** Add 1, subtract 1, add to a variable.
- **break / continue:** Leave the loop / skip to the next round.
- **endless loop:** A loop whose condition never becomes false; stop it with Ctrl+C.

## 05. Functions

- **return type / parameter / argument:** The kind of value handed back / an input name in the definition / the value given in a call.
- **caller:** The code that calls a function.
- **prototype:** A function's first line followed by `;`, announcing it before it is defined.
- **pass by value:** The function receives a copy of each argument.
- **local variable:** A variable that exists only inside one function call.

## 06. Arrays and strings

- **array / index:** A row of same-type boxes under one name / the box number, counting from 0.
- **undefined behaviour:** A mistake for which C promises nothing (crash, garbage or apparent success).
- **`#define`:** Gives a name to a value before compiling.
- **terminator (`'\0'`):** The character with code 0 that ends a string.
- **cast:** Converts a value to another type on purpose, e.g. `(double)n`.
- **`fgets`:** Reads one line, never more than the size given.

## 07. Pointers

- **pointer:** A variable that holds an address.
- **dereference:** Following a pointer to the value it points to (`*p`).
- **`NULL`:** The pointer value that points nowhere.
- **`const` pointer parameter:** A promise that the function will only read through the pointer.

## 08. Structs

- **struct / field:** A record that bundles related values / one value inside it.
- **`typedef`:** Gives a type a new name.
- **`.` and `->`:** Field access on a variable / through a pointer.

## 09. Headers and multiple files

- **header file (`.h`) / source file (`.c`):** Declarations that other files include / the file with the function bodies.
- **include guard:** `#ifndef` / `#define` / `#endif` around a header so it is processed once.
- **object file (`.o`) / linker:** A compiled but unlinked piece / the tool that joins pieces into a program.
- **Makefile / rule / target:** A file of build rules / `target: dependencies` plus a command / the file a rule makes.

## 10. Memory and common bugs

- **dynamic memory / heap / stack:** Memory rented while the program runs / where `malloc` memory lives / memory C manages automatically for local variables.
- **`malloc`, `realloc`, `free`:** Ask for memory, resize it, give it back.
- **`sizeof`:** The size in bytes of a type or value.
- **dangling pointer:** A pointer that still holds the address of freed memory.
- **memory leak / use after free / double free / buffer overflow:** Forgetting to free / using freed memory / freeing twice / writing past the end of a block.
- **AddressSanitizer:** A compiler option (`-fsanitize=address`) that inserts memory checks.

## 11. Files

- **file handle (`FILE *`):** The connection between a program and a file.
- **modes `"r"`, `"w"`, `"a"`:** Read / write (empties the file) / append.
- **`sscanf` / `fscanf`:** `scanf` that reads from a string / from a file.

## 12. Project: expense tracker

- **conditional operator (`?:`):** `condition ? a : b` gives `a` when true, otherwise `b`.
- **`static` function:** A function only its own file can use.
- **`size_t`:** The unsigned whole-number type C uses for sizes and counts.
- **CMake:** A tool that reads `CMakeLists.txt` and writes the build files for your compiler.

# C 201 glossary

Definitions follow the first introduction in the 201 lessons.

## 01. Dynamic arrays and linked lists

- **growable array / length / capacity:** An array that reallocates when full / how many items it holds / how many fit before the next growth.
- **amortised cost:** The average cost per operation over many operations; doubling the capacity makes a push cheap on average although an occasional push copies everything.
- **linked list / node / head:** Items stored in separate blocks, each pointing to the next / one such block / the pointer to the first node.
- **`Node **link`:** A pointer to the pointer that points at the current node; overwriting `*link` unlinks a node without a special case for the first one.
- **`memmove`:** Copies bytes like `memcpy` but is allowed when source and destination overlap.
- **`SIZE_MAX`:** The largest value of `size_t`; used to check a size computation before it can wrap.
- **cache:** Fast memory inside the processor; neighbouring items in an array are loaded together, which is why arrays beat lists in most programs.

## 02. Hash tables

- **hash function:** Turns a key into a number; the same key always gives the same number.
- **bucket / chain / collision:** One slot of the bucket array / the entries that share a bucket, linked together / two keys that land in the same bucket.
- **separate chaining / open addressing:** Colliding entries hang off the bucket / colliding entries go to the next free slot of the same array.
- **linear probing:** Open addressing that tries the next slot, then the next, wrapping around.
- **load factor:** Entries divided by buckets; the table grows when it passes a limit (here three quarters).
- **FNV-1a:** A short, simple hash function; not safe against keys chosen by an attacker.
- **`strtok`:** Splits a string into tokens by writing `'\0'` into it; keeps hidden state, so it is not safe for two users at once.

## 03. Error-handling patterns

- **status enum:** An `enum` returned by a function that names why it failed, with 0 meaning success.
- **`errno` / `ERANGE`:** The C library's error-number variable, valid only right after a call that reported failure / the value `strtol` sets for a number that is too big.
- **`goto cleanup`:** Jumping forward to one label at the end of a function that releases every resource, so no error path forgets one.
- **ownership contract:** A comment on a function that says who must free what.

## 04. Modules and opaque types

- **module / contract:** A header plus a source file with a clear job / what the header promises callers.
- **opaque type / incomplete type:** A struct declared in the header without its fields, so callers can hold a pointer but cannot look inside / a type whose layout the compiler has not seen yet.
- **forward declaration:** `typedef struct Stack Stack;` announces a struct before it is defined.
- **namespace prefix:** C has one global namespace, so every public name starts with the module name (`stack_push`).
- **RPN (reverse Polish notation):** Writing the operator after its numbers (`3 4 +`).

## 05. Undefined behavior

- **undefined / unspecified / implementation-defined behavior:** The standard makes no requirement / one of several valid results without documentation / the compiler must choose and document.
- **signed overflow:** An `int` operation whose result does not fit; undefined, unlike unsigned wrap-around.
- **strict aliasing:** The rule that an object may be read only through its own type (or `char`); `memcpy` is the safe way to reinterpret bytes.
- **function pointer:** A variable that holds a function, written `ReturnType (*name)(parameters)`.
- **`_Static_assert`:** A check the compiler makes while compiling.

## 06. Sanitizers and Valgrind

- **sanitizer:** Checks the compiler inserts into your program (`-fsanitize=...`).
- **AddressSanitizer (ASan) / UBSan / LeakSanitizer:** Finds bad memory accesses / finds undefined arithmetic and similar / lists memory that was never freed.
- **red zone:** Poisoned bytes around each block that make an overflow detectable.
- **Valgrind (Memcheck):** Runs an unmodified program on a simulated processor and checks memory use; finds uninitialised reads.
- **stack trace:** The list of function calls that led to a point.

## 07. Unit testing with a tiny harness

- **unit test / test suite / check:** A small program that calls one function and compares the result / the set of tests / one comparison inside a test.
- **test harness:** The code that runs tests and reports results (here `minitest.h`).
- **macro / stringify (`#x`):** Text the preprocessor pastes in before compiling / turns a macro argument into a string.
- **`__FILE__`, `__LINE__`:** The current file name and line, filled in where a macro is used.
- **CTest:** CMake's test runner; a test passes when the program exits with status 0.
- **edge case:** An input at the border of what is allowed (empty, blank, largest, one too many).

## 08. Static analysis and warnings

- **static analysis:** Finding bugs by reading the source, without running it.
- **false positive / false negative:** A report about code that is fine / a real bug that is not reported.
- **fall-through:** A `case` that runs on into the next because it has no `break`.
- **`-Werror`:** Makes the compiler treat warnings as errors.
- **clang-tidy / cppcheck / `-fanalyzer` / `/analyze`:** Four analysers: LLVM's checker, a separate checker, GCC's path analyser, Microsoft's analyser.
- **suppression:** A marked exception to a check, always with a written reason.

## 09. File formats

- **file format / magic number / version:** The agreed layout of a file / fixed first bytes that identify the format / a number that tells a reader how to read the rest.
- **byte order (endianness) / little-endian / big-endian:** Which byte of a number comes first / least significant first / most significant first.
- **padding:** Unused bytes the compiler adds inside a struct for alignment; it is why a struct is never written to a file with one `fwrite`.
- **serialisation:** Turning in-memory data into bytes field by field.
- **truncated file / trailing data:** A file shorter than its header promises / bytes after the last record.
- **binary mode (`"rb"`, `"wb"`):** Opens a file without newline translation; required for binary data on Windows.

## 10. A window and an event loop with SDL3

- **event / event loop:** Something that happened (a key, a click, a resize) / the loop that waits for events, reacts and redraws.
- **SDL / renderer:** A C library for windows, input and simple drawing / the object that draws into a window.
- **dirty flag:** A variable that says "something changed, draw again".
- **polling / waiting loop:** Asking for events all the time (games) / sleeping until one arrives (tools).
- **model / view / controller:** The data and rules / the drawing / the reaction to input.
- **vcpkg (manifest mode) / CMake preset:** A C library manager driven by a `vcpkg.json` file / a named configuration in `CMakePresets.json`.
- **contrast ratio (WCAG):** How different two colours are in brightness; 4.5:1 is the minimum for body text.

## 11. Project: Dot Pad

- **all-or-nothing load:** Reading into a private copy and replacing the real data only when the whole file is valid.
- **sanitizer preset:** A CMake preset that turns on the sanitizer flags for every target.

