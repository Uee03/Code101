#pragma once

#include "core/Result.hpp"

#include <algorithm>
#include <cstddef>
#include <string_view>

namespace notes {

constexpr std::size_t kMaxTitleBytes = 100;
constexpr std::size_t kMaxBodyBytes = 10'000;

[[nodiscard]] inline bool hasControlCharacter(std::string_view text) {
    return std::ranges::any_of(text, [](char character) {
        const auto byte = static_cast<unsigned char>(character);
        return byte < 0x20 || byte == 0x7F;
    });
}

[[nodiscard]] inline Result<void> validateNote(std::string_view title, std::string_view body) {
    if (title.empty()) {
        return fail(ErrorKind::Invalid, "title must not be empty");
    }
    if (title.size() > kMaxTitleBytes) {
        return fail(ErrorKind::Invalid, "title is longer than 100 bytes");
    }
    if (hasControlCharacter(title)) {
        return fail(ErrorKind::Invalid, "title must not contain control characters");
    }
    if (body.size() > kMaxBodyBytes) {
        return fail(ErrorKind::Invalid, "body is longer than 10000 bytes");
    }
    return {};
}

}  // namespace notes
