#include "app/NotesApp.hpp"

#include "notes/NoteFilter.hpp"

#include <iostream>
#include <optional>
#include <utility>

namespace notes {
namespace {

// People see the reason for a refused note; database details go to the console only.
std::string userMessage(const Error& error) {
    if (error.kind == ErrorKind::Database) {
        std::cerr << "database error: " << error.message << '\n';
        return "The notes database reported a problem. Details are in the console.";
    }
    return error.message;
}

}  // namespace

NotesApp::NotesApp(NoteStore store)
    : window_{"Pocket Notes", 900, 640}, imgui_{window_, window_.displayScale()}, store_{std::move(store)} {
    reload();
}

int NotesApp::run() {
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

void NotesApp::reload() {
    auto all = store_.list();
    if (all) {
        notes_ = std::move(*all);
    } else {
        status_ = userMessage(all.error());
    }
}

void NotesApp::remember(const Result<void>& result, std::string_view success) {
    if (result) {
        status_ = std::string{success};
    } else {
        status_ = userMessage(result.error());
    }
    reload();
}

void NotesApp::drawFrame() {
    const ImGuiViewport* viewport = ImGui::GetMainViewport();
    ImGui::SetNextWindowPos(viewport->WorkPos);
    ImGui::SetNextWindowSize(viewport->WorkSize);
    constexpr ImGuiWindowFlags kFlags =
        ImGuiWindowFlags_NoDecoration | ImGuiWindowFlags_NoMove | ImGuiWindowFlags_NoSavedSettings;
    if (ImGui::Begin("Pocket Notes", nullptr, kFlags)) {
        ImGui::TextUnformatted("Pocket Notes");
        ImGui::Separator();
        drawAddForm();
        ImGui::Separator();
        ImGui::InputText("Search", filter_.data(), filter_.size());
        drawNotes();
        ImGui::Separator();
        if (!status_.empty()) {
            ImGui::TextUnformatted(status_.c_str());
        }
        if (ImGui::Button("Quit")) {
            quit_ = true;
        }
    }
    ImGui::End();
}

void NotesApp::drawAddForm() {
    ImGui::InputText("Title", title_.data(), title_.size());
    ImGui::InputTextMultiline("Body", body_.data(), body_.size(), ImVec2{0.0F, ImGui::GetTextLineHeight() * 5.0F});
    if (ImGui::Button("Add note")) {
        const auto added = store_.add(std::string_view{title_.data()}, std::string_view{body_.data()});
        if (added) {
            title_.fill('\0');
            body_.fill('\0');
            status_ = "Note added.";
            reload();
        } else {
            status_ = userMessage(added.error());
        }
    }
}

void NotesApp::drawNotes() {
    const auto shown = visibleNotes(notes_, std::string_view{filter_.data()});
    ImGui::Text("%d of %d notes shown", static_cast<int>(shown.size()), static_cast<int>(notes_.size()));

    std::optional<std::pair<long long, bool>> pinChange;
    std::optional<long long> removeId;
    for (const Note* note : shown) {
        ImGui::PushID(static_cast<int>(note->id));
        bool pinned = note->pinned;
        if (ImGui::Checkbox("Pinned", &pinned)) {
            pinChange = std::make_pair(note->id, pinned);
        }
        ImGui::SameLine();
        ImGui::TextUnformatted(note->title.c_str());
        ImGui::SameLine();
        if (ImGui::SmallButton("Delete")) {
            removeId = note->id;
        }
        ImGui::TextWrapped("%s", note->body.c_str());
        ImGui::Separator();
        ImGui::PopID();
    }
    // Change the database only after the loop: the pointers in `shown` point into notes_, which reload() replaces.
    if (pinChange) {
        remember(store_.setPinned(pinChange->first, pinChange->second), "Pin changed.");
    }
    if (removeId) {
        remember(store_.remove(*removeId), "Note deleted.");
    }
}

}  // namespace notes
