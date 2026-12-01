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
