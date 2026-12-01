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
