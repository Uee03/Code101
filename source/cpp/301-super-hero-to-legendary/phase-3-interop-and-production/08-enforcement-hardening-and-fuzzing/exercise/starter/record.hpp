#pragma once

#include <charconv>
#include <cstddef>
#include <optional>
#include <string>
#include <string_view>
#include <system_error>

struct Record {
    std::string name;
    int value;
};

inline constexpr std::size_t max_name_length = 15;

// Parses "name=value": a name of 1 to 15 letters, digits or underscores, then a whole number.
// Anything else is rejected. The function never reads outside the text it is given.
inline std::optional<Record> parse_record(std::string_view line) {
    const std::size_t equals = line.find('=');
    if (equals == std::string_view::npos) {
        return std::nullopt;
    }
    const std::string_view name = line.substr(0, equals);
    const std::string_view number = line.substr(equals + 1);
    if (name.empty() || name.size() > max_name_length) {
        return std::nullopt;
    }
    for (const char ch : name) {
        const bool allowed = (ch >= 'a' && ch <= 'z') || (ch >= 'A' && ch <= 'Z') || (ch >= '0' && ch <= '9') || ch == '_';
        if (!allowed) {
            return std::nullopt;
        }
    }
    int value = 0;
    const char* const end = number.data() + number.size();
    const auto result = std::from_chars(number.data(), end, value);
    if (result.ec != std::errc{} || result.ptr != end) {
        return std::nullopt;
    }
    return Record{std::string{name}, value};
}
