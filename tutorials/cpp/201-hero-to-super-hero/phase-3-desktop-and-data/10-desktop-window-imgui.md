---
track: cpp
level: 201
phase: 3
phase_name: desktop-and-data
lesson: "10"
title: "A desktop window with Dear ImGui"
time: 85 min
prerequisites: [cpp-101, cpp-201-02, cpp-201-05, cpp-201-07]
versions: { cmake: "3.28 or newer", cxx: "C++20", vcpkg-baseline: "9eec002df1cd109f8f104cd966a763daf9751489 (release 2026.10.16)", imgui: "1.92.9 (at the baseline)", sdl3: "3.4.18 (at the baseline)" }
verified: 2026-12-06 on Windows 11, MSVC 19.52, CMake 4.3.1
source: source/cpp/201-hero-to-super-hero/phase-3-desktop-and-data/10-desktop-window-imgui/
assets: []
---

# 10. A desktop window with Dear ImGui


## What you will be able to do
By the end of this lesson you will be able to:
- explain what an immediate-mode GUI and a frame loop are, and why Dear ImGui plus SDL3 is used here (and when Qt is the better choice);
- open a resizable window that scales with the display, and shut it down cleanly with RAII classes;
- draw a text field, a button, checkboxes and labels every frame and react to them;
- keep the data (a model class) separate from the drawing code, and show user text without ever treating it as a format string.

## Recap
1. In lesson 05, which classes release a C resource automatically?
   <details><summary>Answer</summary>Classes that own it in a <code>std::unique_ptr</code> with a custom deleter, or that release it in a destructor (RAII).</details>
2. In lesson 07, why is `main` kept small and the logic put elsewhere?
   <details><summary>Answer</summary>Code outside <code>main</code> can be linked into tests and other programs.</details>
3. In lesson 09, why must user text never be pasted into SQL?
   <details><summary>Answer</summary>It would be parsed as SQL (injection). The same rule applies to any language that interprets text: formats, shells, HTML.</details>

## Why it matters
A restaurant kitchen can work in two ways. In one, the waiter takes your order once and later brings the dish (you describe, the system remembers). In the other, a cook looks at the whole room every few seconds and cooks exactly what the guests need *right now*. **Retained-mode** toolkits (Qt, WinUI, GTK) are like the first: you build a tree of widget objects, they remember their state, and you connect signals. **Immediate-mode** toolkits like Dear ImGui are like the second: every frame (typically 60 times a second) your code says "there is a button here; is it pressed?", and the library draws it and answers. There are no widget objects to create, connect or delete, so a small tool is often 100 lines. Dear ImGui is used in game editors, profilers and internal tools. The [desktop capstone](../../../../capstones/desktop-cpp/README.md) is built on it, so this lesson starts the same way.

**Qt or Dear ImGui?** The course planned either. We use **SDL3 + Dear ImGui** for four reasons: the capstone uses it, so what you learn here carries over; it builds from vcpkg in minutes and needs a handful of lines to start; immediate mode makes the data-flow easy to read (state in your classes, the UI is a function of that state); and it needs no code generator or licence decision. It has real limits: **Dear ImGui has no accessibility tree, so screen readers cannot read it**, it does not look native, and its text editing and input-method support are basic. For a product that many people with different needs will use, **Qt** (LGPL or commercial licence, accessibility support, native look, rich text, a designer) or a native toolkit is the better choice, and you can reuse everything in this lesson except the drawing code. The model/view split below is what makes that possible.

## What you will build
A to-do list window: type an item and press Enter (or click **Add**), tick items off, delete them, see "N of M done", and quit. The list lives in a plain class `TodoList` with its own rules; the window code only draws it.

## Before you start
- Recommended: lessons 02, 05 and 07 (views, ownership, vcpkg).
- Tools from [lesson 07](../phase-2-tools-and-quality/07-vcpkg-and-cmake-presets.md#before-you-start): compiler, CMake 3.28 or newer, Git, vcpkg and (Linux, macOS) Ninja. Quick check in a new terminal: `cmake --version`, `git --version`, and `echo $env:VCPKG_ROOT` (Windows PowerShell) or `echo "$VCPKG_ROOT"` (macOS/Linux) must print your vcpkg folder; otherwise follow lesson 07, Step 1.
- New libraries in this lesson (vcpkg builds both from source; you install nothing by hand on Windows and macOS):

| Library | Version | Why you need it | Install | Check | Expected output |
|---|---|---|---|---|---|
| SDL3 | 3.4.18 (chosen by the vcpkg baseline) | Opens the window, reads keyboard and mouse, creates the renderer | `sdl3` in `vcpkg.json` (Step 2). **Linux first:** `sudo apt install libx11-dev libxft-dev libxext-dev libwayland-dev libxkbcommon-dev libegl1-mesa-dev libibus-1.0-dev` (Ubuntu or Debian; the names come from the vcpkg SDL3 port's own warning). macOS: nothing extra (Xcode command line tools). Windows: nothing extra | The configure output lists `sdl3:<triplet>@3.4.18` (typical) | The line appears during the first configure, which takes 10 to 30 minutes |
| Dear ImGui | 1.92.9 (chosen by the baseline), features `sdl3-binding` and `sdl3-renderer-binding` | The immediate-mode widgets and their SDL3 glue code | `imgui` with those two features in `vcpkg.json` (Step 2) | The configure output lists `imgui:<triplet>@1.92.9` (typical) | Same configure |
| A desktop session | X11, Wayland, Windows or macOS desktop | The program opens a real window | Not available over SSH or in WSL without WSLg | Linux: `echo $XDG_SESSION_TYPE`; Windows and macOS: you are logged in at the desktop | Linux: `x11` or `wayland` (empty or `tty` means no desktop session) |

  Qt is **not** installed or used in this course; the lesson only compares it with Dear ImGui (below). If the first configure still lists a missing Linux package, install what it names and configure again. Official pages: https://github.com/ocornut/imgui, https://wiki.libsdl.org/SDL3/FrontPage, https://doc.qt.io/qt-6/gettingstarted.html (comparison only).
- Time: 85 minutes. The first configure compiles SDL3 and Dear ImGui and can take 10 to 30 minutes; do it while you read.
- Versions: baseline `9eec002df1cd109f8f104cd966a763daf9751489` (vcpkg release 2026.10.16, same as the capstone). Read from the baseline commit's port files: `imgui` 1.92.9 (features `sdl3-binding` and `sdl3-renderer-binding` exist; headers are installed flat, so `#include <imgui_impl_sdl3.h>` works) and `sdl3` 3.4.18. The backend calls follow the `example_sdl3_sdlrenderer3` program of Dear ImGui 1.92.9; if your compiler disagrees with a line, trust its message.
- Source pack (optional): every file is shown in full in this lesson, so you can follow without it. The finished code, the exercise starter and the solution are in the
  course repository https://github.com/Uee03/Code101 under `source/cpp/201-hero-to-super-hero/phase-3-desktop-and-data/10-desktop-window-imgui/` (on that page choose **Code, Download ZIP**, or run
  `git clone https://github.com/Uee03/Code101.git`).
- `CMakePresets.json` is the same file as in [lesson 07](../phase-2-tools-and-quality/07-vcpkg-and-cmake-presets.md#step-5-write-cmakepresetsjson) (Step 5); Step 1 below copies it unchanged.

## Steps

### Step 1. Create the project folder
**File: terminal (not a saved file), Windows PowerShell**
```powershell
New-Item -ItemType Directory -Force -Path "$HOME/code101/cpp201/lesson10/src/app" | Out-Null
Set-Location "$HOME/code101/cpp201/lesson10"
Copy-Item "$HOME/code101/cpp201/lesson07/CMakePresets.json" .
```

**File: terminal (not a saved file), macOS/Linux**
```bash
mkdir -p "$HOME/code101/cpp201/lesson10/src/app"
cd "$HOME/code101/cpp201/lesson10"
cp "$HOME/code101/cpp201/lesson07/CMakePresets.json" .
```
What you see: no output. Check with `Get-ChildItem` (PowerShell) or `ls` (macOS/Linux): it lists `CMakePresets.json` and `src`. If you did not keep a `lesson07` folder (or you extended it in lesson 08, which also works), create `CMakePresets.json` from lesson 07 Step 5 instead. Open only `lesson10` in VS Code (**File > Open Folder**, choose `lesson10`, then **Terminal > New Terminal**). Create every file below in that folder (hover over a folder name in the Explorer and choose **New File**), paste its text and save it.

### Step 2. The manifest, the build recipe and `.gitignore`
**File: `vcpkg.json`**
```json
{
  "$schema": "https://raw.githubusercontent.com/microsoft/vcpkg-tool/main/docs/vcpkg.schema.json",
  "name": "todo-desktop",
  "version": "0.1.0",
  "builtin-baseline": "9eec002df1cd109f8f104cd966a763daf9751489",
  "dependencies": [
    "sdl3",
    { "name": "imgui", "features": ["sdl3-binding", "sdl3-renderer-binding"] }
  ]
}
```
`sdl3` is the window and input library. `imgui` is Dear ImGui; its two *features* add the SDL3 platform backend (window events, keyboard, mouse) and the SDL3 renderer backend (drawing), which are the glue files `imgui_impl_sdl3` and `imgui_impl_sdlrenderer3`.

**File: `CMakeLists.txt`**
```cmake
cmake_minimum_required(VERSION 3.28)
project(todo_desktop VERSION 0.1.0 LANGUAGES CXX)

set(CMAKE_CXX_STANDARD 20)
set(CMAKE_CXX_STANDARD_REQUIRED ON)
set(CMAKE_CXX_EXTENSIONS OFF)
set(CMAKE_RUNTIME_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/$<1:out>")

find_package(SDL3 CONFIG REQUIRED)
find_package(imgui CONFIG REQUIRED)

add_library(warnings INTERFACE)
target_compile_options(warnings INTERFACE
    "$<$<CXX_COMPILER_ID:MSVC>:/W4;/permissive-;/utf-8>"
    "$<$<NOT:$<CXX_COMPILER_ID:MSVC>>:-Wall;-Wextra;-Wpedantic>")

add_executable(todo_desktop src/main.cpp src/app/TodoApp.cpp)
target_include_directories(todo_desktop PRIVATE src)
target_link_libraries(todo_desktop PRIVATE warnings SDL3::SDL3 imgui::imgui)
```
Same pattern as lesson 07. `target_include_directories(... src)` lets code write `#include "app/TodoApp.hpp"`. The CMake targets `SDL3::SDL3` and `imgui::imgui` come from the two packages.

**File: `.gitignore`**
```text
build/
vcpkg_installed/
CMakeUserPresets.json
*.log
.vs/
.idea/
.cache/
```

### Step 3. The platform classes (RAII over SDL and Dear ImGui)
**File: `src/app/Platform.hpp`**
```cpp
#pragma once

#include <SDL3/SDL.h>
#include <imgui.h>
#include <imgui_impl_sdl3.h>
#include <imgui_impl_sdlrenderer3.h>

#include <memory>
#include <stdexcept>
#include <string>

namespace platform {

// SDL_Init and SDL_Quit as one object (C++ Core Guidelines R.1 and E.6).
class SdlRuntime {
public:
    SdlRuntime() {
        if (!SDL_Init(SDL_INIT_VIDEO)) {
            throw std::runtime_error(std::string{"SDL_Init failed: "} + SDL_GetError());
        }
    }
    SdlRuntime(const SdlRuntime&) = delete;
    SdlRuntime& operator=(const SdlRuntime&) = delete;
    ~SdlRuntime() { SDL_Quit(); }
};

// A window and its renderer. The renderer is declared last, so it is destroyed first.
class Window {
public:
    Window(const char* title, int width, int height) {
        // The size is given for a 100% display; a scaled display gets a proportionally larger window.
        const float scale = contentScale(SDL_GetPrimaryDisplay());
        const auto scaled = [scale](int value) { return static_cast<int>(static_cast<float>(value) * scale); };
        window_.reset(SDL_CreateWindow(title, scaled(width), scaled(height),
                                       SDL_WINDOW_RESIZABLE | SDL_WINDOW_HIGH_PIXEL_DENSITY));
        if (!window_) {
            throw std::runtime_error(std::string{"SDL_CreateWindow failed: "} + SDL_GetError());
        }
        renderer_.reset(SDL_CreateRenderer(window_.get(), nullptr));
        if (!renderer_) {
            throw std::runtime_error(std::string{"SDL_CreateRenderer failed: "} + SDL_GetError());
        }
        SDL_SetRenderVSync(renderer_.get(), 1);
        SDL_SetWindowMinimumSize(window_.get(), scaled(480), scaled(320));
    }

    [[nodiscard]] SDL_Window* window() const noexcept { return window_.get(); }
    [[nodiscard]] SDL_Renderer* renderer() const noexcept { return renderer_.get(); }

    // The operating system's content scale for the display that shows the window (1.0, 1.25, 1.5, 2.0 ...).
    [[nodiscard]] float displayScale() const noexcept {
        return contentScale(SDL_GetDisplayForWindow(window_.get()));
    }

private:
    static float contentScale(SDL_DisplayID display) noexcept {
        const float scale = SDL_GetDisplayContentScale(display);
        return scale > 0.0F ? scale : 1.0F;
    }

    struct WindowDeleter {
        void operator()(SDL_Window* window) const noexcept { SDL_DestroyWindow(window); }
    };
    struct RendererDeleter {
        void operator()(SDL_Renderer* renderer) const noexcept { SDL_DestroyRenderer(renderer); }
    };

    std::unique_ptr<SDL_Window, WindowDeleter> window_;
    std::unique_ptr<SDL_Renderer, RendererDeleter> renderer_;
};

// The Dear ImGui context and its two backends for the lifetime of the object.
class ImGuiLayer {
public:
    ImGuiLayer(const Window& window, float scale) {
        IMGUI_CHECKVERSION();
        ImGui::CreateContext();
        ImGuiIO& io = ImGui::GetIO();
        io.ConfigFlags |= ImGuiConfigFlags_NavEnableKeyboard;
        io.IniFilename = nullptr;
        ImGuiStyle& style = ImGui::GetStyle();
        ImGui::StyleColorsDark(&style);
        style.ScaleAllSizes(scale);
        style.FontScaleDpi = scale;
        if (!ImGui_ImplSDL3_InitForSDLRenderer(window.window(), window.renderer())) {
            ImGui::DestroyContext();
            throw std::runtime_error("Dear ImGui SDL3 backend failed to start");
        }
        if (!ImGui_ImplSDLRenderer3_Init(window.renderer())) {
            ImGui_ImplSDL3_Shutdown();
            ImGui::DestroyContext();
            throw std::runtime_error("Dear ImGui renderer backend failed to start");
        }
    }
    ImGuiLayer(const ImGuiLayer&) = delete;
    ImGuiLayer& operator=(const ImGuiLayer&) = delete;
    ~ImGuiLayer() {
        ImGui_ImplSDLRenderer3_Shutdown();
        ImGui_ImplSDL3_Shutdown();
        ImGui::DestroyContext();
    }

    void processEvent(const SDL_Event& event) { ImGui_ImplSDL3_ProcessEvent(&event); }

    void beginFrame() {
        ImGui_ImplSDLRenderer3_NewFrame();
        ImGui_ImplSDL3_NewFrame();
        ImGui::NewFrame();
    }

    void endFrame(SDL_Renderer* renderer) {
        ImGui::Render();
        // Dear ImGui lays out in window points; a high pixel density window has more pixels per point.
        const ImGuiIO& io = ImGui::GetIO();
        SDL_SetRenderScale(renderer, io.DisplayFramebufferScale.x, io.DisplayFramebufferScale.y);
        SDL_SetRenderDrawColor(renderer, 24, 26, 30, 255);
        SDL_RenderClear(renderer);
        ImGui_ImplSDLRenderer3_RenderDrawData(ImGui::GetDrawData(), renderer);
        SDL_RenderPresent(renderer);
    }
};

}  // namespace platform
```
Three small owners, each acquiring in its constructor and releasing in its destructor (lessons 05 and 06 in practice). `SdlRuntime` calls `SDL_Init`/`SDL_Quit`. `Window` owns the SDL window and renderer with `unique_ptr` and custom deleters; members are destroyed in reverse order of declaration, so the renderer goes first. `ImGuiLayer` creates the Dear ImGui context and the two backends and destroys them in reverse order. A constructor that fails *throws* (lesson 06: no valid object can be made), and the half-built objects clean up after themselves. Details that matter: `SDL_WINDOW_HIGH_PIXEL_DENSITY` asks for sharp rendering on high-resolution screens (a window can then have more pixels than "points"); `displayScale()` is the operating system's *content scale* for the display (1.0, 1.25, 1.5, 2.0), used for `ScaleAllSizes` and `FontScaleDpi` so the whole UI grows on large or zoomed displays, and the constructor makes the window that much larger too; `SDL_SetRenderScale` in `endFrame` tells the renderer how many pixels one Dear ImGui unit has (`DisplayFramebufferScale`), which keeps the picture the right size on a Retina screen. (This follows the SDL3 plus SDL_Renderer example that ships with Dear ImGui.) `NavEnableKeyboard` lets people use Tab, arrows, Space and Enter instead of the mouse; `IniFilename = nullptr` stops ImGui writing a layout file into the current folder.

### Step 4. The model (no window code)
**File: `src/app/Todo.hpp`**
```cpp
#pragma once

#include <algorithm>
#include <cstddef>
#include <span>
#include <string>
#include <string_view>
#include <vector>

namespace todo {

struct TodoItem {
    std::string text;
    bool done{false};
};

// The model: plain C++ with no window code, so it could be tested without a screen.
class TodoList {
public:
    static constexpr std::size_t kMaxItems = 200;
    static constexpr std::size_t kMaxTextBytes = 120;

    // Returns an empty view when the item was added, otherwise the reason it was refused.
    [[nodiscard]] std::string_view add(std::string_view text) {
        text = trim(text);
        if (text.empty()) {
            return "Type some text first.";
        }
        if (text.size() > kMaxTextBytes) {
            return "That item is too long.";
        }
        if (items_.size() >= kMaxItems) {
            return "The list is full.";
        }
        items_.push_back(TodoItem{std::string{text}, false});
        return {};
    }

    void toggle(std::size_t index) {
        if (index < items_.size()) {
            items_[index].done = !items_[index].done;
        }
    }

    void remove(std::size_t index) {
        if (index < items_.size()) {
            items_.erase(items_.begin() + static_cast<std::ptrdiff_t>(index));
        }
    }

    [[nodiscard]] std::span<const TodoItem> items() const noexcept { return items_; }

    [[nodiscard]] std::size_t doneCount() const {
        return static_cast<std::size_t>(std::ranges::count_if(items_, [](const TodoItem& item) { return item.done; }));
    }

private:
    static std::string_view trim(std::string_view text) {
        const auto first = text.find_first_not_of(' ');
        if (first == std::string_view::npos) {
            return {};
        }
        const auto last = text.find_last_not_of(' ');
        return text.substr(first, last - first + 1);
    }

    std::vector<TodoItem> items_;
};

}  // namespace todo
```
The class protects its own rules (non-empty, at most 120 bytes, at most 200 items), so the UI cannot break them. `add` reports why it refused by returning the reason as a `std::string_view` of a string literal (static storage, so it never dangles), or an empty view for success. `items()` gives read-only access as a `std::span` (lesson 02), so the UI cannot change items behind the model's back. Bounded sizes are a security habit: never let user input grow without limit.

### Step 5. The application (the frame loop and the screen)
**File: `src/app/TodoApp.hpp`**
```cpp
#pragma once

#include "app/Platform.hpp"
#include "app/Todo.hpp"

#include <array>
#include <string>

namespace todo {

class TodoApp {
public:
    TodoApp();

    // Runs until the window is closed. Returns the process exit code.
    int run();

private:
    void drawFrame();
    void addFromInput();

    platform::SdlRuntime sdl_;
    platform::Window window_;
    platform::ImGuiLayer imgui_;
    TodoList list_;
    std::array<char, 128> input_{};
    std::string message_;
    bool quit_{false};
};

}  // namespace todo
```
Members are constructed in declaration order (`sdl_` first, then the window, then ImGui) and destroyed in reverse, so shutdown is always in the safe order. `input_` is a fixed 128-byte text buffer that ImGui writes into: Dear ImGui text fields work on `char` arrays, and a fixed size means typing can never overrun it.

**File: `src/app/TodoApp.cpp`**
```cpp
#include "app/TodoApp.hpp"

#include <cstddef>
#include <optional>
#include <string_view>

namespace todo {

TodoApp::TodoApp() : window_{"Todo list", 720, 520}, imgui_{window_, window_.displayScale()} {}

int TodoApp::run() {
    while (!quit_) {
        SDL_Event event;
        while (SDL_PollEvent(&event)) {
            imgui_.processEvent(event);
            const bool closeRequested = event.type == SDL_EVENT_QUIT ||
                                        (event.type == SDL_EVENT_WINDOW_CLOSE_REQUESTED &&
                                         event.window.windowID == SDL_GetWindowID(window_.window()));
            if (closeRequested) {
                quit_ = true;
            }
        }
        if ((SDL_GetWindowFlags(window_.window()) & SDL_WINDOW_MINIMIZED) != 0) {
            SDL_Delay(50);
            continue;
        }
        imgui_.beginFrame();
        drawFrame();
        imgui_.endFrame(window_.renderer());
    }
    return 0;
}

void TodoApp::addFromInput() {
    const std::string_view refusal = list_.add(std::string_view{input_.data()});
    message_ = std::string{refusal};
    if (refusal.empty()) {
        input_.fill('\0');
    }
}

void TodoApp::drawFrame() {
    const ImGuiViewport* viewport = ImGui::GetMainViewport();
    ImGui::SetNextWindowPos(viewport->WorkPos);
    ImGui::SetNextWindowSize(viewport->WorkSize);
    constexpr ImGuiWindowFlags kFlags =
        ImGuiWindowFlags_NoDecoration | ImGuiWindowFlags_NoMove | ImGuiWindowFlags_NoSavedSettings;
    if (ImGui::Begin("Todo list", nullptr, kFlags)) {
        ImGui::TextUnformatted("Todo list");
        ImGui::Separator();

        const bool submitted =
            ImGui::InputText("New item", input_.data(), input_.size(), ImGuiInputTextFlags_EnterReturnsTrue);
        if (submitted) {
            ImGui::SetKeyboardFocusHere(-1);
        }
        ImGui::SameLine();
        const bool clicked = ImGui::Button("Add");
        if (submitted || clicked) {
            addFromInput();
        }
        if (!message_.empty()) {
            ImGui::TextUnformatted(message_.c_str());
        }
        ImGui::Separator();

        std::optional<std::size_t> toggleIndex;
        std::optional<std::size_t> removeIndex;
        const auto items = list_.items();
        for (std::size_t index = 0; index < items.size(); ++index) {
            ImGui::PushID(static_cast<int>(index));
            bool done = items[index].done;
            if (ImGui::Checkbox("##done", &done)) {
                toggleIndex = index;
            }
            ImGui::SameLine();
            ImGui::TextUnformatted(items[index].text.c_str());
            ImGui::SameLine();
            if (ImGui::SmallButton("Delete")) {
                removeIndex = index;
            }
            ImGui::PopID();
        }
        // Change the list only after the loop, so no item moves while it is being drawn.
        if (toggleIndex) {
            list_.toggle(*toggleIndex);
        }
        if (removeIndex) {
            list_.remove(*removeIndex);
        }

        ImGui::Separator();
        ImGui::Text("%d of %d done", static_cast<int>(list_.doneCount()), static_cast<int>(list_.items().size()));
        if (ImGui::Button("Quit")) {
            quit_ = true;
        }
    }
    ImGui::End();
}

}  // namespace todo
```

### Step 6. `main`
**File: `src/main.cpp`**
```cpp
#include "app/TodoApp.hpp"

#include <exception>
#include <iostream>

int main() {
    try {
        todo::TodoApp app;
        return app.run();
    } catch (const std::exception& error) {
        std::cerr << "fatal: " << error.what() << '\n';
        return 1;
    }
}
```
Every failure to start (no display, no renderer) is an exception from a constructor; `main` is the one place that catches it, prints the reason and returns 1.

**Predict before you run:** (1) How many times per second does `drawFrame` run, and why can it be called when nothing changed? (2) What do you expect to see when you press **Add** with an empty field? (3) You type `50% off ##x` and press Enter. Why is it safe to show it with `TextUnformatted`, and what would go wrong with `ImGui::Text(text)`?

## Run it
In `lesson10`, with your system's preset (Windows PowerShell shown; Linux uses `linux` and `linux-debug`, macOS `macos` and `macos-debug`):

**File: terminal (not a saved file)**
```text
cmake --preset windows
cmake --build --preset windows-debug
.\build\windows\out\todo_desktop.exe
```
(Linux: `./build/linux/out/todo_desktop`; macOS: `./build/macos/out/todo_desktop`.) The first configure builds SDL3 and Dear ImGui and is slow; the build ends without a line containing `error`. On Windows a console window may open behind the app: that is normal for a program built as a console application. Stop the program by closing the window or pressing **Quit**.

There is no text output to compare. What you should see: a dark window titled "Todo list" fills the screen area; the first line says "Todo list"; below it a text field labelled "New item" with an **Add** button on the same line; below that, one row per item with a checkbox, the text and a small **Delete** button; at the bottom "0 of 0 done" and a **Quit** button. Typing `milk` and pressing Enter adds a row and clears the field; pressing **Add** with an empty field shows "Type some text first."; ticking a box changes the count; closing the window or pressing **Quit** ends the program with exit code 0.

## How it works
1. **The frame loop.** `run()` repeats: (1) *poll events* from the operating system (mouse, keyboard, close) and hand each to ImGui; (2) skip drawing while minimised; (3) `beginFrame`, `drawFrame`, `endFrame`. `endFrame` renders the widgets that `drawFrame` described and presents the picture. `SDL_SetRenderVSync(..., 1)` makes presenting wait for the screen's refresh, which paces the loop (about 60 frames per second on a 60 Hz screen) without burning a whole CPU core.
2. **Immediate mode.** `ImGui::Button("Add")` both *draws* the button and *returns true in the frame it was clicked*. `ImGui::InputText(...)` draws the field, edits the buffer you pass, and returns true when Enter was pressed (because of the `EnterReturnsTrue` flag). Nothing is stored in a widget object; state lives in your variables (`input_`, `list_`). Misconception: calling `drawFrame` 60 times a second is not wasteful redrawing of "the same widgets"; there are no widgets, only this function.
3. **Identity.** ImGui tells widgets apart by their label text. Every item row has a checkbox with the same label `##done` (the text after `##` is a hidden ID part); `PushID(index)` / `PopID()` add the row number, so each checkbox is a different widget. Without it, ticking one row would affect the first one.
4. **Never treat user text as a label or a format.** `ImGui::Text(fmt, ...)` is like `printf`: its first argument is a format string, so user text such as `50% off` would be parsed (`% o` is a conversion) and could read garbage or crash. `ImGui::TextUnformatted(text)` prints bytes as they are. That is why items are shown with `TextUnformatted`, and why the checkbox gets the fixed label `##done` instead of the item text (a label is also parsed: `##` inside user text would cut it off). The same discipline applies to SQL (lesson 09), HTML and shell commands: separate *code* from *data*.
5. **Change data after the loop.** The loop reads `items` while drawing. A click on **Delete** sets `removeIndex`; the list changes after the loop ends, so the span never points at a moved element. This is the pattern for any UI over a container.
6. **Model and view.** `TodoList` has no idea windows exist; `TodoApp` has no rules about what a valid item is. A change of rules (the exercise) touches one class; a change of toolkit (Qt) rewrites `TodoApp` and `Platform.hpp` only.
7. **Close and clean-up.** When the loop ends, `run()` returns, `TodoApp` is destroyed, and the destructors run in reverse order of construction: ImGui backends, then the renderer and window, then `SDL_Quit`. An exception thrown while starting also unwinds in the right order.
8. **Threads.** Everything here runs on the main thread, because SDL requires window and event handling there. Long work (network, disk) must not block the frame loop or the window freezes: the capstone moves it to worker threads and passes results back through a queue ([chapter 04](../../../../capstones/desktop-cpp/tutorials/phase-4-screens/04-screens-threading-state.md)).

**Accessibility notes (honest version).** What this app does: full keyboard use (Tab moves between the field, **Add**, checkboxes and buttons; Space or Enter activates), sizes that follow the display scale, no information carried by colour alone (done items are a checkbox plus the "N of M done" text), and plain high-contrast defaults of the dark theme (you should check the contrast of any colours you add; WCAG asks for 4.5 to 1 for normal text). What it cannot do: expose widgets to screen readers, because Dear ImGui does not create the operating system's accessibility objects. If your users need a screen reader, switch the view layer to Qt (QAccessible) or a native toolkit.

**Why this, not that**

| Toolkit | Pick it when | Trade-off |
|---|---|---|
| SDL3 + Dear ImGui (this course) | Tools, editors, dashboards, learning; you want little code and full control | No accessibility tree; non-native look; basic text input |
| Qt (Widgets or QML) | A product for many users: accessibility, native look, rich text, tooling, translations | A large dependency; LGPL (or paid) licence rules; its own build tools and object model |
| Win32 / WinUI, Cocoa, GTK | One platform with native look and full accessibility | One code base per platform |
| A web UI in a window (Electron, WebView) | You already have a web front end | A browser engine in your app (size, memory) |

```mermaid
flowchart TD
    subgraph LOOP["TodoApp::run (once per frame)"]
        P["SDL_PollEvent -> ImGuiLayer::processEvent"] --> B["beginFrame"]
        B --> D["drawFrame: describes widgets, returns clicks"]
        D --> E["endFrame: render + present"]
        E --> P
    end
    D -->|"reads and changes"| M["TodoList (model, no UI)"]
    LOOP --> OS["SDL window + renderer"]
```

## Try it

**Rung 1, guided.** This exercise is an overlay: it changes one file, the model. Make your working copy `try10` of the finished project. **Windows PowerShell:**

**File: terminal (not a saved file)**
```powershell
Set-Location "$HOME/code101/cpp201"
Copy-Item -Recurse lesson10 try10
Remove-Item -Recurse -Force try10/build, try10/vcpkg_installed -ErrorAction SilentlyContinue
Set-Location try10
```
**macOS/Linux:**

**File: terminal (not a saved file)**
```bash
cd "$HOME/code101/cpp201"
cp -r lesson10 try10
rm -rf try10/build try10/vcpkg_installed
cd try10
```
(With the source pack you may copy `code` instead of `lesson10` and then copy `exercise/starter/src/app/Todo.hpp` over `try10/src/app/Todo.hpp`.) In `try10/src/app/Todo.hpp`, `TodoList::add` gets a TODO: refuse an item whose text is already on the list (exact match) with the reason `That item is already on the list.` The window already shows whatever reason `add` returns. In `try10/src/app/Todo.hpp` the starter below marks the place with a TODO: insert the new check between the "too long" check and the "list is full" check.

**File: `try10/src/app/Todo.hpp (starter, the add function)`**
```cpp
    // Returns an empty view when the item was added, otherwise the reason it was refused.
    [[nodiscard]] std::string_view add(std::string_view text) {
        text = trim(text);
        if (text.empty()) {
            return "Type some text first.";
        }
        if (text.size() > kMaxTextBytes) {
            return "That item is too long.";
        }
        // TODO: refuse an item whose text is already on the list (exact match) and return
        // the reason "That item is already on the list." Use std::ranges::any_of.
        if (items_.size() >= kMaxItems) {
            return "The list is full.";
        }
        items_.push_back(TodoItem{std::string{text}, false});
        return {};
    }
```
Build and run in `try10`. Expected behaviour after you finish: add `milk`; add `milk` again: the message under the field reads "That item is already on the list." and the list still has one row. Before your change the second `milk` is added.

**Rung 2, change.** Add a "Clear done" button next to **Quit**: add `void clearDone()` to `TodoList` (use `std::erase_if`, lesson 03) and call it from `drawFrame` after the loop. Think about which of the two files holds which part.

**Rung 3, stretch (optional).** Make the window remember the list between runs by writing it to a file in the folder returned by `SDL_GetPrefPath("code101", "todo")`, or better, by reusing lesson 09's `NoteStore`. Decide what happens when the file is damaged. (Lesson 11 does the SQLite version.)

<details><summary>Solution (Rung 1)</summary>

**File: `try10/src/app/Todo.hpp (solution, the add function)`**
```cpp
    // Returns an empty view when the item was added, otherwise the reason it was refused.
    [[nodiscard]] std::string_view add(std::string_view text) {
        text = trim(text);
        if (text.empty()) {
            return "Type some text first.";
        }
        if (text.size() > kMaxTextBytes) {
            return "That item is too long.";
        }
        if (std::ranges::any_of(items_, [&](const TodoItem& item) { return item.text == text; })) {
            return "That item is already on the list.";
        }
        if (items_.size() >= kMaxItems) {
            return "The list is full.";
        }
        items_.push_back(TodoItem{std::string{text}, false});
        return {};
    }
```
The lambda captures `text` by reference (`[&]`) and compares each stored `std::string` with the view. The finished overlay is in `exercise/solution`.

</details>

## Check yourself
1. What is the difference between immediate-mode and retained-mode GUIs?
   <details><summary>Answer</summary>In immediate mode your code redescribes the UI every frame and widgets return their result at once; in retained mode you build widget objects once, they keep their own state and call you back.</details>
2. Why does the Delete click only set `removeIndex` instead of calling `list_.remove` at once?
   <details><summary>Answer</summary>The loop is still reading the items; removing during the loop would shift elements under the span and the index.</details>
3. Predict: what happens if two items have the same text and you remove `PushID`?
   <details><summary>Answer</summary>Their checkboxes share one ID, so ticking one affects the first row (a classic ImGui bug).</details>
4. Name one thing this UI does for accessibility and one thing it cannot do.
   <details><summary>Answer</summary>Keyboard navigation (and scaling); it cannot expose widgets to screen readers.</details>

## Common mistakes
The messages are typical; exact wording depends on your tools.

| Symptom or error text | Cause | Fix |
|---|---|---|
| `SDL_Init failed: ...` or `SDL_CreateWindow failed: ...` on start | No display (a remote session, WSL without a graphical session) | Run in a desktop session; on WSL use Windows 11 with WSLg or run the Windows build |
| Configure fails in the SDL3 build on Linux with a list of missing packages | X11/Wayland development packages are not installed | Install the packages it lists, then configure again |
| `'ImGui_ImplSDL3_InitForSDLRenderer' was not declared` / header not found | The `imgui` package was built without the `sdl3-binding` and `sdl3-renderer-binding` features | Check `vcpkg.json` (Step 2); delete `build/<preset>` and configure again |
| Ticking one checkbox changes another row | Missing `PushID` / `PopID` around the row | Wrap each row as in the code |
| Garbage or a crash when an item contains `%` | User text passed to `ImGui::Text` as the format | Use `TextUnformatted`, or `Text("%s", text)` |
| The text field does not accept more than 127 characters | The buffer has 128 bytes including the end marker | Expected; choose the size you need and keep a limit |
| High-DPI display looks blurry, tiny or twice as large as expected | The scale is not applied, or applied twice | Keep `SDL_WINDOW_HIGH_PIXEL_DENSITY`, `displayScale()` and the `SDL_SetRenderScale` call as in `Platform.hpp` |

## Best practice
Keep the program state and rules in classes that know nothing about the window, draw the UI as a function of that state, and never pass user text where a format string or markup is expected. Source: C++ Core Guidelines, R.1 "Manage resources automatically using resource handles and RAII" https://isocpp.github.io/CppCoreGuidelines/CppCoreGuidelines#r1-manage-resources-automatically-using-resource-handles-and-raii-resource-acquisition-is-initialization; and the Dear ImGui FAQ https://github.com/ocornut/imgui/blob/master/docs/FAQ.md

## Going further
- Dear ImGui README and FAQ: https://github.com/ocornut/imgui
- SDL3 documentation: https://wiki.libsdl.org/SDL3/FrontPage
- The capstone's full app (screens, threading, state): [desktop-cpp chapters 01 and 04](../../../../capstones/desktop-cpp/README.md).
- Qt for comparison: https://doc.qt.io/qt-6/gettingstarted.html

## Summary
- You explained immediate mode and the frame loop, and why Dear ImGui is used here while Qt suits products that need accessibility.
- You wrapped SDL and Dear ImGui in RAII classes and opened a window that scales with the display.
- You drew a field, buttons and checkboxes, kept the data in a model class and changed it after the drawing loop.
- You showed user text safely and listed what this UI does and cannot do for accessibility.

## Next lesson
[11. Project: Pocket Notes](11-project-pocket-notes.md): put SQLite, the window, tests and sanitizers together in one small desktop application.
