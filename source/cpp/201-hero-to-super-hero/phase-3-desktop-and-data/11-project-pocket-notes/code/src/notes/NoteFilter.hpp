#pragma once

#include "notes/NoteStore.hpp"

#include <algorithm>
#include <cctype>
#include <ranges>
#include <span>
#include <string_view>
#include <vector>

namespace notes {

// Case-insensitive "text contains needle" for ASCII letters. An empty needle matches everything.
[[nodiscard]] inline bool containsIgnoreCase(std::string_view text, std::string_view needle) {
    if (needle.empty()) {
        return true;
    }
    const auto same = [](char left, char right) {
        return std::tolower(static_cast<unsigned char>(left)) == std::tolower(static_cast<unsigned char>(right));
    };
    return !std::ranges::search(text, needle, same).empty();
}

// Pointers into `all`: they stay valid only until `all` changes.
[[nodiscard]] inline std::vector<const Note*> visibleNotes(std::span<const Note> all, std::string_view needle) {
    std::vector<const Note*> result;
    const auto matches = [needle](const Note& note) {
        return containsIgnoreCase(note.title, needle) || containsIgnoreCase(note.body, needle);
    };
    for (const Note& note : all | std::views::filter(matches)) {
        result.push_back(&note);
    }
    return result;
}

}  // namespace notes
