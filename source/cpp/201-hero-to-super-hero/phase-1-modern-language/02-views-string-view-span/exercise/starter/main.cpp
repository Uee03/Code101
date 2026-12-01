#include <algorithm>
#include <iostream>
#include <span>
#include <string_view>
#include <vector>

// TODO: return the first word of text. Skip leading spaces, then stop at the next space.
// Return an empty view when there is no word. Do not copy the text.
std::string_view first_word(std::string_view text) {
    return text;
}

// TODO: return a view of the last `count` values (all of them when there are fewer).
// std::span has a member function for this; do not copy the numbers.
std::span<const int> tail(std::span<const int> values, std::size_t count) {
    (void)count;
    return values;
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
