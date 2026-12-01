#include <array>
#include <cstddef>
#include <iostream>
#include <string_view>

#include "legacy.hpp"
#include "record.hpp"

namespace {
constexpr std::size_t legacy_name_capacity = 16;
}  // namespace

int main() {
    using namespace std::string_view_literals;

    const std::array lines{"width=80"sv, "height=-5"sv, "oops"sv, "name=abc"sv, "this_name_is_far_too_long=1"sv};
    for (const std::string_view line : lines) {
        const auto record = parse_record(line);
        if (record) {
            std::cout << line << " -> " << record->name << " = " << record->value << '\n';
        } else {
            std::cout << line << " -> rejected\n";
        }
    }

    // legacy_parse is only called with a short, known-good line: a long name would overflow its buffer.
    std::array<char, legacy_name_capacity> name{};
    const int value = legacy_parse("width=80", name.data());
    std::cout << "legacy: " << name.data() << " = " << value << '\n';
    return 0;
}
