---
track: c
level: 201
phase: 3
phase_name: desktop
lesson: "10"
title: "A window and an event loop with SDL3"
time: "90-120 min (two sittings, break after Step 6)"
prerequisites: ["c-201-04", "c-201-07", "c-101-12"]
versions: { c_standard: "C17", cmake: "3.21 or newer", vcpkg: "manifest mode", sdl3: "vcpkg port (3.2 or newer; the capstone read 3.4.x)" }
verified: not yet run
source: source/c/201-hero-to-super-hero/phase-3-desktop/10-window-and-event-loop-sdl3/
assets: []
---

# 10. A window and an event loop with SDL3

> **Draft: written but not yet run.** The code and the expected output in this lesson were prepared by reading the code and the official documentation. They have not been executed yet. If something does not behave as described, trust your tool's real output and report it.

## What you will be able to do
By the end of this lesson you will be able to:
- configure and build a C17 program that uses SDL3 with CMake and a vcpkg manifest;
- explain an **event loop**, and write one that waits for events and redraws only when something changed;
- keep the program's state in a plain C module (`board.c`) that knows nothing about SDL;
- make a small GUI operable by keyboard alone and readable at high contrast, and say what it still cannot do for blind users.

## Recap
1. Why does a header-only harness such as `minitest.h` work with one `.c` file only? <details><summary>Answer</summary>Its counters are `static` variables, so every file that includes it gets its own copy.</details>
2. In an ASan report, which stack frame names the line that did the bad access? <details><summary>Answer</summary>Frame `#0` (the first line of the first stack trace); the later frames are its callers.</details>
3. Why is an opaque or separate module easy to test? <details><summary>Answer</summary>It has a small public interface and no dependency on the user interface.</details>

## Why it matters
Until now every program ran from `main` to the end. A desktop program runs *until the user closes it*, and what it does next depends on what the user does: a key, a click, a resized window. The structure that makes this work is the **event loop**: ask the system "what happened?", react, redraw, repeat. Every GUI toolkit has one, hidden or not: Windows calls it the message loop (`GetMessage`, `DispatchMessage`), macOS the run loop, GTK the main loop. **SDL** (Simple DirectMedia Layer) is a small C library that gives you a window, input events and simple drawing on Windows, macOS and Linux with one API; it is the library of the capstone [desktop client](../../../../capstones/desktop-c/README.md) (which adds the Nuklear widget library on top). A Win32-only program would use the raw Windows API instead; that is a possible alternative, see the note in "Why this, not that".

## What you will build
"Dot board": a window where you move a square cursor with the arrow keys (or click with the mouse), place a dot with Space or Enter, remove the last dot with Backspace, toggle a high-contrast palette with `c` and quit with Esc. The text at the top of the window shows the number of dots and the cursor position. The program is a window, so there is no printed output, but the exercise at the end is a console program that rehearses the loop with a scripted event queue.

```mermaid
flowchart TD
    START["SDL_Init, create window and renderer"] --> DRAW{"dirty?"}
    DRAW -->|yes| PAINT["read the window size, resize the board, draw, present"]
    DRAW -->|no| WAIT
    PAINT --> WAIT["SDL_WaitEvent: sleep until something happens"]
    WAIT --> HANDLE["handle this event, then every event already queued (SDL_PollEvent)"]
    HANDLE -->|"state changed: dirty = true"| DRAW
    HANDLE -->|"quit or Esc: running = false"| END["destroy renderer and window, SDL_Quit"]
```

## Before you start
- Lessons 04 and 07 done; C 101 lessons 09 and 12 (several files, CMake). A C17 compiler as in C 101 lesson 01, CMake 3.21 or newer, and **Git** (to get vcpkg). **Windows:** use the Microsoft compiler route (C 101 lesson 01, route B: Build Tools for Visual Studio, "Desktop development with C++"): vcpkg builds libraries best with it. MinGW with vcpkg is untested here.
- Time: 90 to 120 minutes for a first read, typing and the exercise, **two sittings**. The first build downloads and compiles SDL3, which can take several minutes (time depends on your machine and connection). Break point: after Step 6, when everything is typed and before the first build.
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/c/201-hero-to-super-hero/phase-3-desktop/10-window-and-event-loop-sdl3/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).
- Working folder: `lesson10` under `$HOME/code101/c201`, with a `src` folder inside. Recovery: PowerShell `Set-Location "$HOME/code101/c201/lesson10"`; macOS/Linux `cd "$HOME/code101/c201/lesson10"`.

## Steps

### Step 1. Install vcpkg once
**vcpkg** is a library manager for C and C++; it lives outside your project. If you did the [desktop-c chapter 01 setup](../../../../capstones/desktop-c/tutorials/phase-1-setup/01-setup-and-window.md), you have it already: skip to Step 2 after checking that `VCPKG_ROOT` is set. Otherwise, Windows PowerShell:

**File: terminal (Windows PowerShell)**
```powershell
git clone https://github.com/microsoft/vcpkg.git "$HOME\vcpkg"
& "$HOME\vcpkg\bootstrap-vcpkg.bat" -disableMetrics
$env:VCPKG_ROOT = "$HOME\vcpkg"
```
Linux or macOS:

**File: terminal (Linux, macOS)**
```bash
git clone https://github.com/microsoft/vcpkg.git "$HOME/vcpkg"
"$HOME/vcpkg/bootstrap-vcpkg.sh" -disableMetrics
export VCPKG_ROOT="$HOME/vcpkg"
```
`VCPKG_ROOT` is set for this terminal only; in a new terminal set it again (or add it to your user environment). On Linux, vcpkg builds SDL3 and may stop with a message that lists operating-system packages it needs (typically X11, Wayland, audio and `pkg-config` development packages): install what it names with your package manager, then repeat the command.

### Step 2. Create the working folder
**File: terminal (Windows PowerShell)**
```powershell
New-Item -ItemType Directory -Force -Path "$HOME/code101/c201/lesson10/src" | Out-Null
Set-Location "$HOME/code101/c201/lesson10"
```

**File: terminal (macOS/Linux)**
```bash
mkdir -p "$HOME/code101/c201/lesson10/src"
cd "$HOME/code101/c201/lesson10"
```
Expected result: no output. Open only `lesson10` in your editor.

### Step 3. The dependency list: `vcpkg.json`
In **manifest mode** a file in your project names the libraries you need, and the vcpkg toolchain installs exactly those inside your build folder. `name` must be lowercase letters, digits and hyphens. `dependencies` has one entry, `sdl3`.

**File: `vcpkg.json`**
```json
{
  "$schema": "https://raw.githubusercontent.com/microsoft/vcpkg-tool/main/docs/vcpkg.schema.json",
  "name": "dotboard",
  "version-string": "0.1.0",
  "description": "Dot board: a small SDL3 window with an event loop",
  "dependencies": [
    "sdl3"
  ]
}
```
Without a **baseline** vcpkg uses the library versions of your own vcpkg checkout. To pin them, run this once in `lesson10` (it adds a `builtin-baseline` line with a commit hash taken from *your* checkout; never type that value by hand):

**File: terminal (Windows PowerShell)**
```powershell
& "$env:VCPKG_ROOT\vcpkg.exe" x-update-baseline --add-initial-baseline
```
**File: terminal (Linux, macOS)**
```bash
"$VCPKG_ROOT/vcpkg" x-update-baseline --add-initial-baseline
```
Expected result (typical): `vcpkg.json` has one more line, `"builtin-baseline"`, with 40 hexadecimal characters. You may skip this command for now.

### Step 4. CMake with a preset
`CMakePresets.json` stores a named configuration so the commands stay short. `toolchainFile` is how vcpkg plugs into CMake: it reads `vcpkg.json` and installs the libraries before `find_package` runs. `$env{VCPKG_ROOT}` is why that variable matters.

**File: `CMakePresets.json`**
```json
{
  "version": 3,
  "cmakeMinimumRequired": { "major": 3, "minor": 21, "patch": 0 },
  "configurePresets": [
    {
      "name": "default",
      "displayName": "Debug build with vcpkg",
      "binaryDir": "${sourceDir}/build/default",
      "toolchainFile": "$env{VCPKG_ROOT}/scripts/buildsystems/vcpkg.cmake",
      "cacheVariables": { "CMAKE_BUILD_TYPE": "Debug" }
    }
  ],
  "buildPresets": [
    { "name": "default", "configurePreset": "default", "configuration": "Debug" }
  ]
}
```
`cmakeMinimumRequired` is the CMake version the preset file needs (3.21 supports preset file version 3). `binaryDir` is where generated files go (never edit them). `CMAKE_BUILD_TYPE` is `Debug`: no optimisation and full debug information. `configuration` in the build preset matters for generators that hold several configurations in one build folder (Visual Studio).

**File: `CMakeLists.txt`**
```cmake
cmake_minimum_required(VERSION 3.21)
project(dotboard LANGUAGES C)

set(CMAKE_C_STANDARD 17)
set(CMAKE_C_STANDARD_REQUIRED ON)
set(CMAKE_C_EXTENSIONS OFF)

find_package(SDL3 CONFIG REQUIRED)

add_executable(dotboard src/main.c src/board.c)
target_include_directories(dotboard PRIVATE src)
target_link_libraries(dotboard PRIVATE SDL3::SDL3)

if(MSVC)
  target_compile_options(dotboard PRIVATE /W4 /utf-8)
  target_compile_definitions(dotboard PRIVATE _CRT_SECURE_NO_WARNINGS)
else()
  target_compile_options(dotboard PRIVATE -Wall -Wextra -Wpedantic)
endif()
```
`find_package(SDL3 CONFIG REQUIRED)` finds the library vcpkg built and stops with an error if it is missing. `SDL3::SDL3` is its **target**: linking against it brings the include folders and the library files. `target_include_directories(... src)` lets `main.c` write `#include "board.h"`. The `if(MSVC)` block gives Microsoft's compiler warnings and UTF-8 source handling; the other branch is gcc and clang.

**File: `.gitignore`**
```text
build/
vcpkg_installed/
```
This keeps generated folders out of Git if you put the project under version control.

### Step 5. The model: `board.h` and `board.c`
The **model** is the data and the rules; the **view** (drawing) and the **controller** (events) live in `main.c`. The model has no `#include` of SDL: it can be compiled and tested alone (lesson 07's harness would work on it), and the same model could sit behind a different toolkit tomorrow.

`Board` holds up to 256 dots, the cursor position, and the size of the drawing area. Every operation keeps the invariants: the cursor stays inside the board; dots must be inside the board; the dot count never goes above the array.

**File: `src/board.h`**
```c
#ifndef BOARD_H
#define BOARD_H

#include <stddef.h>

#define BOARD_MAX_DOTS 256
#define BOARD_STEP 20

typedef struct {
    int x;
    int y;
} Dot;

typedef struct {
    Dot dots[BOARD_MAX_DOTS];
    size_t count;
    int cursor_x;
    int cursor_y;
    int width;
    int height;
} Board;

void board_init(Board *board, int width, int height);
void board_resize(Board *board, int width, int height);
void board_move_cursor(Board *board, int steps_x, int steps_y);
int board_add_dot(Board *board, int x, int y);
int board_add_dot_at_cursor(Board *board);
int board_remove_last(Board *board);

#endif
```

**File: `src/board.c`**
```c
#include "board.h"

static int clamp(int value, int low, int high) {
    if (value < low) {
        return low;
    }
    if (value > high) {
        return high;
    }
    return value;
}

static void clamp_cursor(Board *board) {
    board->cursor_x = clamp(board->cursor_x, 0, board->width - 1);
    board->cursor_y = clamp(board->cursor_y, 0, board->height - 1);
}

void board_init(Board *board, int width, int height) {
    board->count = 0;
    board->width = width < 1 ? 1 : width;
    board->height = height < 1 ? 1 : height;
    board->cursor_x = board->width / 2;
    board->cursor_y = board->height / 2;
}

void board_resize(Board *board, int width, int height) {
    board->width = width < 1 ? 1 : width;
    board->height = height < 1 ? 1 : height;
    clamp_cursor(board);
}

void board_move_cursor(Board *board, int steps_x, int steps_y) {
    steps_x = clamp(steps_x, -1000, 1000);
    steps_y = clamp(steps_y, -1000, 1000);
    board->cursor_x += steps_x * BOARD_STEP;
    board->cursor_y += steps_y * BOARD_STEP;
    clamp_cursor(board);
}

int board_add_dot(Board *board, int x, int y) {
    if (board->count == BOARD_MAX_DOTS || x < 0 || y < 0 || x >= board->width || y >= board->height) {
        return 0;
    }
    board->dots[board->count].x = x;
    board->dots[board->count].y = y;
    board->count++;
    return 1;
}

int board_add_dot_at_cursor(Board *board) {
    return board_add_dot(board, board->cursor_x, board->cursor_y);
}

int board_remove_last(Board *board) {
    if (board->count == 0) {
        return 0;
    }
    board->count--;
    return 1;
}
```
Notes: a window can briefly report a size of 0 while it is minimised, so width and height never go below 1 (otherwise `width - 1` would be -1 and `clamp` would have an empty range). `board_move_cursor` clamps the step counts first so the multiplication by `BOARD_STEP` cannot overflow (lesson 05). Dots are only accepted inside the board; if the window later shrinks, existing dots simply stay where they are.

### Step 6. The view and the controller: `src/main.c`
Create `src/main.c`. Read it from the bottom up: `main` is the loop; `handle_event` and `handle_key` are the controller; `draw` is the view.

**New ideas.** `SDL_Event` is a union: `event.type` says which kind it is and which member (`key`, `button`, `window`) is valid. `SDL_WaitEvent` **sleeps** until an event arrives, so the program uses no processor while nothing happens. After the first event the loop also takes every event that is already waiting (`SDL_PollEvent` returns immediately). The **dirty flag** records "something changed, draw again", so one burst of events costs one redraw. SDL sends `SDL_EVENT_WINDOW_EXPOSED` and `SDL_EVENT_WINDOW_PIXEL_SIZE_CHANGED` when the window must be redrawn after being uncovered or resized; ignoring them leaves old pixels on the screen. Mouse positions arrive in *window* coordinates; `SDL_ConvertEventToRenderCoordinates` converts them to the coordinates the renderer draws in (they differ on high-DPI displays).

**Predict before you run:** the window opens at 800 by 600 pixels on a display without scaling. What does the first status line say at the start, and what does it say after you press Right three times and Space once? (Hint: `BOARD_STEP` is 20 and the cursor starts at the middle.) The "Run it" section checks your answer.

**File: `src/main.c`**
```c
#include <SDL3/SDL.h>

#include <stdio.h>
#include <stdlib.h>

#include "board.h"

#define WINDOW_WIDTH 800
#define WINDOW_HEIGHT 600

typedef struct {
    Uint8 background[3];
    Uint8 dot[3];
    Uint8 cursor[3];
    Uint8 text[3];
} Palette;

static const Palette NORMAL_PALETTE = {{20, 24, 32}, {80, 200, 120}, {255, 255, 255}, {230, 230, 230}};
static const Palette CONTRAST_PALETTE = {{0, 0, 0}, {255, 255, 0}, {255, 255, 255}, {255, 255, 255}};

static void set_color(SDL_Renderer *renderer, const Uint8 rgb[3]) {
    SDL_SetRenderDrawColor(renderer, rgb[0], rgb[1], rgb[2], 255);
}

static void draw(SDL_Renderer *renderer, const Board *board, const Palette *palette, bool high_contrast) {
    set_color(renderer, palette->background);
    SDL_RenderClear(renderer);

    set_color(renderer, palette->dot);
    for (size_t i = 0; i < board->count; i++) {
        SDL_FRect dot = {(float)board->dots[i].x - 6.0f, (float)board->dots[i].y - 6.0f, 12.0f, 12.0f};
        SDL_RenderFillRect(renderer, &dot);
    }

    set_color(renderer, palette->cursor);
    SDL_FRect cursor = {(float)board->cursor_x - 10.0f, (float)board->cursor_y - 10.0f, 20.0f, 20.0f};
    SDL_RenderRect(renderer, &cursor);

    char status[96];
    snprintf(status, sizeof status, "dots %zu  cursor %d,%d  contrast %s", board->count, board->cursor_x,
             board->cursor_y, high_contrast ? "high" : "normal");
    set_color(renderer, palette->text);
    SDL_SetRenderScale(renderer, 2.0f, 2.0f);
    SDL_RenderDebugText(renderer, 4.0f, 4.0f, status);
    SDL_RenderDebugText(renderer, 4.0f, 16.0f, "arrows move, space adds, backspace undoes");
    SDL_RenderDebugText(renderer, 4.0f, 28.0f, "c contrast, esc quits");
    SDL_SetRenderScale(renderer, 1.0f, 1.0f);

    SDL_RenderPresent(renderer);
}

static bool handle_key(SDL_Keycode key, Board *board, bool *high_contrast, bool *running) {
    switch (key) {
    case SDLK_ESCAPE:
        *running = false;
        return false;
    case SDLK_LEFT:
        board_move_cursor(board, -1, 0);
        return true;
    case SDLK_RIGHT:
        board_move_cursor(board, 1, 0);
        return true;
    case SDLK_UP:
        board_move_cursor(board, 0, -1);
        return true;
    case SDLK_DOWN:
        board_move_cursor(board, 0, 1);
        return true;
    case SDLK_SPACE:
    case SDLK_RETURN:
        board_add_dot_at_cursor(board);
        return true;
    case SDLK_BACKSPACE:
        board_remove_last(board);
        return true;
    case SDLK_C:
        *high_contrast = !*high_contrast;
        return true;
    default:
        return false;
    }
}

/* Returns true when the picture must be drawn again. */
static bool handle_event(SDL_Renderer *renderer, SDL_Event *event, Board *board, bool *high_contrast,
                         bool *running) {
    switch (event->type) {
    case SDL_EVENT_QUIT:
        *running = false;
        return false;
    case SDL_EVENT_KEY_DOWN:
        return handle_key(event->key.key, board, high_contrast, running);
    case SDL_EVENT_MOUSE_BUTTON_DOWN:
        if (event->button.button != SDL_BUTTON_LEFT) {
            return false;
        }
        SDL_ConvertEventToRenderCoordinates(renderer, event);
        board_add_dot(board, (int)event->button.x, (int)event->button.y);
        return true;
    case SDL_EVENT_WINDOW_EXPOSED:
    case SDL_EVENT_WINDOW_PIXEL_SIZE_CHANGED:
        return true;
    default:
        return false;
    }
}

int main(int argc, char **argv) {
    (void)argc;
    (void)argv;

    if (!SDL_Init(SDL_INIT_VIDEO)) {
        fprintf(stderr, "SDL_Init failed: %s\n", SDL_GetError());
        return EXIT_FAILURE;
    }
    SDL_Window *window = NULL;
    SDL_Renderer *renderer = NULL;
    if (!SDL_CreateWindowAndRenderer("Dot board", WINDOW_WIDTH, WINDOW_HEIGHT, SDL_WINDOW_RESIZABLE, &window,
                                     &renderer)) {
        fprintf(stderr, "Window creation failed: %s\n", SDL_GetError());
        SDL_Quit();
        return EXIT_FAILURE;
    }

    Board board;
    board_init(&board, WINDOW_WIDTH, WINDOW_HEIGHT);
    bool high_contrast = false;
    bool running = true;
    bool dirty = true;

    while (running) {
        if (dirty) {
            int width = 0;
            int height = 0;
            SDL_GetCurrentRenderOutputSize(renderer, &width, &height);
            board_resize(&board, width, height);
            draw(renderer, &board, high_contrast ? &CONTRAST_PALETTE : &NORMAL_PALETTE, high_contrast);
            dirty = false;
        }

        SDL_Event event;
        if (!SDL_WaitEvent(&event)) {
            fprintf(stderr, "SDL_WaitEvent failed: %s\n", SDL_GetError());
            break;
        }
        do {
            if (handle_event(renderer, &event, &board, &high_contrast, &running)) {
                dirty = true;
            }
        } while (running && SDL_PollEvent(&event));
    }

    SDL_DestroyRenderer(renderer);
    SDL_DestroyWindow(window);
    SDL_Quit();
    return EXIT_SUCCESS;
}
```
Line by line, the parts that are new:
- `SDL_CreateWindowAndRenderer(title, width, height, flags, &window, &renderer)` makes both objects in one call; `SDL_WINDOW_RESIZABLE` lets the user resize. Every SDL function that can fail returns `false` (SDL3 uses `bool`) and `SDL_GetError()` returns the reason text.
- `SDL_FRect` is a rectangle of `float`s: x, y, width, height. `SDL_RenderFillRect` draws it filled and `SDL_RenderRect` only its outline. The **cursor is an outline** and the **dots are filled**, so the two are told apart by shape and not only by colour.
- `SDL_RenderDebugText` draws a line of text with a built-in 8-pixel font: it is a convenience for debugging with severe limits, as the SDL documentation says (only ASCII is drawn, one tiny size that you can scale, no wrapping). `SDL_SetRenderScale(renderer, 2, 2)` makes it twice as large for the three text lines, then the scale goes back to 1 so the dots are not scaled. Real applications use a font library (the capstone uses Nuklear's built-in font).
- `handle_key` returns `true` when the state changed, `false` otherwise: `Esc` changes `running`, not the picture. `SDLK_C` is the key for the letter c.
- Holding a key repeats `SDL_EVENT_KEY_DOWN`, which is what you want for the arrow keys. Holding Space adds dots until the board holds 256 of them; the model refuses more.
- The `do { ... } while (running && SDL_PollEvent(&event))` handles the event that `SDL_WaitEvent` returned, then drains the rest of the queue.
- Cleanup runs in reverse order of creation: renderer, window, SDL.

### Step 7. Configure, build and run
From `lesson10`. Both commands print a lot the first time (vcpkg downloads and compiles SDL3).

**File: terminal (Windows, Linux, macOS)**
```bash
cmake --preset default
cmake --build --preset default
```
Expected result (typical): both commands end without the word `error`. The first command may print that vcpkg is building `sdl3`. If you see `Could not find a package configuration file provided by "SDL3"`, `VCPKG_ROOT` is not set in this terminal (see Common mistakes).

Run the program. Windows PowerShell (the Visual Studio generator puts the program in a `Debug` folder; the vcpkg toolchain copies the SDL3 DLL next to it):

**File: terminal (Windows PowerShell)**
```powershell
.\build\default\Debug\dotboard.exe
```
Linux or macOS:

**File: terminal (Linux, macOS)**
```bash
./build/default/dotboard
```
A console window may stay open behind the program on Windows; closing the program's window ends it. (If CMake chose a single-configuration generator such as Ninja or Makefiles, the program is `build\default\dotboard.exe` without the `Debug` folder.)

## Run it
Expected result (described, not a screenshot; not yet run): a window titled "Dot board", 800 by 600, with a dark background (almost black blue), three lines of text at the top left, and a white square outline in the middle. The first text line reads `dots 0  cursor 400,300  contrast normal`.

Try this sequence and check the first line after each step:
1. Press Right three times: the square moves right by 20 pixels each press, so the text reads `cursor 460,300`.
2. Press Space: a green filled square (12 pixels) appears under the cursor outline; the text reads `dots 1`.
3. Click somewhere with the left mouse button: a second dot appears under the pointer, `dots 2`.
4. Press Backspace: the last dot disappears, `dots 1`.
5. Press `c`: the picture switches to yellow dots on pure black and the text ends with `contrast high`; press `c` again to go back.
6. Resize the window: the picture is drawn again at once. Try to move the cursor beyond an edge: it stops at the edge.
7. Press Esc (or use the window's close button): the program ends and the prompt returns.

On a display with scaling (for example 200%) the window is larger in physical pixels, so the numbers in the status line are larger; the lesson's numbers assume 100%.

## How it works
While nothing happens, the program is asleep inside `SDL_WaitEvent`. A key press makes the operating system wake it; SDL translates the system's message into an `SDL_Event`; `handle_event` picks the member for that type, calls the model, and returns whether to redraw; the loop draws and sleeps again. A **polling** loop (`while (SDL_PollEvent) { ... } draw(); delay` every 16 ms) would draw 60 frames per second and use a processor core even when nothing changes; that is the right shape for a game, where something moves all the time, and the wrong one for a tool.

**The accessibility notes (read before you ship anything with a window).**
- **Keyboard operation:** every action works without a mouse (arrow keys, Space or Enter, Backspace, `c`, Esc). The mouse is a shortcut, not the only way.
- **Contrast:** the normal palette's text is about 14:1 against its background and the dots about 8:1 (computed by hand from the colour values with the WCAG relative-luminance formula; check your own colours with a contrast checker). WCAG 2.2 asks for at least 4.5:1 for text (success criterion 1.4.3) and 3:1 for graphics that carry meaning (1.4.11). The high-contrast palette is yellow dots (about 19.6:1) and white text (21:1) on black.
- **Not by colour alone:** the cursor and the dots differ by shape (outline versus filled) and the status line says the state in words.
- **Text size:** 16 pixels (8-pixel font at scale 2) is small. Rung 2 below adds a bigger size.
- **What this program cannot do:** SDL draws pixels, so a screen reader sees nothing inside the window. A native widget toolkit exposes labels and buttons to the operating system's accessibility services; SDL with a custom drawing library does not. The capstone says the same about its Nuklear interface. If screen-reader access is a requirement, choose a toolkit that provides it (for example GTK, Qt or the platform's own controls) or add the platform accessibility API yourself.
- **Motion and flashing:** nothing moves or flashes, so there is no risk for photosensitive users.

**Misconception to drop:** "a GUI program runs top to bottom, like the console programs, and draws at the end". The loop *is* the program; `main` only sets up and tears down. Another one: "the loop must redraw all the time". Only a program whose picture changes by itself needs that.

> **Why this, not that**
>
> | Choice | This lesson | Alternative and when |
> |---|---|---|
> | Library | **SDL3**: one C API for window, input and basic drawing on Windows, macOS and Linux | Raw **Win32** (`WinMain`, `GetMessage`, `DispatchMessage`, `WndProc`): Windows-only, full access to native controls and accessibility. **GTK** or **Qt**: real widgets (buttons, text boxes) and accessibility, bigger dependency. **Nuklear** or Dear ImGui on top of SDL: ready-made widgets drawn by the program (the capstone does this) |
> | Loop | wait for events, redraw when dirty | poll plus a timer for games and animation |
> | Entry point | plain `main` | SDL's "main callbacks" (`SDL_AppInit`, `SDL_AppEvent`, `SDL_AppIterate`) make the same loop portable to systems that own the loop (some mobile and web targets); not needed on the desktop |
> | State | in a model module without SDL | state kept in `main.c` is faster to write and impossible to test |
> | Text | the built-in debug font | `SDL_ttf` or another font library for real text, Unicode and sizes |

## Try it
Copy the starter into a folder `try10` next to `lesson10` and open only that folder. This exercise needs only a C compiler, not SDL: it is the same loop with a **scripted event queue** instead of a window.

**Rung 1, guided.** Implement `apply_event`: LEFT and RIGHT move the cursor inside `0 .. CELLS - 1` and return 1 only when it moved; ADD sets the mark under the cursor and UNDO clears it (both return 1); QUIT sets `running` to 0 and returns 0; NONE returns 0. The return value is the dirty flag: it tells the loop whether to draw again. Expected output: eight frames, listed below.

**File: `exercise.c` (starter)**
```c
#include <stddef.h>
#include <stdio.h>
#include <stdlib.h>

#define CELLS 5

typedef enum {
    EVENT_NONE,
    EVENT_LEFT,
    EVENT_RIGHT,
    EVENT_ADD,
    EVENT_UNDO,
    EVENT_QUIT
} EventType;

typedef struct {
    int cursor;
    unsigned char marks[CELLS];
    int running;
} State;

/* Gives the next scripted event, like SDL_WaitEvent would. Returns 0 when the script is over. */
static int next_event(const EventType *script, size_t length, size_t *position, EventType *out) {
    if (*position >= length) {
        return 0;
    }
    *out = script[*position];
    (*position)++;
    return 1;
}

/* Changes the state for one event. Returns 1 when the picture must be drawn again, else 0. */
static int apply_event(State *state, EventType event) {
    /* TODO: LEFT and RIGHT move the cursor inside 0 .. CELLS - 1 (return 0 if it cannot move).
       ADD sets the mark under the cursor, UNDO clears it (both return 1).
       QUIT sets running to 0 and returns 0. NONE returns 0. */
    (void)state;
    (void)event;
    return 0;
}

static void draw(const State *state) {
    char row[CELLS + 1];
    for (int i = 0; i < CELLS; i++) {
        row[i] = state->marks[i] ? '#' : '.';
    }
    row[CELLS] = '\0';
    printf("%s cursor=%d\n", row, state->cursor);
}

int main(void) {
    const EventType script[] = {EVENT_RIGHT, EVENT_RIGHT, EVENT_ADD, EVENT_RIGHT, EVENT_ADD,
                                EVENT_NONE,  EVENT_LEFT,  EVENT_UNDO, EVENT_QUIT,  EVENT_ADD};
    State state = {0, {0}, 1};
    size_t position = 0;
    int frames = 0;
    int dirty = 1;

    while (state.running) {
        if (dirty) {
            draw(&state);
            frames++;
            dirty = 0;
        }
        EventType event = EVENT_NONE;
        if (!next_event(script, sizeof script / sizeof script[0], &position, &event)) {
            break;
        }
        if (apply_event(&state, event)) {
            dirty = 1;
        }
    }
    printf("frames drawn: %d\n", frames);
    return EXIT_SUCCESS;
}
```
Build: `gcc -std=c17 -Wall -Wextra -Wpedantic -o exercise exercise.c` (Microsoft: `cl /nologo /std:c17 /W4 /Fe:exercise.exe exercise.c`). Before you edit, only the first frame is drawn, because no event changes anything, and the program ends after the script: `..... cursor=0` and `frames drawn: 1`.

**Rung 2, change.** In the real program add a text-size key: `+` raises the text scale from 2 to 3 (and `-` goes back), kept in a variable passed to `draw`. (SDL3 key names: `SDLK_PLUS`, `SDLK_MINUS`; on many keyboards `+` is Shift and `=`, so also accept `SDLK_EQUALS`.) Change the status text to show the size. Also: check that the three lines still fit in a 800-pixel-wide window at the larger size, and decide what to do when they do not (shorten the help text, or wrap it on a second line).

**Rung 3, stretch (no single answer).** The event loop sleeps, so nothing can happen "by itself" (a blinking cursor, an autosave every minute). Design how you would add a timer: `SDL_WaitEventTimeout` with a computed timeout, or `SDL_AddTimer` that pushes a custom event, or a thread. Write down what each costs in complexity and in what can go wrong (for example a callback that runs on another thread).

<details><summary>Solution (rung 1)</summary>

Only `apply_event` changes (file `exercise/solution/exercise.c`):

```c
static int apply_event(State *state, EventType event) {
    switch (event) {
    case EVENT_LEFT:
        if (state->cursor > 0) {
            state->cursor--;
            return 1;
        }
        return 0;
    case EVENT_RIGHT:
        if (state->cursor < CELLS - 1) {
            state->cursor++;
            return 1;
        }
        return 0;
    case EVENT_ADD:
        state->marks[state->cursor] = 1;
        return 1;
    case EVENT_UNDO:
        state->marks[state->cursor] = 0;
        return 1;
    case EVENT_QUIT:
        state->running = 0;
        return 0;
    case EVENT_NONE:
        return 0;
    }
    return 0;
}
```
Expected output (not yet run):
```text
..... cursor=0
..... cursor=1
..... cursor=2
..#.. cursor=2
..#.. cursor=3
..##. cursor=3
..##. cursor=2
...#. cursor=2
frames drawn: 8
```
The first frame is drawn because `dirty` starts at 1. `EVENT_NONE` produces no frame, and after `EVENT_QUIT` the loop ends, so the last `EVENT_ADD` of the script is never handled.

</details>

## Check yourself
1. What does the program use while the window is idle, and which call makes that so? <details><summary>Answer</summary>Almost no processor time: `SDL_WaitEvent` sleeps until an event arrives.</details>
2. Why does `board.c` not include any SDL header? <details><summary>Answer</summary>The rules of the board are independent of the drawing library, so they can be tested and reused without a window.</details>
3. Which two window events must trigger a redraw even though nothing in the board changed? <details><summary>Answer</summary>`SDL_EVENT_WINDOW_EXPOSED` (the window was uncovered) and `SDL_EVENT_WINDOW_PIXEL_SIZE_CHANGED` (it was resized).</details>
4. Name two ways in which the program is usable without a mouse, and one way it is not accessible. <details><summary>Answer</summary>Arrow keys and Space/Enter place dots, Backspace and `c` work, Esc quits; but a screen reader cannot read anything drawn inside the window.</details>

## Common mistakes
| Symptom or error text | Cause | Fix |
|---|---|---|
| Typical message: `Could not find a package configuration file provided by "SDL3"` | `VCPKG_ROOT` is not set in this terminal, so the toolchain file was not used | Set `VCPKG_ROOT` (Step 1), delete the `build` folder, run `cmake --preset default` again |
| Typical message: `Could not find toolchain file: /scripts/buildsystems/vcpkg.cmake` | `VCPKG_ROOT` is empty | Same as above |
| The configure step stops with a long list of Linux packages | SDL3's build needs system development packages | Install the packages it names, run the command again |
| Typical message on Windows at start: a dialog about a missing `SDL3.dll` | The program was copied away from its build folder | Run it from `build\default\Debug`, where vcpkg placed the DLL |
| Typical message: `SDL_Init failed: ...` or no window on Linux over SSH or in a container | There is no display | Run the program in a desktop session |
| The window is blank until you resize it | The `SDL_EVENT_WINDOW_EXPOSED` case was left out, or `dirty` is never set at start | Keep `bool dirty = true;` and the two window cases |
| Typical gcc message: `error: 'SDLK_c' undeclared` | An SDL2 tutorial's key name (`SDLK_c`) was used | SDL3 key names for letters are upper case (`SDLK_C`); see the SDL3 migration guide |
| Clicks land in the wrong place on a high-DPI display | The conversion call was removed | Keep `SDL_ConvertEventToRenderCoordinates` before reading `button.x` and `button.y` |

## Best practice
Keep state and rules in a module that knows nothing about the toolkit, let the event loop be thin, sleep when idle, and give every action a keyboard path. Source: SDL3 documentation, the event handling and render categories https://wiki.libsdl.org/SDL3/CategoryEvents and https://wiki.libsdl.org/SDL3/CategoryRender, and WCAG 2.2, success criteria 1.4.3 and 2.1.1 https://www.w3.org/TR/WCAG22/

## Going further
- The same loop with a widget library and a worker thread: [desktop-c chapter 01](../../../../capstones/desktop-c/tutorials/phase-1-setup/01-setup-and-window.md) and chapter 04 (screens and state).
- The `asan` preset the capstone adds (lesson 06) works with this project too; lesson 11 adds it to the project.

## Summary
- You configured a C17 project with a CMake preset and a vcpkg manifest and built an SDL3 program.
- You wrote an event loop that sleeps until an event, handles the queue and redraws only when the state is dirty.
- You kept the rules in an SDL-free module and the drawing and input in `main.c`.
- You made the program keyboard-operable with a high-contrast palette and named what a screen-reader user still cannot do.

## Next lesson
11. Project: Dot Pad: add saving and loading in a versioned file format, an opaque module, tests, a sanitizer preset and a static-analysis run.
