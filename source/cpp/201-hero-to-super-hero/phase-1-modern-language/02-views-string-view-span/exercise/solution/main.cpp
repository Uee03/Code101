#include <algorithm>
#include <iostream>
#include <span>
#include <string_view>
#include <vector>

std::string_view first_word(std::string_view text) {
    const auto start = text.find_first_not_of(' ');
    if (start == std::string_view::npos) {
        return {};
    }
    text.remove_prefix(start);
    return text.substr(0, text.find(' '));
}

std::span<const int> tail(std::span<const int> values, std::size_t count) {
    return values.last(std::min(count, values.size()));
}

int main() {
    std::cout << '[' << first_word("  hello world") << "]\n";
    std::cout << '[' << first_word("single") << "]\n";
    std::cout << '[' << first_word("   ") << "]\n";
    const std::vector<int> numbers{1, 2, 3, 4, 5};
    std::cout << "tail 2:";
    for (const int value : tail(numbers, 2)) {
        std::cout << ' ' << value;
    }
    std::cout << '\n';
    std::cout << "tail 9:";
    for (const int value : tail(numbers, 9)) {
        std::cout << ' ' << value;
    }
    std::cout << '\n';
}
