#pragma once

#include "app/Platform.hpp"
#include "notes/NoteStore.hpp"

#include <array>
#include <string>
#include <string_view>
#include <vector>

namespace notes {

class NotesApp {
public:
    explicit NotesApp(NoteStore store);

    // Runs until the window is closed. Returns the process exit code.
    int run();

private:
    void drawFrame();
    void drawAddForm();
    void drawNotes();
    void reload();
    void remember(const Result<void>& result, std::string_view success);

    platform::SdlRuntime sdl_;
    platform::Window window_;
    platform::ImGuiLayer imgui_;
    NoteStore store_;
    std::vector<Note> notes_;
    std::array<char, 128> title_{};
    std::array<char, 2048> body_{};
    std::array<char, 64> filter_{};
    std::string status_;
    bool quit_{false};
};

}  // namespace notes
