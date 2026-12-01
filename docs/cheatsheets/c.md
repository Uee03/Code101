# C cheat sheet

> **Written for:** C17 (`-std=c17`, MSVC `/std:c17`), CMake 3.21 or newer, gcc 11+ (any recent gcc, clang or MSVC 2019 16.8+ works). Level 201 desktop: SDL3 3.2.0 or newer through vcpkg manifest mode. Official docs: [cppreference C](https://en.cppreference.com/w/c), [GCC manual](https://gcc.gnu.org/onlinedocs/), [CMake docs](https://cmake.org/cmake/help/latest/), [AddressSanitizer](https://clang.llvm.org/docs/AddressSanitizer.html), [SDL3 wiki](https://wiki.libsdl.org/SDL3/FrontPage).

## Build and check

| I want to | Command |
|-----------|---------|
| Build one file (gcc/clang) | `gcc -std=c17 -Wall -Wextra -Wpedantic -o app main.c` |
| Build several files | `gcc -std=c17 -Wall -Wextra -o app main.c expense.c` (list every `.c`) |
| Build with MSVC (Developer PowerShell) | `cl /nologo /std:c17 /W4 /D_CRT_SECURE_NO_WARNINGS /Fe:app.exe main.c` |
| Static analysis | `gcc -fanalyzer ...`, `cppcheck --enable=warning,style,portability --std=c11 ...` |
| CMake project | `cmake -S . -B build`, `cmake --build build`, or `cmake --preset default` then `cmake --build --preset default` |
| Sanitizer build and tests | `cmake --preset asan`, `cmake --build --preset asan`, `ctest --test-dir build/asan -C Debug --output-on-failure` |
| Leaks/invalid reads without rebuilding | Valgrind (Linux) |

## Syntax and idioms

```c
#include <stdio.h>
#include <stdlib.h>
#include <string.h>

typedef struct { char name[32]; double amount; } Expense;

int add(int a, int b);                                  // prototype before use (in a header)

int main(void) {
    char line[64];
    if (fgets(line, sizeof line, stdin) == NULL) return 1;   // bounded input; never gets()
    line[strcspn(line, "\n")] = '\0';                          // strip the newline
    int *p = malloc(10 * sizeof *p);
    if (p == NULL) return 1;                                   // always check
    p[0] = 42;
    free(p); p = NULL;                                         // one free per malloc
    printf("%s %.2f\n", line, 3.5);                            // %d int, %f/%.2f double, %s string, %zu size_t
    return 0;
}
```

| Need | Rule |
|------|------|
| Strings | `char[]` ending in `'\0'`; `strlen`, `strcmp`, `snprintf` (not `strcpy` into small buffers) |
| Pointers | `&x` address, `*p` value, `p->field` for struct pointers, `.` for struct values |
| Ownership | Document who frees; the allocator frees what it allocated |
| Errors | Return a status code, put results in out-parameters; check every `fopen`, `malloc`, `scanf` |
| Headers | `#pragma once` or include guards; declarations in `.h`, definitions in `.c` |
| Undefined behaviour | Out-of-bounds, use after free, signed overflow, uninitialised reads: build with `-fsanitize=address,undefined` |

## Common mistakes

> - **`gcc` is not recognized**: redo the PATH step, then open a new terminal.
> - **`undefined reference to 'rectangle_area'`**: the linker needs every `.c` file on the command line (or in `CMakeLists.txt`).
> - **`implicit declaration of function`**: add the prototype or the `#include`.
> - **Segmentation fault**: you used a pointer that is `NULL` or already freed; set it and check it.
> - **`%d` with a `double`** (`-Wformat` warning): use `%f` / `%.2f`.

**Learn it:** [Hello, C](../../tutorials/c/101-zero-to-hero/phase-1-foundations/01-hello-c.md), [Pointers](../../tutorials/c/101-zero-to-hero/phase-2-building-blocks/07-pointers.md), [Headers and multiple files](../../tutorials/c/101-zero-to-hero/phase-2-building-blocks/09-headers-and-multiple-files.md), [Memory and bugs](../../tutorials/c/101-zero-to-hero/phase-3-real-programs/10-memory-and-bugs.md), [Undefined behavior](../../tutorials/c/201-hero-to-super-hero/phase-2-safety-and-tools/05-undefined-behavior.md), [Sanitizers and Valgrind](../../tutorials/c/201-hero-to-super-hero/phase-2-safety-and-tools/06-sanitizers-and-valgrind.md), [Window and event loop with SDL3](../../tutorials/c/201-hero-to-super-hero/phase-3-desktop/10-window-and-event-loop-sdl3.md). Terms: [C glossary](../../tutorials/c/GLOSSARY.md). Track guide: [C README](../../tutorials/c/README.md).
